// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Compare parameter values bitwise using the array bytes in place, without copying:
// this requires access to the byte representation of memory.
using System.Runtime.InteropServices;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using TransformerModel;

namespace DPO;

// A live snapshot of one DPO training step before the trainable model is changed. It
// is only needed to replay the step in this process and is not recovery
// after a restart or a new file protocol.
internal sealed class DpoTrainerStepSnapshot
{
    private readonly LlmModel _policy;
    private readonly AdamW _optimizer;
    private readonly ParameterState[] _parameters;
    private readonly AdamWStateSnapshot _optimizerState;
    private readonly LlmModelRandomStateSnapshot? _randomState;
    private readonly Action<LlmModelRandomStateSnapshot>? _restoreRandomState;

    private DpoTrainerStepSnapshot(
        LlmModel policy,
        AdamW optimizer,
        ParameterState[] parameters,
        AdamWStateSnapshot optimizerState,
        LlmModelRandomStateSnapshot? randomState,
        Action<LlmModelRandomStateSnapshot>? restoreRandomState)
    {
        _policy = policy;
        _optimizer = optimizer;
        _parameters = parameters;
        _optimizerState = optimizerState;
        _randomState = randomState;
        _restoreRandomState = restoreRandomState;
    }

    internal static DpoTrainerStepSnapshot Capture(
        LlmModel policy,
        AdamW optimizer)
        => Capture(policy, optimizer, null, null);

    internal static DpoTrainerStepSnapshot Capture(
        LlmModel policy,
        AdamW optimizer,
        LlmModelRandomStateSnapshot? randomState,
        Action<LlmModelRandomStateSnapshot>? restoreRandomState)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(optimizer);

        var checkpointEntries = policy.GetCheckpointParameterEntries();
        var parameters = new ParameterState[checkpointEntries.Count];
        for (var index = 0; index < checkpointEntries.Count; index++)
        {
            var entry = checkpointEntries[index];
            parameters[index] = ParameterState.Capture(entry.Key, entry.Parameter);
        }

