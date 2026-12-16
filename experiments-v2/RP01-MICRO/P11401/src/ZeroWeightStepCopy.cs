// Experiment one hundred and fourteen. A narrow experimental adapter.
//
// WHAT THIS IS AND WHAT IT IS NOT.
// This is A COPY OF THE SEQUENCE OF CALLS of the product step of further
// preference training `11.DPO/DpoTrainer.cs::StepVectorCore` (lines 919-1073).
// The copy is needed because the product step takes a live server permission to
// change the weights (line 939, `AcquireMutationPermit`), and there is nothing with which to issue this
// permission to an external host of an experiment: the factory of the permission is internal.
//
// The arithmetic of the model itself is THE PRODUCT one and is attached by a reference to the projects:
//   - the forward pass:           03.TransformerModel/LlmModel.cs::Forward
//   - the backward pass:          00.TensorCore/Core/Tensor.cs::Backward
//   - the updater of the weights: 04.TrainingLoop/Optimizers/AdamW.cs::Step
// Only the sequence is copied: who calls whom, with which
// multipliers and in which order. The product code is not changed by this experiment.
//
// THE ONLY FACTOR OF THE EXPERIMENT is the weight policy of a pair before the averaging:
//   - the original policy of a lower threshold (arm A): the weight of every pair is raised
//     to one hundredth, and the same raised weight goes into the denominator of the averaging;
//   - the proposed exclusion of zero (arm B): a pair with a weight of exactly zero
//     is thrown out BEFORE the loss, the gradient and the averaging; positive weights
//     are normalized as usual.
// Everything else is the same in both arms: the same data, the same initial
// state, the same updater of the weights, the same thresholds.

using System.Security.Cryptography;
using System.Text;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TensorCore.Layers;
using TransformerModel;

namespace P11401Experiment;

// The weight policy of a pair. This is the only factor of the comparison.
public enum WeightPolicy
{
    // The original code: a lower threshold of one hundredth both in the weight of a pair and in the denominator.
    OriginalClampFloor = 0,

    // The proposed contract: a weight of exactly zero excludes the pair before any computation.
    ZeroExclusion = 1,
}

// A receipt over one pair inside one training step.
public sealed record PairWeightReceipt(
    string PairId,
    float RawWeight,
    bool Active,
    float ClampedWeight,
    float NormalizedWeight,
    float VectorSignal,
    float ScaledWeight,
    float? Loss,
    float? Margin,
    float? GradientMargin,
    float? PolicyChosenLogP,
    float? PolicyRejectedLogP,
    float? ReferenceChosenLogP,
    float? ReferenceRejectedLogP,
    int ForwardCalls,
    int BackwardCalls);

// The full receipt of one step: the raw weights, the active set, the denominator,
// the loss, the actual calls and the declared contract of the exclusion of zero.
public sealed record StepReceipt(
    string ArmId,
    WeightPolicy Policy,
    bool ZeroExcludedDeclared,
    int RawPairCount,
    int ActivePairCount,
    float Denominator,
    float Loss,
    float UnscaledLoss,
    float ChosenReward,
    float RejectedReward,
    float RewardMargin,
    float Accuracy,
    int OptimizerCalls,
    int ForwardCalls,
    int BackwardCalls,
    PairWeightReceipt[] Pairs);

// The counters of the actual calls. The numbers of the budget are taken from here and not from the plan.
public sealed class CallLedger
{
    public int TrainForward;
    public int TrainBackward;
    public int OptimizerCalls;
    public int ReadoutGeneration;
    public int ReadoutScoring;
    public int ExtraForward;
    public int Warmups;
}

// The graph of the policy's log-probabilities. A copy of the closed record
// 11.DPO/DpoTrainer.cs lines 1283-1288 (`PolicyLogProbGraph`).
public sealed record PolicyGraphCopy(Tensor Logits, Tensor Ids, Tensor Mask, float LogProbability, bool SumTargets);

public static class ZeroWeightStepCopy
{
    // A copy of the constant 11.DPO/DpoTrainer.cs line 334: `private const float Beta = 0.1f;`
    public const float Beta = 0.1f;

