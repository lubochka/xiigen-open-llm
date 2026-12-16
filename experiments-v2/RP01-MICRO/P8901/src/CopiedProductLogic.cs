// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// VERBATIM COPIES of the product logic for experiment 89 (passport P89-PRIMARY-01,
// subcase P89.2). The product files are not changed by this experiment: here lies
// a copy with the original file and lines stated, and exactly one place of this copy
// differs between arm A and arm B.
//
// What exactly is checked, in human terms. The decision "it is time to stop the training"
// is made by the absolute change of the loss between two observations. But
// the number that the product shows to the monitor is already multiplied by the strength of the training
// vector: the denser the vector, the larger the scale of the loss, the larger its
// absolute changes, and one and the same fixed threshold behaves
// differently at a different density. Arm A is the current behaviour of the product
// (the monitor sees the scaled number). Arm B is the correction (the monitor sees
// the same training but at a scale that does not depend on the density of the vector).
//
// The gradients, the optimizer, the learning rate, the training vectors, the material,
// the threshold and the window are the same in both arms. Only the input of the monitor differs.

using DPO;
using DPO.Models;

namespace P8901Experiment;

/// <summary>
/// A verbatim copy of the product monitor of the convergence of the preference training.
/// Source: C:/Projects/llm_mvp_core/11.DPO/DpoConvergenceMonitor.cs, lines 13-73.
/// The copy is needed so that the experiment can show the input and the public counter of the monitor; the
/// comparison logic itself is copied character by character and was not changed.
/// </summary>
internal sealed class CopiedDpoConvergenceMonitor
{
    // Largest absolute loss change that still counts as one stable comparison.
    private readonly float _threshold;

    // The steps between observations and not a moving average window: this number
    // is only added to StepsTaken and averages no loss.
    private readonly int _windowSteps;

    // Loss seen at the previous call; MaxValue means "no previous call yet".
    private float _previousLoss = float.MaxValue;

    // How many consecutive comparisons stayed under the threshold so far.
    private int _stableWindowCount;

    // Store the stable-change threshold and the observation interval.
    public CopiedDpoConvergenceMonitor(float threshold = 0.002f, int windowSteps = 25)
    {
        // A negative threshold is clamped to zero: then only an exact repeat is stable.
        _threshold = MathF.Max(0f, threshold);
        // A zero or negative interval is clamped to one step per observation.
        _windowSteps = Math.Max(1, windowSteps);
    }

    // Return true once two consecutive comparisons stayed under the threshold.
    // The first call only records the starting loss, so the earliest possible
    // true is the THIRD call.
    public bool ShouldStop(float currentLoss)
    {
        // Accounting only: add the steps that this one observation stands for.
        StepsTaken += _windowSteps;
        // The first observation has nothing to compare against yet.
        if (_previousLoss == float.MaxValue)
        {
            // Remember the starting loss and report "do not stop".
            _previousLoss = currentLoss;
            return false;
        }

        // One comparison against the previous observation, not against an average.
        if (MathF.Abs(_previousLoss - currentLoss) < _threshold)
            // This observation moved less than the threshold: the stable run grows.
            _stableWindowCount++;
        else
            // Any change at or above the threshold restarts the stable run.
            _stableWindowCount = 0;

        // The current loss becomes the baseline for the next observation.
        _previousLoss = currentLoss;
        // Two consecutive stable comparisons are required before stopping.
        return _stableWindowCount >= 2;
    }

    // Steps the caller reported through the observation interval; accounting only.
    public int StepsTaken { get; private set; }

    /// <summary>The last comparison performed by the monitor: for the evidence file.</summary>
    public float PreviousLossForEvidence => _previousLoss;

    /// <summary>How many comparisons in a row have already been below the threshold: for the evidence file.</summary>
    public int StableWindowCountForEvidence => _stableWindowCount;
}

