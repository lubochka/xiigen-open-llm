// Experiment one hundred and one. A narrow experimental adapter.
//
// WHAT THIS IS AND WHAT THIS IS NOT.
// This is a COPY OF THE CALL SEQUENCE of the product step of preference
// fine-tuning. It is needed because the product step
// `11.DPO/DpoTrainer.cs::StepVector` requires a live server permit to
// change the weights, and this permit cannot be issued to an external host of an experiment:
// the only factory of the permit is declared internal. The closure is measured
// in the experiment itself in two independent ways and is called a measurement and not
// an assumption.
//
// Each copied piece below is marked with the file and the lines of the source.
// The arithmetic of the model itself, the backward pass and the weight optimizer are the PRODUCT's,
// connected by a reference to the projects, not copied:
//   - forward pass:      03.TransformerModel/LlmModel.cs::Forward
//   - backward pass:     00.TensorCore/Core/Tensor.cs::Backward
//   - weight optimizer:  04.TrainingLoop/Optimizers/AdamW.cs::Step (line 57)
// Only the sequence is copied: who calls whom, with what
// multipliers and in what order.

using System.Security.Cryptography;
using System.Text;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TensorCore.Layers;
using TransformerModel;

namespace P10101Experiment;

// The result of one copied step: the same fields as the product DpoMetrics.
public sealed record CopiedStepMetrics(
    float Loss,
    float UnscaledLoss,
    float ChosenReward,
    float RejectedReward,
    float RewardMargin,
    float Accuracy,
    float[] PerPairMargin,
    float[] PerPairLoss,
    float[] PerPairChosenLogP,
    float[] PerPairRejectedLogP,
    float[] PerPairReferenceChosenLogP,
    float[] PerPairReferenceRejectedLogP);

// The graph of the policy's log-probabilities. A copy of the closed record
// 11.DPO/DpoTrainer.cs lines 1283-1288 (`PolicyLogProbGraph`).
public sealed record PolicyGraphCopy(Tensor Logits, Tensor Ids, Tensor Mask, float LogProbability, bool SumTargets);

public static class DpoStepCopy
{
    // A copy of the constant 11.DPO/DpoTrainer.cs line 334: `private const float Beta = 0.1f;`
    public const float Beta = 0.1f;

    // ------------------------------------------------------------------
    // A copy of the choice of the target mask: 11.DPO/DpoTrainer.cs lines 1131-1135
    // (`TargetMask`). With the exact version of the material the masks of the ANSWER are taken
    // and not the masks of the whole sequence.
    // ------------------------------------------------------------------
    public static Tensor TargetMask(DpoBatch batch, bool chosen)
        => batch.MaterialVersion == DpoExactPairMaterial.Version
            ? (chosen ? batch.ChosenResponseMask! : batch.RejectedResponseMask!)
            : (chosen ? batch.ChosenMask : batch.RejectedMask);

    // ------------------------------------------------------------------
    // A copy of the computation of the target log-probabilities: 11.DPO/DpoTrainer.cs lines
    // 1166-1197 (`ComputeTargetLogProbs`). The shift by one: position i
    // predicts identifier i+1. With the exact material the SUM
    // over the positions of the answer is returned, with the old one the mean.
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
    // A copy of the reading of the reference: 11.DPO/DpoTrainer.cs lines 1137-1141
    // (`BatchLogProbs`). The reference goes WITHOUT a gradient graph: training: false.
    // The forward pass is the product's.
    // ------------------------------------------------------------------
    public static float ReferenceLogProbs(LlmModel reference, DpoBatch batch, bool chosen)
    {
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        return ComputeTargetLogProbs(reference.Forward(ids, training: false), ids,
            TargetMask(batch, chosen), batch.MaterialVersion == DpoExactPairMaterial.Version);
    }

    // ------------------------------------------------------------------
    // A copy of the reading of the policy with the building of the graph: 11.DPO/DpoTrainer.cs lines
    // 1144-1160 (`ForwardPolicyBatchLogProbs` and `ForwardPolicyLogProbs`).
    // The policy goes WITH the graph: training: true.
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
    // A copy of the training objective: 11.DPO/DpoTrainer.cs lines 1261-1283
    // (`ObjectiveTerms`, `ExactObjective`, `LogOnePlusPositive`).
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