        return new DpoTrainerStepSnapshot(
            policy,
            optimizer,
            parameters,
            optimizer.CaptureState(),
            randomState,
            restoreRandomState);
    }

    // KeysWhoseValueBytesChanged returns checkpoint parameter names whose values differ from
    // the copy captured here.
    //
    // Why this belongs to the snapshot. Each parameter already has a value copy for step rollback, so
    // byte comparison requires neither a second copy nor an additional model traversal: it compares
    // the live values of the very same parameter objects retained by the snapshot.
    //
    // What counts as a change. Bitwise differences: different lengths, differently signed zeros,
    // different NaNs, and different infinities all differ; there is no tolerance. This is the same
    // comparison contract used for bitwise verification of the recipient's frozen base.
    internal IReadOnlyList<string> KeysWhoseValueBytesChanged()
    {
        // Collect names in the declared order of snapshot parameters.
        var changed = new List<string>();
        for (var index = 0; index < _parameters.Length; index++)
        {
            // The captured parameter state and its current live values.
            var snapshot = _parameters[index];
            var live = snapshot.Parameter.Value.Data;
            // Different bytes mean that this parameter changed after the snapshot was taken.
            if (!ValueBitsEqual(snapshot.Values, live))
                changed.Add(snapshot.Key);
        }
        // The completed list of changed parameter names.
        return changed;
    }

    // Bitwise equality of two value sets, using the same method and boundaries as frozen-base
    // verification: compare the 32-bit representations of the numbers, not their numerical
    // values, with no tolerance.
    private static bool ValueBitsEqual(float[] left, float[] right)
    {
        // Different lengths already mean different sets.
        if (left.Length != right.Length) return false;
        // Calculate the byte length using long arithmetic BEFORE multiplication so the boundary
        // calculation itself cannot overflow for a huge array.
        var byteLength = 4L * left.Length;
        // Beyond the 32-bit addressing limit of a byte span, compare number representations
        // element by element: without rejection, sampling, or truncation.
        if (byteLength > int.MaxValue)
            return left.Select(BitConverter.SingleToInt32Bits)
                .SequenceEqual(right.Select(BitConverter.SingleToInt32Bits));
        // The ordinary path compares both arrays' bytes in place, without copying.
        return MemoryMarshal.AsBytes(left.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(right.AsSpan()));
    }

    // Rollback restores the live process state, including the cursor
    // of deterministic adapter streams before restoring AdamW memory.
    internal void Restore()
    {
        var current = _policy.GetCheckpointParameterEntries();
        ValidateCurrentParameters(current);

        var restoredGradients = new Tensor?[_parameters.Length];
        for (var index = 0; index < _parameters.Length; index++)
            restoredGradients[index] = _parameters[index].BuildRestoredGradient();
        var optimizerRestore = _optimizer.PrepareRestore(_optimizerState);

        for (var index = 0; index < _parameters.Length; index++)
        {
            var snapshot = _parameters[index];
            var value = snapshot.Parameter.Value;
            Array.Copy(snapshot.Values, value.Data, snapshot.Values.Length);
            value.RequiresGrad = snapshot.RequiresGrad;
            value.Grad = restoredGradients[index];
        }

        if (_randomState is not null)
        {
            if (_restoreRandomState is null)
                throw new InvalidOperationException("DPO_RANDOM_STATE_RESTORE_SEAM_MISSING");
            _restoreRandomState(_randomState);
        }

        _optimizer.RestorePreparedState(optimizerRestore);
    }

    private void ValidateCurrentParameters(
        IReadOnlyList<LlmCheckpointParameterEntry> current)
    {
        if (current.Count != _parameters.Length)
            throw new InvalidOperationException("DPO_STEP_SNAPSHOT_PARAMETER_COUNT_MISMATCH");

        var seen = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        for (var index = 0; index < _parameters.Length; index++)
        {
            var expected = _parameters[index];
            var observed = current[index];
            if (!string.Equals(expected.Key, observed.Key, StringComparison.Ordinal))
                throw new InvalidOperationException("DPO_STEP_SNAPSHOT_PARAMETER_KEY_MISMATCH");
            if (!ReferenceEquals(expected.Parameter, observed.Parameter))
                throw new InvalidOperationException("DPO_STEP_SNAPSHOT_PARAMETER_REFERENCE_MISMATCH");
            if (!seen.Add(observed.Parameter))
                throw new InvalidOperationException("DPO_STEP_SNAPSHOT_PARAMETER_DUPLICATE");
            expected.ValidateCurrentShape();
        }
    }

    private sealed class ParameterState
    {
        private ParameterState(
            string key,
            Parameter parameter,
            int[] dimensions,
            float[] values,
            bool requiresGrad,
            GradientState? gradient)
        {
            Key = key;
            Parameter = parameter;
            Dimensions = dimensions;
            Values = values;
            RequiresGrad = requiresGrad;
            Gradient = gradient;
        }

        internal string Key { get; }

        internal Parameter Parameter { get; }

        internal int[] Dimensions { get; }

        internal float[] Values { get; }

        internal bool RequiresGrad { get; }

        internal GradientState? Gradient { get; }

        internal static ParameterState Capture(string key, Parameter parameter)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException("DPO_STEP_SNAPSHOT_PARAMETER_KEY_INVALID");
            ArgumentNullException.ThrowIfNull(parameter);

            var value = parameter.Value;
            var gradient = value.Grad is null
                ? null
                : GradientState.Capture(value.Grad, value.Shape);
            return new ParameterState(
                key,
                parameter,
                value.Shape.Dimensions.ToArray(),
                value.Data.ToArray(),
                value.RequiresGrad,
                gradient);
        }

        internal void ValidateCurrentShape()
        {
            var value = Parameter.Value;
            if (!value.Shape.Dimensions.SequenceEqual(Dimensions) ||
                value.Data.Length != Values.Length)
            {
                throw new InvalidOperationException("DPO_STEP_SNAPSHOT_PARAMETER_SHAPE_MISMATCH");
            }
        }

        internal Tensor? BuildRestoredGradient()
        {
            if (Gradient is null)
                return null;
            return Gradient.BuildTensor();
        }
    }

    private sealed class GradientState
    {
        private GradientState(int[] dimensions, float[] values, bool requiresGrad)
        {
            Dimensions = dimensions;
            Values = values;
            RequiresGrad = requiresGrad;
        }

        private int[] Dimensions { get; }

        private float[] Values { get; }

        private bool RequiresGrad { get; }

        internal static GradientState Capture(Tensor gradient, TensorShape valueShape)
        {
            if (!gradient.Shape.Dimensions.SequenceEqual(valueShape.Dimensions))
                throw new InvalidOperationException("DPO_STEP_SNAPSHOT_GRADIENT_SHAPE_MISMATCH");

            return new GradientState(
                gradient.Shape.Dimensions.ToArray(),
                gradient.Data.ToArray(),
                gradient.RequiresGrad);
        }

        internal Tensor BuildTensor()
            => new(Values.ToArray(), new TensorShape(Dimensions), RequiresGrad);
    }
}