/// <summary>
/// A verbatim copy of the product formula of the strength of the training vector.
/// Source: C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs, lines 1257-1264
/// (the private method <c>VectorSignal</c>).
/// A dense vector of 60 and more non-empty places gives 2, an empty vector gives 1.
/// </summary>
internal static class CopiedVectorSignal
{
    /// <summary>The strength of the training vector by the number of its non-empty places.</summary>
    public static float Of(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0)
            return 1f;

        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
    }

    /// <summary>The number of non-empty places of the vector: it is shown in the report next to the strength.</summary>
    public static int ActiveSlots(IReadOnlyList<float> vector)
        => vector.Count(value => MathF.Abs(value) > 1e-6f);
}

/// <summary>
/// A verbatim copy of the product arithmetic of normalizing the weight of a pair and scaling
/// the loss. Source: C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs, lines
/// 935 (<c>totalWeight</c>), 940 (<c>vectorWeight</c>), 943-944
/// (<c>vectorSignal</c>, <c>scaledWeight</c>) and 1006 (the accumulation of the loss:
/// <c>lossSum += loss * (IsExact(batch) ? scaledWeight : vectorWeight)</c>).
///
/// The whole defect being analysed is visible from here: for an exact pair the contribution of the loss is multiplied
/// by the strength of the vector, so the published number of the loss lives at the scale of the strength
/// of the vector, and the threshold of the monitor does not.
/// </summary>
internal static class CopiedLossScaling
{
    /// <summary>The common denominator of the normalization of the weight of a set of pairs (line 935).</summary>
    public static float TotalWeight(IReadOnlyList<DpoVectorBatch> batches)
        => Math.Max(1e-6f, batches.Sum(batch => Math.Max(0.01f, batch.Weight)));

    /// <summary>The normalized weight of one pair in the set (line 940).</summary>
    public static float NormalizedPairWeight(DpoVectorBatch batch, float totalWeight)
        => Math.Max(0.01f, batch.Weight) / totalWeight;

    /// <summary>The scaled weight of one pair: the normalized weight times the strength of the vector (line 944).</summary>
    public static float ScaledWeight(DpoVectorBatch batch, float totalWeight)
        => NormalizedPairWeight(batch, totalWeight) * CopiedVectorSignal.Of(batch.TeachingVector);
}

/// <summary>One record of the observation of a step: both numbers of the loss and the actual answer of the monitor.</summary>
internal sealed record CopiedStepRecord(
    int Step,
    float WeightedLossPublishedByProduct,
    float UnscaledNormalizedLoss,
    float MonitorInput,
    bool ObservationPoint,
    bool MonitorAsked,
    bool MonitorSaidStop,
    int MonitorStepsTakenAfterCall,
    int MonitorStableCountAfterCall);

/// <summary>The outcome of the loop of steps of one arm.</summary>
internal sealed record CopiedLoopOutcome(
    int StepsTaken,
    bool PlateauDetected,
    IReadOnlyList<CopiedStepRecord> Records,
    float LastWeightedLoss,
    float LastAccuracy);