    // A copy of the lower threshold of the weight from lines 958 and 963 of the source file.
    public const float WeightFloor = 0.01f;

    // A copy of the lower protection of the denominator from line 958.
    public const float DenominatorFloor = 1e-6f;

    // ------------------------------------------------------------------
    // A copy of the choice of the mask of the target: 11.DPO/DpoTrainer.cs, lines 1131-1135
    // (`TargetMask`). With the exact version of the material the masks of THE ANSWER are taken.
    // ------------------------------------------------------------------
    public static Tensor TargetMask(DpoBatch batch, bool chosen)
        => batch.MaterialVersion == DpoExactPairMaterial.Version
            ? (chosen ? batch.ChosenResponseMask! : batch.RejectedResponseMask!)
            : (chosen ? batch.ChosenMask : batch.RejectedMask);

    // ------------------------------------------------------------------
    // A copy of the count of the log probabilities of the target: 11.DPO/DpoTrainer.cs, lines
    // 1166-1197 (`ComputeTargetLogProbs`). A shift by one: position i
    // predicts the identifier i+1. The exact material gives THE SUM over
    // the positions of the answer, the old one the average.
    // ------------------------------------------------------------------
    public static float ComputeTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets)
    {
        int t = logits.Shape.Dimensions[1];
        int v = logits.Shape.Dimensions[2];

        float sum = 0f;
        float cnt = 0f;

        for (int i = 0; i < t - 1; i++)
        {
            float maskVal = mask.Data[i + 1];
            if (maskVal == 0f) continue;

            int targetId = (int)ids.Data[i + 1];

            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal)
                    maxVal = logits.Data[i * v + j];

            float logSumExp = 0f;
            for (int j = 0; j < v; j++)
                logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
            logSumExp = MathF.Log(logSumExp);

            float logP = logits.Data[i * v + targetId] - maxVal - logSumExp;
            sum += logP * maskVal;
            cnt += maskVal;
        }

        return sumTargets ? sum : cnt > 0f ? sum / cnt : 0f;
    }

    // ------------------------------------------------------------------
    // A copy of the reading of the reference: 11.DPO/DpoTrainer.cs, lines 1137-1141
    // (`BatchLogProbs`). The reference goes WITHOUT a graph of gradients: training: false.
    // ------------------------------------------------------------------
    public static float ReferenceLogProbs(LlmModel reference, DpoBatch batch, bool chosen)
    {
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        return ComputeTargetLogProbs(reference.Forward(ids, training: false), ids,
            TargetMask(batch, chosen), batch.MaterialVersion == DpoExactPairMaterial.Version);
    }

    // ------------------------------------------------------------------
    // A copy of the reading of the policy with the building of the graph: 11.DPO/DpoTrainer.cs, lines
    // 1144-1160. The policy goes WITH a graph: training: true.
    // ------------------------------------------------------------------
    public static PolicyGraphCopy ForwardPolicyLogProbs(LlmModel policy, DpoBatch batch, bool chosen)
    {
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        var mask = TargetMask(batch, chosen);
        bool sumTargets = batch.MaterialVersion == DpoExactPairMaterial.Version;
        var logits = policy.Forward(ids, training: true);
        return new PolicyGraphCopy(logits, ids, mask, ComputeTargetLogProbs(logits, ids, mask, sumTargets), sumTargets);
    }

    // ------------------------------------------------------------------
    // A copy of the aim of the training: 11.DPO/DpoTrainer.cs, lines 1261-1283.
    // The exact material uses the stable form of softplus(-margin).
    // ------------------------------------------------------------------
    public static (float Loss, float Derivative) ExactObjective(float margin)
    {
        var tail = MathF.Exp(-MathF.Abs(margin));
        var loss = MathF.Max(0f, -margin) + LogOnePlusPositive(tail);
        var derivative = margin >= 0f ? -tail / (1f + tail) : -1f / (1f + tail);
        return (loss, derivative);
    }

    // A copy of 11.DPO/DpoTrainer.cs lines 1278-1283.
    public static float LogOnePlusPositive(float z)
    {
        var sum = 1d + z;
        return sum == 1d ? z : (float)(Math.Log(sum) * (z / (sum - 1d)));
    }

    // ------------------------------------------------------------------
    // A copy of the density of the training vector: 11.DPO/DpoTrainer.cs lines
    // 1290-1296 (`VectorSignal`). An empty vector gives exactly one.
    // ------------------------------------------------------------------
    public static float VectorSignal(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0) return 1f;
        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
    }

    // ------------------------------------------------------------------
    // A copy of the backward pass over the log probabilities: 11.DPO/DpoTrainer.cs,
    // lines 1202-1247. The accumulation of the gradient into the logits, then THE PRODUCT
    // backward pass `Tensor.Backward`.
    // ------------------------------------------------------------------
    public static void BackwardLogProbs(PolicyGraphCopy graph, float upstream)
    {
        var logits = graph.Logits;
        var ids = graph.Ids;
        var mask = graph.Mask;
        int t = logits.Shape.Dimensions[1];
        int v = logits.Shape.Dimensions[2];

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits);

        float cnt = 0f;
        for (int i = 0; i < t - 1; i++)
            cnt += mask.Data[i + 1];
        if (cnt <= 0f) return;

        float scale = graph.SumTargets ? upstream : upstream / cnt;

        for (int i = 0; i < t - 1; i++)
        {
            if (mask.Data[i + 1] == 0f) continue;
            float targetScale = scale * mask.Data[i + 1];

            int targetId = (int)ids.Data[i + 1];

            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal) maxVal = logits.Data[i * v + j];

            float expSum = 0f;
            var expVals = new float[v];
            for (int j = 0; j < v; j++)
            {
                expVals[j] = MathF.Exp(logits.Data[i * v + j] - maxVal);
                expSum += expVals[j];
            }

            for (int j = 0; j < v; j++)
            {
                float sm = expVals[j] / expSum;
                float oh = j == targetId ? 1f : 0f;
                logits.Grad.Data[i * v + j] += (oh - sm) * targetScale;
            }
        }

        logits.Backward(logits.Grad);
    }

    // ------------------------------------------------------------------
    // THE ONLY FACTOR. The selection of the active pairs and the denominator of the averaging.
    //
    // The original policy is a verbatim copy of line 958: the denominator receives
    // the sum of the weights of ALL pairs raised to one hundredth, including the pair with the weight
    // zero. Therefore a pair with the weight zero has an influence twice: by its raised weight and
    // by diluting the denominator for the other pairs.
    //
    // The proposed policy of the exclusion of zero: a pair with a weight of EXACTLY zero does not
    // get into the active set, and its weight does not get into the denominator. A small
    // positive weight (for example one millionth) is not considered zero and
    // stays active: this is a direct requirement of the passport.
    // ------------------------------------------------------------------
    public static bool IsActive(float rawWeight, WeightPolicy policy)
        => policy != WeightPolicy.ZeroExclusion || rawWeight != 0f;

    public static float Denominator(IReadOnlyList<float> rawWeights, WeightPolicy policy)
    {
        float sum = 0f;
        for (int i = 0; i < rawWeights.Count; i++)
            if (IsActive(rawWeights[i], policy))
                sum += Math.Max(WeightFloor, rawWeights[i]);
        return Math.Max(DenominatorFloor, sum);
    }

    // ------------------------------------------------------------------
    // A copy of THE BODY of the step: 11.DPO/DpoTrainer.cs, lines 941-1073
    // (`StepVectorCore`), without the server permission (line 939) and without
    // the reservation of a name and the publication (line 1070): an external host has nowhere
    // to take them from.
    //
    // If applyOptimizer = false, the updater is NOT called and not a single weight and
    // not a single moment changes: this mode is needed only to compare the copy with
    // the product evaluation on one and the same state.
    // ------------------------------------------------------------------
    public static StepReceipt StepVectorCopy(
        string armId,
        LlmModel policy,
        LlmModel reference,
        IReadOnlyList<DpoVectorBatch> batches,
        IReadOnlyList<string> pairIds,
        AdamWLike optimizer,
        float learningRate,
        WeightPolicy weightPolicy,
        bool applyOptimizer,
        CallLedger ledger)
    {
        // A copy of lines 923-924: an empty input has no right to publish a step.
        if (batches.Count == 0)
            throw new ArgumentException("нужен хотя бы один пакет пар предпочтений");

        float lossSum = 0f;
        float unscaledLossSum = 0f;
        float chosenRewardSum = 0f;
        float rejectedRewardSum = 0f;
        float marginSum = 0f;
        float accuracySum = 0f;

        var rawWeights = batches.Select(b => b.Weight).ToArray();

        // The denominator of the averaging is computed BEFORE the loss and the gradient, exactly where
        // it is computed in the original code (line 958).
        var denominator = Denominator(rawWeights, weightPolicy);

        var receipts = new PairWeightReceipt[batches.Count];
        int stepForward = 0;
        int stepBackward = 0;
        int activeCount = 0;

        for (int index = 0; index < batches.Count; index++)
        {
            var vectorBatch = batches[index];
            var batch = vectorBatch.Batch;
            var pairId = index < pairIds.Count ? pairIds[index] : "pair-" + index;
            var raw = vectorBatch.Weight;
            var active = IsActive(raw, weightPolicy);
            var clamped = Math.Max(WeightFloor, raw);
            var vectorSignal = VectorSignal(vectorBatch.TeachingVector);

            if (!active)
            {
                // An excluded pair receives not a single forward pass, not
                // a single backward pass and adds not a single share to
                // the loss. Zero fields of the receipt mean "it was not computed" and not
                // "it was computed and came out zero".
                receipts[index] = new PairWeightReceipt(pairId, raw, false, clamped, 0f, vectorSignal, 0f,
                    null, null, null, null, null, null, null, 0, 0);
                continue;
            }

            activeCount++;

            // A copy of lines 963-967.
            var normalizedWeight = clamped / denominator;
            var scaledWeight = normalizedWeight * vectorSignal;

            // A copy of lines 988-1008: the reference without the graph, the policy with the graph.
            // The memory of the reference's answers is switched off in the open constructor
            // (11.DPO/DpoTrainer.cs line 433), so the copy does not cache either.
            float refChosenLogP = ReferenceLogProbs(reference, batch, chosen: true);
            float refRejectedLogP = ReferenceLogProbs(reference, batch, chosen: false);
            var polChosen = ForwardPolicyLogProbs(policy, batch, chosen: true);
            var polRejected = ForwardPolicyLogProbs(policy, batch, chosen: false);
            stepForward += 4;

            // A copy of lines 1011-1016.
            float chosenReward = Beta * (polChosen.LogProbability - refChosenLogP);
            float rejectedReward = Beta * (polRejected.LogProbability - refRejectedLogP);
            float margin = chosenReward - rejectedReward;
            var objective = ExactObjective(margin);
            float loss = objective.Loss;
            float gradMargin = objective.Derivative * scaledWeight;

            if (applyOptimizer)
            {
                // A copy of lines 1021-1024: the opposite signs strengthen
                // the preferred answer and weaken the rejected one.
                BackwardLogProbs(polChosen, gradMargin * Beta);
                BackwardLogProbs(polRejected, -gradMargin * Beta);
                stepBackward += 2;
            }

            // A copy of lines 1029-1039. The material of the experiment is exact, so the branch
            // of exact pairs takes the scaled weight (line 1029).
            lossSum += loss * scaledWeight;
            unscaledLossSum += loss * normalizedWeight;
            chosenRewardSum += chosenReward * normalizedWeight;
            rejectedRewardSum += rejectedReward * normalizedWeight;
            marginSum += margin * normalizedWeight;
            accuracySum += (margin > 0 ? 1f : 0f) * normalizedWeight;

            receipts[index] = new PairWeightReceipt(pairId, raw, true, clamped, normalizedWeight, vectorSignal,
                scaledWeight, loss, margin, gradMargin, polChosen.LogProbability, polRejected.LogProbability,
                refChosenLogP, refRejectedLogP, 4, applyOptimizer ? 2 : 0);
        }

        int optimizerCalls = 0;
        if (applyOptimizer)
        {
            // A copy of lines 1046-1049 (`ApplyOptimizer`): THE PRODUCT updater
            // is called ONCE for the whole set and sees only the parameters with
            // a permitted gradient, so the frozen ones are protected.
            optimizer.StepTrainable(policy, learningRate);
            optimizerCalls = 1;
            policy.ZeroGrad();
        }
        else
        {
            // The mode of comparison: the graph is built, but not a single weight and not a single moment
            // changes; the accumulated gradients are zeroed.
            policy.ZeroGrad();
        }

        ledger.TrainForward += stepForward;
        ledger.TrainBackward += stepBackward;
        ledger.OptimizerCalls += optimizerCalls;

        return new StepReceipt(armId, weightPolicy, weightPolicy == WeightPolicy.ZeroExclusion,
            batches.Count, activeCount, denominator, lossSum, unscaledLossSum, chosenRewardSum,
            rejectedRewardSum, marginSum, accuracySum, optimizerCalls, stepForward, stepBackward, receipts);
    }

    // A wrapper around THE PRODUCT updater of the weights. The step itself is computed by
    // 04.TrainingLoop/Optimizers/AdamW.cs; here is only the selection of the parameters,
    // verbatim as in 11.DPO/DpoTrainer.cs, lines 1352-1354.
    public sealed class AdamWLike(TrainingLoop.Optimizers.AdamW optimizer)
    {
        public TrainingLoop.Optimizers.AdamW Optimizer { get; } = optimizer;

        public void StepTrainable(LlmModel policy, float learningRate)
            => Optimizer.Step(policy.Parameters().Where(parameter => parameter.Value.RequiresGrad), learningRate);
    }

    // A comparison of THE WHOLE only token and not a search for a piece of text.
    public static bool ExactAnswer(string actual, string gold) => string.Equals(actual, gold, StringComparison.Ordinal);

    public static bool SubstringAnswer(string actual, string gold) => actual.Contains(gold, StringComparison.Ordinal);

    public static string ShaText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public static string ShaBytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The fingerprint of the parameters: the trained or the frozen ones, in the order of the keys.
    // This is a byte-for-byte comparison of the state: both the names and the bytes themselves go into the stream.
    public static string HashParameters(LlmModel model, bool trainable)
    {
        using var sha = SHA256.Create();
        foreach (var entry in model.GetCheckpointParameterEntries()
                     .Where(x => x.Parameter.Value.RequiresGrad == trainable)
                     .OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var keyBytes = Encoding.UTF8.GetBytes(entry.Key);
            sha.TransformBlock(keyBytes, 0, keyBytes.Length, null, 0);
            var data = entry.Parameter.Value.Data.SelectMany(BitConverter.GetBytes).ToArray();
            sha.TransformBlock(data, 0, data.Length, null, 0);
        }
        sha.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
    }

    // The log-probability of one identifier by the vector of logits.
    public static double LogProbability(float[] logits, int tokenId)
    {
        double max = logits.Max();
        double sum = logits.Sum(value => Math.Exp(value - max));
        return logits[tokenId] - max - Math.Log(sum);
    }

    // The last slice of the logits from the tensor [1, T, V].
    public static float[] LastLogits(Tensor logits)
    {
        int t = logits.Shape.Dimensions[1];
        int v = logits.Shape.Dimensions[2];
        var last = new float[v];
        Array.Copy(logits.Data, (t - 1) * v, last, 0, v);
        return last;
    }

    // The largest divergence by magnitude of two sets of numbers of the same length.
    public static double MaxAbsoluteDifference(IReadOnlyList<float> left, IReadOnlyList<float> right)
    {
        double worst = 0d;
        int count = Math.Min(left.Count, right.Count);
        for (int i = 0; i < count; i++)
            worst = Math.Max(worst, Math.Abs((double)left[i] - right[i]));
        return worst;
    }
}
