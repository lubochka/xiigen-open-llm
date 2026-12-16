// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

using AgentInfrastructure.Logical;

// E13B v2 held-out validation for exact expression memory.
// Known training partials must match; unseen held-out partials must abstain.
public sealed class E13BHeldOutValidation
{
    // The refusal code with which the trainable formula memory reports "I was not taught such
    // a formula". This is a legitimate abstention and not a failure of the access.
    private const string NotInMemoryErrorCode = "EXPRESSION_NOT_IN_MEMORY";

    // The reason in the result record: the formula did not occur in the lessons. This is the sign
    // of an abstention, and it is set ONLY in the unsuccessful branch, where the memory
    // refused to answer with the code "the formula is not in memory". In a successful envelope
    // the memory answered, so this sign cannot be there.
    private const string NotSeenReason = "expression_not_seen";

    // The reason in the result record: the answer came from the learned memory.
    private const string ExactMatchReason = "exact_match";

    // The reason in the result record: the memory answered, but its answer is not counted
    // as a match. This is NOT an abstention: an abstention is a refusal to answer, while here
    // there is an answer, it is just not the right one. The human value reads exactly so,
    // "answered but did not match", and such a row does not enter the abstention rate.
    private const string AnsweredNotMatchedReason = "answered_not_matched";

    // The reason in the result record: the access to the memory broke down. This is NOT
    // an abstention and stays wrong under any expectation.
    private const string ExecutionFailedReason = "execution_failed";

    public async Task<OperationResult<E13BHeldOutValidationResult>> RunAsync(
        CancellationToken cancellationToken = default)
    {
        var trainingRows = TrainingRows();
        var heldOutRows = HeldOutRows();
        var normalisationRows = NormalisationVariantRows();
        var trained = ExpressionCompletionUnit.Train(trainingRows.Select(row => row.Expression).ToArray());

        if (!trained.IsSuccess)
            return OperationResult<E13BHeldOutValidationResult>.Fail(trained.ErrorMessage);

        var trainingResults = await EvaluateAsync(trained.Value!, trainingRows, expectMatch: true, cancellationToken);
        var heldOutResults = await EvaluateAsync(trained.Value!, heldOutRows, expectMatch: false, cancellationToken);
        var normalisationResults = await EvaluateQueriesAsync(trained.Value!, normalisationRows, cancellationToken);
        var trainingMatchedRate = MatchedRate(trainingResults);
        var trainingCorrectRate = CorrectRate(trainingResults);
        var heldOutMatchedRate = MatchedRate(heldOutResults);
        // The abstention rate is computed by the sign of an abstention and not as the complement
        // of the match rate: a broken-down access to the memory is not a match either.
        var heldOutAbstainRate = AbstainRate(heldOutResults);
        // The share of correct ones over the arm of held-out formulas enters the overall outcome: without it
        // a run with a broken-down memory would report success.
        var heldOutCorrectRate = CorrectRate(heldOutResults);
        var falsePositiveRate = heldOutMatchedRate;
        var normalisationVariantAccuracy = CorrectRate(normalisationResults);
        var success = trainingMatchedRate == 1.0
            && trainingCorrectRate == 1.0
            && heldOutMatchedRate == 0.0
            && heldOutAbstainRate == 1.0
            && heldOutCorrectRate == 1.0
            && falsePositiveRate == 0.0
            && normalisationVariantAccuracy == 1.0;

        return OperationResult<E13BHeldOutValidationResult>.Ok(new E13BHeldOutValidationResult(
            TrainingCount: trainingRows.Count,
            HeldOutCount: heldOutRows.Count,
            TrainingMatchedRate: trainingMatchedRate,
            TrainingCompletionAccuracy: trainingCorrectRate,
            HeldOutMatchedRate: heldOutMatchedRate,
            HeldOutAbstainRate: heldOutAbstainRate,
            HeldOutCorrectRate: heldOutCorrectRate,
            FalsePositiveRate: falsePositiveRate,
            NormalisationVariantAccuracy: normalisationVariantAccuracy,
            Success: success,
            TrainingResults: trainingResults,
            HeldOutResults: heldOutResults,
            NormalisationVariantResults: normalisationResults));
    }

