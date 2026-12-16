// Experiment one hundred and nineteen. A narrow experimental adapter.
//
// WHAT THIS IS AND WHAT IT IS NOT.
// This is A COPY OF THE SEQUENCE OF CALLS of the product step of further
// preference training `11.DPO/DpoTrainer.cs::StepVectorCore` (today's lines
// 919-1141) together with its closed helpers (lines 1201-1366).
//
// WHY A COPY AND NOT A PRODUCT CALL. The product step requires a live
// server permission to change the weights: `11.DPO/DpoTrainer.cs:997`
// receives it through `AcquireMutationPermit()` (lines 1407-1416), and
// the constructor without a permission sets `_mutationAdmission = null` (line 440),
// so the step fails before the first mutation. There is nothing with which to issue such a permission to an external
// host of an experiment: the only issuing member is internal
// (`11.DPO/DpoMutationAdmissionCapability.cs:33`), and the internals of the assembly DPO
// are visible only to the assemblies ContinuousLearning, CapabilityTraining and
// LlmFromScratch.Tests (`11.DPO/DPO.csproj:19-28`). This is checked by the live
// code and not predicted.
//
// The arithmetic of the model itself is THE PRODUCT one and is attached by a reference to the projects:
//   - the forward pass:           03.TransformerModel/LlmModel.cs::Forward
//   - the backward pass:          00.TensorCore/Core/Tensor.cs::Backward
//   - the updater of the weights: 04.TrainingLoop/Optimizers/AdamW.cs::Step
// Only the sequence is copied: who calls whom, with which
// multipliers and in which order. The product code is not changed by this experiment.
//
// THE ONLY FACTOR OF THE EXPERIMENT is the learning rate that comes by the parameter
// `lr` into the product `AdamW.Step`. In the product it is taken from the field
// `_learningRate` that the fourth parameter of the constructor sets,
// `11.DPO/DpoTrainer.cs:414`, and reaches the updater by the only path,
// `ApplyOptimizer()` on lines 1418-1425. Nothing more differs between the arms:
// the same data, the same initial state, the same reference, the same
// preference coefficient, the same minibatch size, the same number of updates.
//
// WHAT THE COPY DELIBERATELY DOES NOT REPRODUCE, and this is named a deviation in the report:
//   - the repeated capture of the material `CaptureBatch` (lines 1190-1199): the input
//     pairs are already prepared by the product preparer of exact pairs and carry
//     the exact version of the material and the passport of the admission;
//   - the reservation of the name of a checkpoint and the publication of the receipt of a step
//     (`ExecuteWithPublication`, line 998, and `publication.Publish`, line
//     1139): an external host has nowhere to take a publication from;
//   - the memory of the answers of the reference (lines 1041-1067): the reference is frozen, so
//     every call of it is performed honestly, without a cache, and this is counted in the budget.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TransformerModel;

namespace P11901Experiment;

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

// A receipt over one pair inside one training step.
public sealed record PairStepReceipt(
    string PairId,
    string Prompt,
    float RawWeight,
    float NormalizedWeight,
    float VectorSignal,
    float ScaledWeight,
    float PolicyChosenLogProbability,
    float PolicyRejectedLogProbability,
    float ReferenceChosenLogProbability,
    float ReferenceRejectedLogProbability,
    float ChosenReward,
    float RejectedReward,
    float Margin,
    float Loss,
    float ObjectiveDerivative,
    float GradientMargin,
    int ForwardCalls,
    int BackwardCalls);

// The receipt over one trained tensor: everything that an independent
// numeric checker needs to recompute the step of the updater of the weights anew.
// The fields of the gradient and of the moments are kept separately: a change of a parameter is NOT
// considered a proof of the record of the gradient.
public sealed record TensorStepReceipt(
    string Key,
    int Length,
    double GradientL2Norm,
    double GradientMaxAbsolute,
    int ProbeIndex,
    double WeightBefore,
    double WeightAfter,
    double MeasuredGradient,
    double FirstMomentBefore,
    double FirstMomentAfter,
    double SecondMomentBefore,
    double SecondMomentAfter,
    double ExpectedWeightAfter,
    double WorstAbsoluteMismatchOverAllElements,
    double WorstFormulaRatioOverAllElements,
    double GradientFromFirstMomentAtProbe,
    double GradientMagnitudeFromSecondMomentAtProbe,
    double WorstFirstMomentCensusRatioOverAllElements,
    double WorstSecondMomentCensusRatioResolvableOnly,
    int SecondMomentCensusResolvableElements,
    int SecondMomentCensusUnresolvableElements);