    // A copy of the old objective 11.DPO/DpoTrainer.cs line 1263: it is needed only for
    // the reference check of the measuring tool, it does not take part in the training of this experiment.
    public static (float Loss, float Derivative) LegacyObjective(float margin)
    {
        float sigmoid = 1f / (1f + MathF.Exp(-margin));
        return (-MathF.Log(sigmoid + 1e-8f), sigmoid - 1f);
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
    // A copy of the backward pass over the log-probabilities: 11.DPO/DpoTrainer.cs lines
    // 1202-1247 (`BackwardLogProbs`). The accumulation of the gradient into the logits, then
    // the PRODUCT backward pass `Tensor.Backward`.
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
    // A copy of the BODY of the step: 11.DPO/DpoTrainer.cs lines 941-1074 (`StepVectorCore`),
    // without the server permit (lines 937-939), without the reservation of the name and
    // the publication (lines 1358-1400): an external host has no means of obtaining them.
    //
    // If applyOptimizer = false, the optimizer is NOT called and the gradients are not
    // accumulated into the weights: this mode is needed only to compare the copy with the product
    // evaluation on one and the same state.
    // ------------------------------------------------------------------
    public static CopiedStepMetrics StepVectorCopy(
        LlmModel policy,
        LlmModel reference,
        IReadOnlyList<DpoVectorBatch> batches,
        AdamWLike optimizer,
        float learningRate,
        bool applyOptimizer)
    {
        if (batches.Count == 0)
            throw new ArgumentException("нужен хотя бы один пакет пар предпочтений");

        float lossSum = 0f;
        float unscaledLossSum = 0f;
        float chosenRewardSum = 0f;
        float rejectedRewardSum = 0f;
        float marginSum = 0f;
        float accuracySum = 0f;

        // A copy of line 959: the lower bound and the normalisation of the pair's weight.
        var totalWeight = Math.Max(1e-6f, batches.Sum(batch => Math.Max(0.01f, batch.Weight)));

        var perMargin = new float[batches.Count];
        var perLoss = new float[batches.Count];
        var perPolChosen = new float[batches.Count];
        var perPolRejected = new float[batches.Count];
        var perRefChosen = new float[batches.Count];
        var perRefRejected = new float[batches.Count];

        for (int index = 0; index < batches.Count; index++)
        {
            var vectorBatch = batches[index];
            var batch = vectorBatch.Batch;

            // A copy of lines 963-968.
            var vectorWeight = Math.Max(0.01f, vectorBatch.Weight) / totalWeight;
            var vectorSignal = VectorSignal(vectorBatch.TeachingVector);
            var scaledWeight = vectorWeight * vectorSignal;

            // A copy of lines 988-1008: the reference without the graph, the policy with the graph.
            // The memory of the reference's answers is switched off in the open constructor
            // (11.DPO/DpoTrainer.cs line 433), so the copy does not cache either.
            float refChosenLogP = ReferenceLogProbs(reference, batch, chosen: true);
            float refRejectedLogP = ReferenceLogProbs(reference, batch, chosen: false);
            var polChosen = ForwardPolicyLogProbs(policy, batch, chosen: true);
            var polRejected = ForwardPolicyLogProbs(policy, batch, chosen: false);

            // A copy of lines 1010-1016.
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
            }

            // A copy of lines 1028-1037.
            lossSum += loss * scaledWeight;
            unscaledLossSum += loss * vectorWeight;
            chosenRewardSum += chosenReward * vectorWeight;
            rejectedRewardSum += rejectedReward * vectorWeight;
            marginSum += margin * vectorWeight;
            accuracySum += (margin > 0 ? 1f : 0f) * vectorWeight;

            perMargin[index] = margin;
            perLoss[index] = loss;
            perPolChosen[index] = polChosen.LogProbability;
            perPolRejected[index] = polRejected.LogProbability;
            perRefChosen[index] = refChosenLogP;
            perRefRejected[index] = refRejectedLogP;
        }

        if (applyOptimizer)
        {
            // A copy of lines 1349-1356 (`ApplyOptimizer`): the PRODUCT optimizer
            // is called ONCE for the whole set and sees only the parameters with
            // an allowed gradient, so the frozen ones are protected.
            optimizer.StepTrainable(policy, learningRate);
            // A copy of line 1047.
            policy.ZeroGrad();
        }
        else
        {
            // The comparison mode: the graph is built, but not a single weight and not a single moment
            // changes; the gradients, if they have accumulated somewhere, are zeroed.
            policy.ZeroGrad();
        }

        return new CopiedStepMetrics(lossSum, unscaledLossSum, chosenRewardSum, rejectedRewardSum,
            marginSum, accuracySum, perMargin, perLoss, perPolChosen, perPolRejected, perRefChosen, perRefRejected);
    }

    // The wrapper around the PRODUCT weight optimizer. The step itself is computed by
    // 04.TrainingLoop/Optimizers/AdamW.cs lines 57-108; here there is only the selection
    // of the parameters, verbatim as in 11.DPO/DpoTrainer.cs lines 1352-1354.
    public sealed class AdamWLike(TrainingLoop.Optimizers.AdamW optimizer)
    {
        public TrainingLoop.Optimizers.AdamW Optimizer { get; } = optimizer;

        public void StepTrainable(LlmModel policy, float learningRate)
            => Optimizer.Step(policy.Parameters().Where(parameter => parameter.Value.RequiresGrad), learningRate);
    }

    // ------------------------------------------------------------------
    // The measuring tool of the answer's rightness. The comparison of the WHOLE only token and
    // not a search for a piece of text: experiment ninety-nine accepted "already" instead of
    // "ready" precisely by searching for a piece, and experiment one hundred showed that the search for a piece errs
    // on two references out of five.
    // ------------------------------------------------------------------
    public static bool ExactAnswer(string actual, string gold) => string.Equals(actual, gold, StringComparison.Ordinal);

    public static bool SubstringAnswer(string actual, string gold) => actual.Contains(gold, StringComparison.Ordinal);

    // The fingerprint of a string: it is used for the inventories and for the fingerprints of the state.
    public static string ShaText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public static string ShaBytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The fingerprint of the parameters: trainable or frozen, in the order of the keys.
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
}
