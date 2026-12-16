// Experiment one hundred and fourteen. The blind evaluator and the independent checker of receipts.
//
// BLINDNESS HERE IS A PROPERTY OF THE TYPE AND NOT A PROMISE.
// The evaluator accepts the record `BlindCase` that PHYSICALLY HAS NO fields: the name
// of the arm, the name of the damage, the expected outcome, the weight policy. Therefore it
// cannot know which branch "must lose" even if it wanted to.
// The fingerprint of this file is recorded in the raw data of the experiment.

using System.Security.Cryptography;
using System.Text;

namespace P11401Experiment;

// One case for the blind evaluation: an opaque key, the prompt, the actual
// answer of the model and the reference. Nothing more is given to the evaluator.
public sealed record BlindCase(string OpaqueId, string Prompt, string Answer, string Gold);

// The verdict over one case.
public sealed record BlindVerdict(string OpaqueId, string Answer, string Gold, bool Exact, int AnswerLength);

// The summary of the blind evaluation.
public sealed record BlindSummary(int Total, int Correct, double Accuracy, BlindVerdict[] Verdicts);

public static class BlindEvaluator
{
    // The evaluation is strictly by a match of the whole answer with the reference. A search for a piece of text
    // inside the answer is forbidden here: it accepts "already" instead of "ready".
    public static BlindSummary Evaluate(IReadOnlyList<BlindCase> cases)
    {
        var verdicts = new BlindVerdict[cases.Count];
        int correct = 0;
        for (int i = 0; i < cases.Count; i++)
        {
            var item = cases[i];
            bool exact = string.Equals(item.Answer, item.Gold, StringComparison.Ordinal);
            if (exact) correct++;
            verdicts[i] = new BlindVerdict(item.OpaqueId, item.Answer, item.Gold, exact, item.Answer.Length);
        }

        return new BlindSummary(cases.Count, correct,
            cases.Count == 0 ? 0d : (double)correct / cases.Count, verdicts);
    }

    // The threshold of degeneration: how many rows of the panel A CONSTANT answerer closes
    // that always gives one and the same character. Any claim about the accuracy
    // is compared with this threshold and not with zero.
    public static (string BestConstant, int Rows, int Total, double Share) DegeneracyThreshold(
        IReadOnlyList<BlindCase> cases)
    {
        var candidates = cases.Select(c => c.Gold).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal);
        string best = "";
        int bestRows = -1;
        foreach (var candidate in candidates)
        {
            int rows = cases.Count(c => string.Equals(c.Gold, candidate, StringComparison.Ordinal));
            if (rows > bestRows)
            {
                bestRows = rows;
                best = candidate;
            }
        }

        return (best, Math.Max(0, bestRows), cases.Count,
            cases.Count == 0 ? 0d : (double)Math.Max(0, bestRows) / cases.Count);
    }

    public static string FileFingerprint(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
}

// The result of the independent check of the receipt of a step.
public sealed record ReceiptVerdict(
    string ArmId,
    bool Accepted,
    string[] Refusals,
    int RecomputedActiveCount,
    float RecomputedDenominator,
    double WorstNormalizedWeightDifference);