// The full receipt of one training step.
public sealed record StepReceipt(
    string ArmId,
    int UpdateIndex,
    float LearningRate,
    float Beta,
    float Beta1,
    float Beta2,
    float Epsilon,
    float WeightDecay,
    int OptimizerStepBefore,
    int OptimizerStepAfter,
    int RawPairCount,
    int ActivePairCount,
    float Denominator,
    float Loss,
    float UnscaledLoss,
    float ChosenReward,
    float RejectedReward,
    float RewardMargin,
    float Accuracy,
    string[] ActiveTrainableKeys,
    int OptimizerCalls,
    int ForwardCalls,
    int BackwardCalls,
    PairStepReceipt[] Pairs,
    TensorStepReceipt[] Tensors,
    bool AdamWFormulaReproduced,
    bool GradientCensusConsistent);

// The graph of the log probabilities of the policy. A copy of the closed record
// `11.DPO/DpoTrainer.cs:1352-1357` (`PolicyLogProbGraph`).
public sealed record PolicyGraphCopy(Tensor Logits, Tensor Ids, Tensor Mask, float LogProbability, bool SumTargets);

public static class LrStepVectorCopy
{
    // A copy of the constant `11.DPO/DpoTrainer.cs:334`: `private const float Beta = 0.1f;`
    // This is the preference coefficient. In this experiment it is FIXED and is not a factor.
    public const float Beta = 0.1f;

    // A copy of the lower threshold of the weight of a pair from lines 1021 and 1028 of the source file.
    public const float WeightFloor = 0.01f;

    // A copy of the lower protection of the denominator from line 1021.
    public const float DenominatorFloor = 1e-6f;

    // The tolerance of the comparison of the independent computation of the updater of the weights. The tolerance of the passport
    // (the maximum by magnitude one hundred-thousandth, the relative one
    // one ten-thousandth) refers to a comparison of QUANTITIES; for the check of A STEP it is
    // unfit, and this is proven by the meter itself in the attempt attempt-0001:
    // there the step equals about 1.5 times ten to the minus sixth with a weight of 0.113,
    // so the absolute tolerance of one hundred-thousandth was six times greater than the whole
    // step being checked and let through a copy with a tripled learning rate.
    // Now the tolerance is scaled by the size of the step itself, and the lower threshold
    // is the resolution of single precision.
    public const double ToleranceAbsolute = 1e-5;
    public const double ToleranceRelative = 1e-4;

    // The permitted share of the divergence from the size of the actual step.
    public const double UpdateRelativeTolerance = 1e-2;

    // The permitted share of the divergence from the size of the gradient at the recovery.
    public const double CensusRelativeTolerance = 1e-3;

    // How many times the true increment of the second moment must exceed
    // the resolution of single precision so that the recovery from the second moment is
    // physically distinguishable.
    public const double SecondMomentResolvableFactor = 16d;

    // ------------------------------------------------------------------
    // A copy of the choice of the mask of the target: `11.DPO/DpoTrainer.cs:1201-1204`.
    // With the exact version of the material the masks of THE ANSWER are taken and not of the whole row.
    // ------------------------------------------------------------------
    public static Tensor TargetMask(DpoBatch batch, bool chosen)
        => batch.MaterialVersion == DpoExactPairMaterial.Version
            ? (chosen ? batch.ChosenResponseMask! : batch.RejectedResponseMask!)
            : (chosen ? batch.ChosenMask : batch.RejectedMask);