/// <summary>
/// A verbatim copy of the product loop of the preference training steps together with
/// the question to the monitor about the stop.
/// Source: C:/Projects/llm_mvp_core/18.CapabilityTraining/LlmIngredientLogicalUnits.cs,
/// lines 1550 (<c>windowSteps</c>), 1563-1567 (the creation of the monitor; with a zero
/// threshold the monitor is not created), 1578-1623 (the loop itself) and 1620 (the exit condition:
/// <c>if (step % windowSteps == 0 &amp;&amp; monitor is not null &amp;&amp;
/// monitor.ShouldStop(lastMetrics.Loss)) break;</c>).
///
/// The ONLY difference between the arms is in the parameter <paramref name="monitorInput"/>:
/// arm A substitutes <c>lastMetrics.Loss</c> verbatim, as in the product; arm B
/// substitutes the same loss at a scale that does not depend on the strength of the training vector.
/// No other step of the loop, no call of the trainer and no number of the optimizer
/// changes between the arms.
/// </summary>
internal static class CopiedStepLoop
{
    /// <summary>Performs the loop of steps of the real trainer under the control of the copy of the monitor.</summary>
    public static CopiedLoopOutcome Run(
        DpoTrainer trainer,
        IReadOnlyList<DpoVectorBatch> batches,
        int validatedMaxStepCount,
        float convergenceThreshold,
        int convergenceWindowSteps,
        Func<DpoMetrics, float> monitorInput,
        Func<IDisposable> acquireStepPermit,
        Action<CopiedStepRecord>? afterStep = null)
    {
        DpoMetrics? lastMetrics = null;
        var windowSteps = Math.Max(1, convergenceWindowSteps);
        // A zero threshold switches the convergence check off: the monitor is not created at all.
        var monitor = convergenceThreshold == 0f
            ? null
            : new CopiedDpoConvergenceMonitor(convergenceThreshold, windowSteps);

        // The common observation seam: both numbers of the loss are computed in both arms and
        // saved into the raw data. Only the number chosen by the arm gets into
        // the monitor; the original published number of the product is not replaced.
        var totalWeight = CopiedLossScaling.TotalWeight(batches);
        var signals = batches.Select(batch => CopiedVectorSignal.Of(batch.TeachingVector)).ToArray();
        var homogeneousSignal = signals[0];
        for (var index = 1; index < signals.Length; index++)
        {
            if (Math.Abs(signals[index] - homogeneousSignal) > 1e-6f)
            {
                // Different strengths of the vectors in one set make the division inexact:
                // in this case the experiment must stop and not round the truth.
                throw new InvalidOperationException(
                    "P8901_HETEROGENEOUS_VECTOR_SIGNAL: силы обучающих векторов пар различаются, "
                    + "поэтому ненормированную потерю нельзя получить делением публикуемого числа.");
            }
        }

        var records = new List<CopiedStepRecord>();
        var plateauDetected = false;
        var stepsTaken = 0;
        for (var step = 1; step <= validatedMaxStepCount; step++)
        {
            // The step-by-step standard permission to change the weights is taken at every
            // step, as in the product (line 1581 of the source), and is released
            // together with the step.
            using var stepPermit = acquireStepPermit();

            // The only real training call of the step: the product trainer.
            lastMetrics = trainer.StepVector(batches, step);
            stepsTaken = step;

            // The loss normalized by the weights of the pairs and not scaled: the same training
            // without the multiplication by the strength of the vector. With the same strength of all pairs this
            // division is exact: the published sum equals the strength multiplied by it.
            var weighted = lastMetrics.Loss;
            var unscaled = weighted / homogeneousSignal;
            var selected = monitorInput(lastMetrics);

            var observationPoint = step % windowSteps == 0;
            var asked = observationPoint && monitor is not null;
            var said = asked && monitor!.ShouldStop(selected);
            var record = new CopiedStepRecord(
                step, weighted, unscaled, selected, observationPoint, asked, said,
                monitor?.StepsTaken ?? 0, monitor?.StableWindowCountForEvidence ?? 0);
            records.Add(record);
            afterStep?.Invoke(record);

            if (said)
            {
                plateauDetected = true;
                break;
            }
        }

        return new CopiedLoopOutcome(stepsTaken, plateauDetected, records,
            lastMetrics?.Loss ?? 0f, lastMetrics?.Accuracy ?? 0f);
    }

    /// <summary>The input of the monitor of arm A: verbatim what the product substitutes.</summary>
    public static float ArmAMonitorInput(DpoMetrics metrics) => metrics.Loss;

    /// <summary>
    /// The input of the monitor of arm B: the same loss but at a scale that does not depend on the strength
    /// of the training vector. This is the one corrected place of the copy.
    /// </summary>
    public static Func<DpoMetrics, float> ArmBMonitorInput(float homogeneousSignal)
        => metrics => metrics.Loss / homogeneousSignal;
}