public static class ReceiptVerifier
{
    // An independent recomputation of the membership and the denominator. The checker does NOT trust
    // the fields of the receipt: it recomputes them anew from the raw weights of the admitted
    // material and the declared policy, then compares with what is recorded.
    //
    // `admittedRawWeights` is taken from a separate receipt of the preparation of the pairs and not
    // from the receipt of the step being checked: otherwise a forgery of a raw weight would stay
    // unnoticed.
    public static ReceiptVerdict Verify(StepReceipt receipt, IReadOnlyList<float> admittedRawWeights, float tolerance)
    {
        var refusals = new List<string>();

        if (receipt.Pairs.Length != admittedRawWeights.Count)
            refusals.Add("число пар в расписке не совпадает с числом допущенных пар материала");

        // The declared mark of the exclusion of zero must correspond to the policy.
        if (receipt.ZeroExcludedDeclared != (receipt.Policy == WeightPolicy.ZeroExclusion))
            refusals.Add("отметка исключения нуля не соответствует объявленной политике веса");

        int pairs = Math.Min(receipt.Pairs.Length, admittedRawWeights.Count);

        // The raw weight of every pair must match the weight of the admitted material.
        for (int i = 0; i < pairs; i++)
        {
            if (receipt.Pairs[i].RawWeight != admittedRawWeights[i])
                refusals.Add($"сырой вес пары {receipt.Pairs[i].PairId} в расписке ({receipt.Pairs[i].RawWeight}) " +
                             $"не совпадает с весом допущенного материала ({admittedRawWeights[i]})");
        }

        // The recomputation of the membership by the weights of the material and the declared policy.
        var recomputedActive = new bool[pairs];
        int recomputedActiveCount = 0;
        for (int i = 0; i < pairs; i++)
        {
            recomputedActive[i] = ZeroWeightStepCopy.IsActive(admittedRawWeights[i], receipt.Policy);
            if (recomputedActive[i]) recomputedActiveCount++;
            if (recomputedActive[i] != receipt.Pairs[i].Active)
                refusals.Add($"членство пары {receipt.Pairs[i].PairId} в активном наборе не подтверждается пересчётом: " +
                             $"в расписке {receipt.Pairs[i].Active}, по пересчёту {recomputedActive[i]}");
        }

        // The recomputation of the denominator of the averaging.
        var recomputedDenominator = ZeroWeightStepCopy.Denominator(admittedRawWeights, receipt.Policy);
        if (Math.Abs(recomputedDenominator - receipt.Denominator) > tolerance)
            refusals.Add($"знаменатель усреднения не подтверждается пересчётом: в расписке {receipt.Denominator}, " +
                         $"по пересчёту {recomputedDenominator}");

        if (recomputedActiveCount != receipt.ActivePairCount)
            refusals.Add($"число активных пар не подтверждается пересчётом: в расписке {receipt.ActivePairCount}, " +
                         $"по пересчёту {recomputedActiveCount}");

        // The recomputation of the normalized weights of the active pairs.
        double worst = 0d;
        for (int i = 0; i < pairs; i++)
        {
            float expected = recomputedActive[i]
                ? Math.Max(ZeroWeightStepCopy.WeightFloor, admittedRawWeights[i]) / recomputedDenominator
                : 0f;
            worst = Math.Max(worst, Math.Abs((double)expected - receipt.Pairs[i].NormalizedWeight));
        }

        if (worst > tolerance)
            refusals.Add($"нормированные веса не подтверждаются пересчётом, наибольшее расхождение {worst}");

        // An excluded pair has no right to have a single actual call.
        for (int i = 0; i < pairs; i++)
        {
            if (!receipt.Pairs[i].Active && (receipt.Pairs[i].ForwardCalls != 0 || receipt.Pairs[i].BackwardCalls != 0))
                refusals.Add($"исключённая пара {receipt.Pairs[i].PairId} имеет фактические вызовы, " +
                             "то есть исключение не состоялось до расчёта");
        }

        return new ReceiptVerdict(receipt.ArmId, refusals.Count == 0, refusals.ToArray(),
            recomputedActiveCount, recomputedDenominator, worst);
    }
}

// The analytic checks of the weight policy. Not a single call of the model, not a single
// update of the weights: this is the arithmetic of the policy itself and not a fourth training.
public sealed record PolicyControl(
    string Name,
    float[] RawWeights,
    string Policy,
    float Denominator,
    float[] NormalizedWeights,
    int ActivePairCount,
    bool NoUpdateContract,
    string HumanMeaning);

public static class PolicyControls
{
    public static PolicyControl Describe(string name, float[] rawWeights, WeightPolicy policy, string humanMeaning)
    {
        var denominator = ZeroWeightStepCopy.Denominator(rawWeights, policy);
        int active = rawWeights.Count(w => ZeroWeightStepCopy.IsActive(w, policy));
        var normalized = rawWeights
            .Select(w => ZeroWeightStepCopy.IsActive(w, policy)
                ? Math.Max(ZeroWeightStepCopy.WeightFloor, w) / denominator
                : 0f)
            .ToArray();

        return new PolicyControl(name, rawWeights,
            policy == WeightPolicy.ZeroExclusion ? "исключение нуля" : "исходный нижний порог",
            denominator, normalized, active, active == 0, humanMeaning);
    }
}