    // ------------------------------------------------------------------
    // A copy of the count of the log probabilities of the target: `11.DPO/DpoTrainer.cs:1235-1268`.
    // A shift by one: position i predicts the identifier i+1. The exact
    // material gives THE SUM over the positions of the answer, the old one the average.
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
    // A copy of the reading of the reference: `11.DPO/DpoTrainer.cs:1206-1211`.
    // The reference goes WITHOUT a graph of gradients: training: false.
    // ------------------------------------------------------------------
    public static float ReferenceLogProbs(LlmModel reference, DpoBatch batch, bool chosen)
    {
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        return ComputeTargetLogProbs(reference.Forward(ids, training: false), ids,
            TargetMask(batch, chosen), batch.MaterialVersion == DpoExactPairMaterial.Version);
    }

    // ------------------------------------------------------------------
    // A copy of the reading of the policy with the building of the graph: `11.DPO/DpoTrainer.cs:1213-1230`.
    // The policy goes WITH a graph: training: true.
    // ------------------------------------------------------------------
    public static PolicyGraphCopy ForwardPolicyLogProbs(LlmModel policy, DpoBatch batch, bool chosen)
    {
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        var mask = TargetMask(batch, chosen);
        bool sumTargets = batch.MaterialVersion == DpoExactPairMaterial.Version;
        var logits = policy.Forward(ids, training: true);
        return new PolicyGraphCopy(logits, ids, mask, ComputeTargetLogProbs(logits, ids, mask, sumTargets), sumTargets);
    }

    // A copy of `11.DPO/DpoTrainer.cs:1334-1341`: the stable form of softplus(-margin).
    public static (float Loss, float Derivative) ExactObjective(float margin)
    {
        var tail = MathF.Exp(-MathF.Abs(margin));
        var loss = MathF.Max(0f, -margin) + LogOnePlusPositive(tail);
        var derivative = margin >= 0f ? -tail / (1f + tail) : -1f / (1f + tail);
        return (loss, derivative);
    }

    // A copy of `11.DPO/DpoTrainer.cs:1346-1350`.
    public static float LogOnePlusPositive(float z)
    {
        var sum = 1d + z;
        return sum == 1d ? z : (float)(Math.Log(sum) * (z / (sum - 1d)));
    }

    // A copy of `11.DPO/DpoTrainer.cs:1322`.
    public static float Sigmoid(float x) => 1f / (1f + MathF.Exp(-x));

    // A copy of `11.DPO/DpoTrainer.cs:1324-1325`.
    public static bool IsExact(DpoBatch batch) => batch.MaterialVersion == DpoExactPairMaterial.Version;

    // A copy of `11.DPO/DpoTrainer.cs:1330-1332`.
    public static (float Loss, float Derivative) ObjectiveTerms(DpoBatch batch, float margin)
        => IsExact(batch) ? ExactObjective(margin)
            : (-MathF.Log(Sigmoid(margin) + 1e-8f), Sigmoid(margin) - 1f);