    public async Task<OperationResult<ExperimentV2Result>> RunAsExperimentResultAsync(
        int tier = 1,
        CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(cancellationToken);
        if (!result.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail(result.ErrorMessage);

        var summary = result.Value!;
        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId = "E13B-EXPRESSION-PREFIX-COMPLETION-HELDOUT",
            Tier = tier,
            BaselinePrimary = 0,
            EnhancedPrimary = summary.HeldOutAbstainRate,
            PrimaryMetricName = "held_out_abstain_rate",
            LowerIsBetter = false,
            ScalingSignal = summary.FalsePositiveRate,
            ScalingSignalNote = "held_out_false_positive_rate",
            ShouldScaleUp = !summary.Success,
            BaselineTimeMs = 0,
            EnhancedTimeMs = 0,
            Notes = $"train={summary.TrainingCount}, heldOut={summary.HeldOutCount}, " +
                    $"trainingMatched={summary.TrainingMatchedRate:P1}, " +
                    $"trainingCorrect={summary.TrainingCompletionAccuracy:P1}, " +
                    $"heldOutMatched={summary.HeldOutMatchedRate:P1}, " +
                    $"heldOutAbstained={summary.HeldOutAbstainRate:P1}, " +
                    $"falsePositive={summary.FalsePositiveRate:P1}, " +
                    $"normalisationVariants={summary.NormalisationVariantAccuracy:P1}, " +
                    $"success={summary.Success}"
        });
    }

    private static List<E13BExpressionRow> TrainingRows()
    {
        return
        [
            new("Y + Z = X"),
            new("Width + Padding = OuterWidth"),
            new("Height + Margin = OuterHeight"),
            new("Subtotal + Tax = Total"),
            new("Price * Quantity = Total"),
            new("Revenue - Cost = Profit"),
            new("Start + Duration = End"),
            new("End - Start = Duration"),
            new("Current + Delta = Next"),
            new("Previous + Change = Current"),
            new("Base * Rate = Fee"),
            new("Principal * Interest = Charge"),
            new("Rows * Columns = Cells"),
            new("PageSize * PageIndex = Offset"),
            new("Offset + Limit = WindowEnd"),
            new("Input + Transform = Output"),
            new("Prompt + Policy = Decision"),
            new("Memory + Query = Recall"),
            new("Branch + Evidence = Verdict"),
            new("Payload + Metadata = Envelope")
        ];
    }

    private static List<E13BExpressionRow> HeldOutRows()
    {
        return
        [
            new("Signal + Threshold = Alert"),
            new("Vector + Predicate = Score"),
            new("Score + Margin = Rank"),
            new("Plan + Constraint = Task"),
            new("Spec + Design = Blueprint"),
            new("Frame + Bytes = Payload"),
            new("Assets - Liabilities = Equity"),
            new("Errors + Warnings = Findings"),
            new("Request + Context = Prompt"),
            new("Success + Warning = Status")
        ];
    }

    private static List<E13BExpressionQuery> NormalisationVariantRows()
    {
        return
        [
            new("Revenue - Cost = ?", "Profit", true),
            new("Revenue-Cost=?", "Profit", true),
            new("REVENUE - COST = ?", "Profit", true),
            new("A + B = ?", "", false)
        ];
    }

    private static async Task<List<E13BExpressionEvaluation>> EvaluateAsync(
        ExpressionCompletionUnit unit,
        IReadOnlyList<E13BExpressionRow> rows,
        bool expectMatch,
        CancellationToken cancellationToken)
    {
        var results = new List<E13BExpressionEvaluation>();
        foreach (var row in rows)
        {
            var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
                "e13b-heldout-validation",
                ExpressionCompletionUnit.Id,
                ExpressionCompletionUnit.Role,
                ExpressionCompletionUnit.DomainTag,
                row.Partial,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>()),
                cancellationToken);

            // A refusal no longer means one outcome: the formula memory answers with
            // a typed refusal both for a legitimate not knowing of the formula and for
            // a real failure of the access. These two cases are counted differently.
            if (!result.IsSuccess)
            {
                // An abstention is recognised by the refusal code of the memory itself and not by
                // the emptiness of the answer field: there is no longer an empty successful envelope.
                var abstained = IsNotInMemoryRefusal(result);

                results.Add(new E13BExpressionEvaluation(
                    row.Expression,
                    row.Partial,
                    row.Completion,
                    // A refusal has no answer value at all.
                    "",
                    // An abstention is not a match under any expectation.
                    false,
                    // For the arm "we expect the formula NOT to be known" an abstention is precisely
                    // the right answer; any other refusal is always wrong.
                    abstained && !expectMatch,
                    // A refusal has no confidence.
                    0,
                    // The reason distinguishes "the formula was not taught" from "the access broke down".
                    abstained ? NotSeenReason : ExecutionFailedReason));
                continue;
            }

            var value = result.Value!;

            // After the transfer a successful envelope always carries a learned value,
            // so the sign of a match is read directly from it.
            var matched = value.Confidence > 0.0 && value.Output is not null;

            results.Add(new E13BExpressionEvaluation(
                row.Expression,
                row.Partial,
                row.Completion,
                value.Output ?? "",
                matched,
                // In the arm "we expect knowing" correctness is an exact match with
                // the learned right side. In the arm "we expect not knowing" any answer
                // of the memory is a false positive and not a right answer.
                expectMatch
                    ? matched && string.Equals(value.Output, row.Completion, StringComparison.Ordinal)
                    : !matched,
                value.Confidence,
                SuccessEnvelopeReason(matched)));
        }

        return results;
    }

    private static async Task<List<E13BExpressionEvaluation>> EvaluateQueriesAsync(
        ExpressionCompletionUnit unit,
        IReadOnlyList<E13BExpressionQuery> rows,
        CancellationToken cancellationToken)
    {
        var results = new List<E13BExpressionEvaluation>();
        foreach (var row in rows)
        {
            var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
                "e13b-heldout-validation",
                ExpressionCompletionUnit.Id,
                ExpressionCompletionUnit.Role,
                ExpressionCompletionUnit.DomainTag,
                row.Query,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>()),
                cancellationToken);

            // The same contract as in the arms of training and held-out formulas: the refusal
            // "the formula is not in memory" is a legitimate abstention, any other refusal is
            // a real failure of the access.
            if (!result.IsSuccess)
            {
                // The sign of an abstention is taken from the refusal code and not from the emptiness of the field.
                var abstained = IsNotInMemoryRefusal(result);

                results.Add(new E13BExpressionEvaluation(
                    row.Query,
                    row.Query,
                    row.Expected,
                    // A refusal has no answer value at all.
                    "",
                    // An abstention is not a match.
                    false,
                    // A query from which not knowing was expected is answered rightly by
                    // an abstention; when knowing is expected, an abstention is wrong.
                    abstained && !row.ExpectMatch,
                    // A refusal has no confidence.
                    0,
                    // The reason distinguishes "the formula was not taught" from "the access broke down".
                    abstained ? NotSeenReason : ExecutionFailedReason));
                continue;
            }

            var value = result.Value!;
            var matched = value.Confidence > 0.0 && value.Output is not null;
            var correct = row.ExpectMatch
                ? matched && string.Equals(value.Output, row.Expected, StringComparison.Ordinal)
                : !matched;

            results.Add(new E13BExpressionEvaluation(
                row.Query,
                row.Query,
                row.Expected,
                value.Output ?? "",
                matched,
                correct,
                value.Confidence,
                SuccessEnvelopeReason(matched)));
        }

        return results;
    }

    // It tells an honest abstention of the trainable memory from a real failure of
    // the access: only a refusal with the code "the formula is not in memory" counts as a legitimate
    // abstention, any other code and the absence of a code are a failure.
    //
    // The type of the envelope is written out in full here not for beauty. This project of experiments
    // has a result envelope of its own with the same name (ExperimentsV2.OperationResult),
    // and the short name in this file means precisely that one, while it has no field with a reason
    // code at all. The reason code is carried only by the envelope of the unit layer
    // (AgentInfrastructure.OperationResult), which is precisely what the formula memory returns.
    private static bool IsNotInMemoryRefusal(
        AgentInfrastructure.OperationResult<LogicalUnitResult<string>> result)
        => string.Equals(result.ErrorCode, NotInMemoryErrorCode, StringComparison.Ordinal);

    // The resolver of the outcome sign for a SUCCESSFUL answer envelope of the formula memory.
    // A successful envelope means exactly one thing: the access took place and the memory
    // answered. Further two outcomes are possible, and neither of them is
    // an abstention: the answer is counted as a match with the learned right side, or
    // there is an answer but it is not counted as a match.
    //
    // Formerly the second outcome received the abstention sign "the formula did not occur".
    // This merged two different events into one, "the memory honestly stayed silent" and
    // "the memory answered wrongly", that is, it hid wrong answers in the column
    // of honest refusals. The abstention rate is computed precisely by this sign,
    // so it would be inflated by non-answers, and the success condition of the run would be met
    // by itself.
    //
    // An abstention lives only in the unsuccessful branch and is recognised there by the refusal
    // code of the memory itself and not here.
    //
    // This expression is moved out into a separate method also because through the working
    // surface the second outcome is unreachable today: the memory answers with success
    // only when it has found a value, and then the confidence is always one and
    // the answer value is not empty. A separate method makes the unreachable branch
    // presentable to a test without faking product logic.
    private static string SuccessEnvelopeReason(bool matched)
        => matched ? ExactMatchReason : AnsweredNotMatchedReason;

    private static double MatchedRate(IReadOnlyList<E13BExpressionEvaluation> results)
        => results.Count == 0 ? 0 : results.Count(result => result.Matched) / (double)results.Count;

    private static double CorrectRate(IReadOnlyList<E13BExpressionEvaluation> results)
        => results.Count == 0 ? 0 : results.Count(result => result.Correct) / (double)results.Count;

    // The abstention rate: how many rows honestly stayed silent. A row stayed silent if
    // and only if the reason in the record is "the formula did not occur".
    //
    // This rate must not be computed as "one minus the match rate". A broken-down
    // access to the memory is not a match either, so such a count would pass
    // a failure off as an honest silence: a run in which nobody stayed silent would show
    // one hundred percent of abstention.
    private static double AbstainRate(IReadOnlyList<E13BExpressionEvaluation> results)
        => results.Count == 0
            ? 0
            : results.Count(result =>
                  string.Equals(result.Reason, NotSeenReason, StringComparison.Ordinal))
              / (double)results.Count;
}

public sealed record E13BExpressionRow(string Expression)
{
    public string Partial { get; } = Expression[..(Expression.LastIndexOf('=') + 1)].Trim();
    public string Completion { get; } = Expression[(Expression.LastIndexOf('=') + 1)..].Trim();
}

public sealed record E13BExpressionQuery(string Query, string Expected, bool ExpectMatch);

public sealed record E13BExpressionEvaluation(
    string Expression,
    string Partial,
    string Expected,
    string Predicted,
    bool Matched,
    bool Correct,
    double Confidence,
    string Reason);

public sealed record E13BHeldOutValidationResult(
    int TrainingCount,
    int HeldOutCount,
    double TrainingMatchedRate,
    double TrainingCompletionAccuracy,
    double HeldOutMatchedRate,
    double HeldOutAbstainRate,
    double HeldOutCorrectRate,
    double FalsePositiveRate,
    double NormalisationVariantAccuracy,
    bool Success,
    IReadOnlyList<E13BExpressionEvaluation> TrainingResults,
    IReadOnlyList<E13BExpressionEvaluation> HeldOutResults,
    IReadOnlyList<E13BExpressionEvaluation> NormalisationVariantResults);