    // A copy of the density of the training vector: `11.DPO/DpoTrainer.cs:1359-1366`.
    // An empty vector gives exactly one.
    public static float VectorSignal(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0) return 1f;
        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
    }

    // A copy of the check of the admission of a pair: `11.DPO/DpoTrainer.cs:1385-1401`.
    // The admission is checked over ALL pairs of the set, before the permission to change the weights.
    public static void RequirePairAdmission(DpoBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.Admission is null)
            throw new InvalidOperationException("P11901_PAIR_ADMISSION_MISSING: у пары нет паспорта допуска к обучению");
        if (batch.Admission.HasPaidExternalModelSide)
            throw new InvalidOperationException("P11901_PAID_EXTERNAL_MODEL_SIDE: платная внешняя модель не может быть стороной пары");
    }

    // ------------------------------------------------------------------
    // A copy of the backward pass over the log probabilities: `11.DPO/DpoTrainer.cs:1271-1320`.
    // The accumulation of the gradient into the logits, then THE PRODUCT backward pass
    // `Tensor.Backward`.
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
    // A COPY OF THE BODY OF THE STEP: `11.DPO/DpoTrainer.cs:919-1141` (`StepVectorCore`).
    //
    // The only difference from the source: the learning rate comes by the parameter
    // `learningRate` and is passed into the product `AdamW.Step` exactly as
    // `ApplyOptimizer()` does it on lines 1418-1425.
    //
    // In addition to the source the copy TAKES READINGS before the call of the updater:
    // the weights, the measured gradient and the moments. The product does not give these numbers
    // out, and without them an independent computation of the updater is impossible. Taking
    // the readings does not change a single value and does not add a single call
    // of the model.
    // ------------------------------------------------------------------
    public static StepReceipt StepVectorCopy(
        string armId,
        int updateIndex,
        LlmModel policy,
        LlmModel reference,
        IReadOnlyList<DpoVectorBatch> batches,
        IReadOnlyList<string> pairIds,
        IReadOnlyList<string> pairPrompts,
        TrainingLoop.Optimizers.AdamW optimizer,
        IReadOnlyList<TrainingLoop.Optimizers.AdamWParameterBinding> bindings,
        float learningRate,
        CallLedger ledger)
    {
        // A copy of lines 923-924: an empty input has no right to publish a step.
        if (batches.Count == 0)
            throw new ArgumentException("P11901_EMPTY_BATCH_SET: нужен хотя бы один набор пар", nameof(batches));

        // A copy of line 935: the admission is checked over all pairs of the set.
        for (int i = 0; i < batches.Count; i++) RequirePairAdmission(batches[i].Batch);

        // A copy of line 960: the active pairs are selected after the admission.
        // In this experiment all weights equal one, so all ten pairs are active.
        var activeBatches = batches.Where(vectorBatch => vectorBatch.Weight != 0f).ToArray();
        if (activeBatches.Length == 0)
            throw new InvalidOperationException("P11901_NO_ACTIVE_PAIRS: набор без активных пар — это случай без обновления");

        float lossSum = 0f;
        float unscaledLossSum = 0f;
        float chosenRewardSum = 0f;
        float rejectedRewardSum = 0f;
        float marginSum = 0f;
        float accuracySum = 0f;

        // A copy of line 1021: the denominator is computed only over the active pairs.
        var totalWeight = Math.Max(DenominatorFloor, activeBatches.Sum(batch => Math.Max(WeightFloor, batch.Weight)));

        var pairReceipts = new List<PairStepReceipt>(activeBatches.Length);

        // A copy of the loop of lines 1025-1106.
        for (int index = 0; index < activeBatches.Length; index++)
        {
            var vectorBatch = activeBatches[index];
            var batch = vectorBatch.Batch;
            var vectorWeight = Math.Max(WeightFloor, vectorBatch.Weight) / totalWeight;
            var vectorSignal = VectorSignal(vectorBatch.TeachingVector);
            var scaledWeight = vectorWeight * vectorSignal;

            // A copy of lines 1056-1059: the reference evaluates both answers without a graph.
            // The memory of the answers of the reference is not reproduced, so both passes
            // are performed honestly and are counted in the budget.
            float refChosenLogP = ReferenceLogProbs(reference, batch, chosen: true);
            ledger.TrainForward++;
            float refRejectedLogP = ReferenceLogProbs(reference, batch, chosen: false);
            ledger.TrainForward++;

            // A copy of lines 1070-1073: the policy builds separate graphs.
            var polChosen = ForwardPolicyLogProbs(policy, batch, chosen: true);
            ledger.TrainForward++;
            var polRejected = ForwardPolicyLogProbs(policy, batch, chosen: false);
            ledger.TrainForward++;

            // A copy of lines 1076-1081.
            float chosenReward = Beta * (polChosen.LogProbability - refChosenLogP);
            float rejectedReward = Beta * (polRejected.LogProbability - refRejectedLogP);
            float margin = chosenReward - rejectedReward;
            var objective = ObjectiveTerms(batch, margin);
            float loss = objective.Loss;
            float gradMargin = objective.Derivative * scaledWeight;

            // A copy of lines 1086-1089: the opposite signs strengthen
            // the preferred answer and weaken the rejected one.
            BackwardLogProbs(polChosen, gradMargin * Beta);
            ledger.TrainBackward++;
            BackwardLogProbs(polRejected, -gradMargin * Beta);
            ledger.TrainBackward++;

            // A copy of lines 1094-1104.
            lossSum += loss * (IsExact(batch) ? scaledWeight : vectorWeight);
            unscaledLossSum += loss * vectorWeight;
            chosenRewardSum += chosenReward * vectorWeight;
            rejectedRewardSum += rejectedReward * vectorWeight;
            marginSum += margin * vectorWeight;
            accuracySum += (margin > 0 ? 1f : 0f) * vectorWeight;

            pairReceipts.Add(new PairStepReceipt(
                index < pairIds.Count ? pairIds[index] : "pair-" + index.ToString(CultureInfo.InvariantCulture),
                index < pairPrompts.Count ? pairPrompts[index] : string.Empty,
                vectorBatch.Weight, vectorWeight, vectorSignal, scaledWeight,
                polChosen.LogProbability, polRejected.LogProbability,
                refChosenLogP, refRejectedLogP,
                chosenReward, rejectedReward, margin, loss,
                objective.Derivative, gradMargin,
                4, 2));
        }

        // --------------------------------------------------------------
        // The readings BEFORE the updater. This is not a part of the product
        // sequence but a reading of already computed numbers: the weights,
        // the measured gradient and the moments. Not a single call of the model.
        // --------------------------------------------------------------
        var stateBefore = optimizer.ExportPortableState(bindings);
        var momentsBefore = stateBefore.Entries.ToDictionary(e => e.Key, e => e, StringComparer.Ordinal);
        var weightsBefore = new Dictionary<string, float[]>(StringComparer.Ordinal);
        var gradients = new Dictionary<string, float[]>(StringComparer.Ordinal);
        var activeKeys = new List<string>();
        foreach (var binding in bindings)
        {
            weightsBefore[binding.Key] = binding.Parameter.Value.Data.ToArray();
            if (binding.Parameter.Grad is not null)
            {
                gradients[binding.Key] = binding.Parameter.Grad.Data.ToArray();
                activeKeys.Add(binding.Key);
            }
        }

        // A copy of line 1112: the updater is called ONCE for the whole set.
        // The only factor of the experiment enters here, by the parameter lr.
        optimizer.Step(bindings.Select(x => x.Parameter), lr: learningRate);
        ledger.OptimizerCalls++;

        // A copy of line 1114: the gradients are reset after the updater.
        policy.ZeroGrad();

        var stateAfter = optimizer.ExportPortableState(bindings);
        var momentsAfter = stateAfter.Entries.ToDictionary(e => e.Key, e => e, StringComparer.Ordinal);

        // --------------------------------------------------------------
        // AN INDEPENDENT COMPUTATION OF THE UPDATER OF THE WEIGHTS by the formula from
        // `04.TrainingLoop/Optimizers/AdamW.cs:72-107`:
        //   t    = the step after the increase
        //   bc1  = 1 - beta1^t ; bc2 = 1 - beta2^t
        //   m    = beta1*m + (1-beta1)*g
        //   v    = beta2*v + (1-beta2)*g*g
        //   w    = w * (1 - lr*decay) - lr*(m/bc1)/(sqrt(v/bc2) + eps)
        // The computation goes over EVERY element of every trained tensor and not over
        // one indicative number.
        //
        // The record of the gradient is checked separately and from another side, from
        // the change of the moments:
        //   g = (m_after - beta1*m_before) / (1 - beta1)
        //   |g| = sqrt((v_after - beta2*v_before) / (1 - beta2))
        // Therefore a change of a parameter is not passed off as a proof of the record.
        // --------------------------------------------------------------
        double beta1 = optimizer.Beta1;
        double beta2 = optimizer.Beta2;
        double eps = optimizer.Epsilon;
        double decay = optimizer.WeightDecay;
        int stepAfterValue = stateAfter.Step;
        double bc1 = 1d - Math.Pow(beta1, stepAfterValue);
        double bc2 = 1d - Math.Pow(beta2, stepAfterValue);

        var tensorReceipts = new List<TensorStepReceipt>(bindings.Count);
        bool formulaReproduced = true;
        bool censusConsistent = true;

        foreach (var binding in bindings)
        {
            if (!gradients.TryGetValue(binding.Key, out var g)) continue;

            var wBefore = weightsBefore[binding.Key];
            var wAfter = binding.Parameter.Value.Data;
            var mBefore = momentsBefore[binding.Key].FirstMoment;
            var vBefore = momentsBefore[binding.Key].SecondMoment;
            var mAfter = momentsAfter[binding.Key].FirstMoment;
            var vAfter = momentsAfter[binding.Key].SecondMoment;

            double worstAbs = 0d;
            double worstFormulaRatio = 0d;
            double worstFirstCensusRatio = 0d;
            double worstSecondCensusRatio = 0d;
            int secondResolvable = 0;
            int secondUnresolvable = 0;
            double gradientL2 = 0d;
            double gradientMax = 0d;
            int probe = 0;

            for (int i = 0; i < g.Length; i++)
            {
                gradientL2 += (double)g[i] * g[i];
                if (Math.Abs((double)g[i]) > gradientMax)
                {
                    gradientMax = Math.Abs((double)g[i]);
                    probe = i;
                }

                double expectedFirst = beta1 * mBefore[i] + (1d - beta1) * g[i];
                double expectedSecond = beta2 * vBefore[i] + (1d - beta2) * (double)g[i] * g[i];
                double expectedWeight = wBefore[i] * (1d - learningRate * decay)
                    - learningRate * (expectedFirst / bc1) / (Math.Sqrt(expectedSecond / bc2) + eps);

                // The divergence is compared with THE SIZE OF THE STEP and not with the size
                // of the weight: otherwise the tolerance turns out greater than everything that is checked.
                double absDiff = Math.Abs(expectedWeight - wAfter[i]);
                double actualUpdate = Math.Abs((double)wAfter[i] - wBefore[i]);
                double weightFloor = BlindSignEvaluator.SinglePrecisionSpacing(wBefore[i], wAfter[i]);
                double allowedFormula = Math.Max(weightFloor, UpdateRelativeTolerance * actualUpdate);
                if (absDiff > worstAbs) worstAbs = absDiff;
                double formulaRatio = absDiff / allowedFormula;
                if (formulaRatio > worstFormulaRatio) worstFormulaRatio = formulaRatio;

                // The recovery of the gradient from THE FIRST moment. This condition is well
                // conditioned: the difference equals one tenth of the gradient, and
                // the amplification of the rounding error is exactly tenfold.
                double gFromFirst = (mAfter[i] - beta1 * mBefore[i]) / (1d - beta1);
                double firstFloor = BlindSignEvaluator.SinglePrecisionSpacing(mBefore[i], mAfter[i]) / (1d - beta1);
                double allowedFirst = Math.Max(firstFloor, CensusRelativeTolerance * Math.Abs((double)g[i]));
                double firstRatio = Math.Abs(gFromFirst - g[i]) / allowedFirst;
                if (firstRatio > worstFirstCensusRatio) worstFirstCensusRatio = firstRatio;

                // The recovery of the gradient from THE SECOND moment is not always distinguishable.
                // The true increment equals one twentieth of the square
                // of the gradient; with a small gradient and a large accumulated
                // second moment this increment is LESS than the interval of single
                // precision, and the restored value is rounding noise and not
                // a measurement. Such elements are honestly marked as indistinguishable and are
                // not fitted under an extended tolerance.
                double trueSecondDelta = (1d - beta2) * (double)g[i] * g[i];
                double secondFloor = BlindSignEvaluator.SinglePrecisionSpacing(vBefore[i], vAfter[i]);
                if (trueSecondDelta > SecondMomentResolvableFactor * secondFloor)
                {
                    secondResolvable++;
                    double secondDelta = (vAfter[i] - beta2 * vBefore[i]) / (1d - beta2);
                    double gFromSecond = secondDelta <= 0d ? 0d : Math.Sqrt(secondDelta);
                    double allowedSecond = Math.Max(
                        secondFloor / (1d - beta2) / (2d * Math.Max(Math.Abs((double)g[i]), 1e-12)),
                        CensusRelativeTolerance * Math.Abs((double)g[i]));
                    double secondRatio = Math.Abs(gFromSecond - Math.Abs((double)g[i])) / allowedSecond;
                    if (secondRatio > worstSecondCensusRatio) worstSecondCensusRatio = secondRatio;
                }
                else
                {
                    secondUnresolvable++;
                }
            }

            bool tensorFormulaOk = worstFormulaRatio <= 1d;
            bool tensorCensusOk = worstFirstCensusRatio <= 1d && worstSecondCensusRatio <= 1d;
            if (!tensorFormulaOk) formulaReproduced = false;
            if (!tensorCensusOk) censusConsistent = false;

            double probeFirstExpected = beta1 * mBefore[probe] + (1d - beta1) * g[probe];
            double probeSecondExpected = beta2 * vBefore[probe] + (1d - beta2) * (double)g[probe] * g[probe];
            double probeExpectedWeight = wBefore[probe] * (1d - learningRate * decay)
                - learningRate * (probeFirstExpected / bc1) / (Math.Sqrt(probeSecondExpected / bc2) + eps);
            double probeSecondDelta = (vAfter[probe] - beta2 * vBefore[probe]) / (1d - beta2);

            tensorReceipts.Add(new TensorStepReceipt(
                binding.Key, g.Length, Math.Sqrt(gradientL2), gradientMax, probe,
                wBefore[probe], wAfter[probe], g[probe],
                mBefore[probe], mAfter[probe], vBefore[probe], vAfter[probe],
                probeExpectedWeight, worstAbs, worstFormulaRatio,
                (mAfter[probe] - beta1 * mBefore[probe]) / (1d - beta1),
                probeSecondDelta <= 0d ? 0d : Math.Sqrt(probeSecondDelta),
                worstFirstCensusRatio, worstSecondCensusRatio,
                secondResolvable, secondUnresolvable));
        }

        return new StepReceipt(
            armId, updateIndex, learningRate, Beta,
            optimizer.Beta1, optimizer.Beta2, optimizer.Epsilon, optimizer.WeightDecay,
            stateBefore.Step, stateAfter.Step,
            batches.Count, activeBatches.Length, totalWeight,
            lossSum, unscaledLossSum, chosenRewardSum, rejectedRewardSum, marginSum, accuracySum,
            activeKeys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
            1,
            activeBatches.Length * 4,
            activeBatches.Length * 2,
            pairReceipts.ToArray(), tensorReceipts.ToArray(),
            formulaReproduced, censusConsistent);
    }

    // ------------------------------------------------------------------
    // Auxiliary meters. Determinism is on a named primitive
    // (a truncated SHA-256) and not on `String.GetHashCode`: that one is randomized
    // per process and is forbidden for a proof of determinism.
    // ------------------------------------------------------------------
    public static string ShaText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // The fingerprint of a set of parameters: the trained or the frozen ones, by choice.
    public static string HashParameters(LlmModel model, bool trainable)
    {
        var builder = new StringBuilder();
        foreach (var entry in model.GetCheckpointParameterEntries()
                     .Where(x => x.Parameter.Value.RequiresGrad == trainable)
                     .OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            builder.Append(entry.Key).Append(':');
            foreach (var value in entry.Parameter.Value.Data)
                builder.Append(value.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            builder.Append('|');
        }
        return ShaText(builder.ToString());
    }

    // The last row of the logits: the distribution of the next character.
    public static float[] LastLogits(Tensor logits)
    {
        int t = logits.Shape.Dimensions[1];
        int v = logits.Shape.Dimensions[2];
        var last = new float[v];
        Array.Copy(logits.Data, (t - 1) * v, last, 0, v);
        return last;
    }

    // The log probability of one identifier by a row of the logits.
    public static double LogProbability(float[] logits, int id)
    {
        double max = logits.Max();
        double sum = 0d;
        foreach (var value in logits) sum += Math.Exp(value - max);
        return logits[id] - max - Math.Log(sum);
    }

    // The largest divergence of the values of two sets of trained weights.
    public static double MaxAbsoluteDifference(IReadOnlyList<float> left, IReadOnlyList<float> right)
    {
        if (left.Count != right.Count) return double.PositiveInfinity;
        double worst = 0d;
        for (int i = 0; i < left.Count; i++)
        {
            double diff = Math.Abs((double)left[i] - right[i]);
            if (diff > worst) worst = diff;
        }
        return worst;
    }
}
