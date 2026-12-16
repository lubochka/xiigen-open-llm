// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;
using TensorCore.Layers;

namespace TrainingLoop.Optimizers;

// AdamW optimizer — Adaptive Moment estimation with Weight decay.
// m  = exponential moving average of the gradients (direction)
// v  = exponential moving average of the squared gradients (path noise)
// Bias-correction prevents underestimation of the early estimates.
// All coefficients come from the constructor — no magic numbers inside (DNA rule 1).
public class AdamW
{
    private readonly float _beta1;
    private readonly float _beta2;
    private readonly float _weightDecay;
    private readonly float _eps;

    private int _step;

    public float Beta1 => _beta1;

    public float Beta2 => _beta2;

    public float WeightDecay => _weightDecay;

    public float Epsilon => _eps;

    // State per parameter: the first and second moment (by reference)
    private Dictionary<Parameter, (float[] m, float[] v)> _state = new(
        ReferenceEqualityComparer.Instance
    );

    public AdamW(float beta1 = 0.9f, float beta2 = 0.95f,
                 float weightDecay = 0.1f, float eps = 1e-8f)
    {
        if (!float.IsFinite(beta1) || beta1 < 0f || beta1 >= 1f)
            throw new ArgumentOutOfRangeException(nameof(beta1));
        if (!float.IsFinite(beta2) || beta2 < 0f || beta2 >= 1f)
            throw new ArgumentOutOfRangeException(nameof(beta2));
        if (!float.IsFinite(weightDecay) || weightDecay < 0f)
            throw new ArgumentOutOfRangeException(nameof(weightDecay));
        if (!float.IsFinite(eps) || eps <= 0f)
            throw new ArgumentOutOfRangeException(nameof(eps));

        _beta1 = beta1;
        _beta2 = beta2;
        _weightDecay = weightDecay;
        _eps = eps;
    }

    // Step with an explicit lr from the scheduler
    public void Step(IEnumerable<Parameter> parameters, float lr)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (!float.IsFinite(lr) || lr < 0f)
            throw new ArgumentOutOfRangeException(nameof(lr));

        var parameterList = parameters as IReadOnlyList<Parameter>
            ?? parameters.ToArray();
        if (parameterList.Any(parameter => parameter is null))
        {
            throw new ArgumentException(
                "The parameter sequence cannot contain null values.",
                nameof(parameters));
        }

        _step++;

        float bc1 = 1f - MathF.Pow(_beta1, _step); // first-moment correction
        float bc2 = 1f - MathF.Pow(_beta2, _step); // second-moment correction

        foreach (var param in parameterList)
        {
            if (param.Grad == null) continue;

            int n = param.Value.Data.Length;

            if (!_state.TryGetValue(param, out var state))
            {
                state = (new float[n], new float[n]);
                _state[param] = state;
            }

            var (m, v) = state;
            var w = param.Value.Data;
            var g = param.Grad.Data;

            for (int i = 0; i < n; i++)
            {
                // Update the exponential moving averages
                m[i] = _beta1 * m[i] + (1f - _beta1) * g[i];
                v[i] = _beta2 * v[i] + (1f - _beta2) * g[i] * g[i];

                float mHat = m[i] / bc1;                         // corrected first moment
                float vHat = v[i] / bc2;                         // corrected second moment

                // Decoupled weight decay (this is exactly what sets AdamW apart from Adam)
                w[i] *= 1f - lr * _weightDecay;

                // Step against the gradient
                w[i] -= lr * mHat / (MathF.Sqrt(vHat) + _eps);
            }
        }
    }

    // The snapshot is needed by calling transactions: they can return the optimizer to
    // its previous numerical state if an external result-persistence step fails.
    public AdamWStateSnapshot CaptureState()
    {
        var entries = new List<AdamWParameterStateSnapshot>(_state.Count);
        foreach (var (parameter, state) in _state)
        {
            ValidateStateEntry(parameter, state.m, state.v);
            entries.Add(new AdamWParameterStateSnapshot(
                parameter,
                state.m.ToArray(),
                state.v.ToArray()));
        }

        return new AdamWStateSnapshot(this, _step, entries);
    }

    // Validation is separate from application: DpoTrainer first checks compatibility
    // and only then starts changing model weights.
    public void ValidateStateSnapshot(AdamWStateSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!ReferenceEquals(snapshot.Owner, this))
            throw new InvalidOperationException("ADAMW_SNAPSHOT_OWNER_MISMATCH");
        if (snapshot.Step < 0)
            throw new InvalidOperationException("ADAMW_SNAPSHOT_STEP_INVALID");

        var seen = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        foreach (var entry in snapshot.Entries)
        {
            if (!seen.Add(entry.Parameter))
                throw new InvalidOperationException("ADAMW_SNAPSHOT_PARAMETER_DUPLICATE");
            ValidateStateEntry(entry.Parameter, entry.FirstMoment, entry.SecondMoment);
        }
    }

    // Prepares all new arrays and the dictionary in advance. Applying the prepared
    // state then consists only of replacing references inside the current optimizer.
    public AdamWPreparedState PrepareRestore(AdamWStateSnapshot snapshot)
    {
        ValidateStateSnapshot(snapshot);

        var restored = new Dictionary<Parameter, (float[] m, float[] v)>(
            ReferenceEqualityComparer.Instance);
        foreach (var entry in snapshot.Entries)
        {
            restored.Add(
                entry.Parameter,
                (entry.FirstMoment.ToArray(), entry.SecondMoment.ToArray()));
        }

        return new AdamWPreparedState(this, snapshot.Step, restored);
    }

    // Convenience path for ordinary restoration: first prepares separate state
    // copies, then applies them to the same optimizer instance.
    public void RestoreState(AdamWStateSnapshot snapshot)
        => RestorePreparedState(PrepareRestore(snapshot));

    // Applies prepared state without new array copies. This is needed
    // so a DPO-step rollback allocates no memory after weight restoration begins.
    public void RestorePreparedState(AdamWPreparedState preparedState)
    {
        ArgumentNullException.ThrowIfNull(preparedState);
        var restored = preparedState.Consume(this);
        _state = restored.State;
        _step = restored.Step;
    }

    // Exports accumulated gradient estimates and the step counter into a portable form
    // bound to stable parameter names from the model checkpoint.
    // This allows optimizer state to be saved beside the
    // weights and reopened after a process restart, instead of starting a lesson with
    // the optimizer's memory reset to zero.
    //
    // Parameters without accumulated state are skipped: before the first step for
    // such a parameter, the optimizer has no estimates, and zeros must not be invented.
    public AdamWPortableState ExportPortableState(
        IReadOnlyList<AdamWParameterBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        var seenParameters = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        var entries = new List<AdamWPortableParameterState>(bindings.Count);

        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(binding);
            ArgumentNullException.ThrowIfNull(binding.Parameter);
            if (string.IsNullOrEmpty(binding.Key))
                throw new InvalidOperationException("ADAMW_PORTABLE_BINDING_KEY_EMPTY");
            if (!seenKeys.Add(binding.Key))
                throw new InvalidOperationException("ADAMW_PORTABLE_BINDING_KEY_DUPLICATE");
            if (!seenParameters.Add(binding.Parameter))
                throw new InvalidOperationException("ADAMW_PORTABLE_BINDING_PARAMETER_DUPLICATE");

            if (!_state.TryGetValue(binding.Parameter, out var state))
                continue;

            ValidateStateEntry(binding.Parameter, state.m, state.v);
            if (!AdamWPortableParameterState.HasValidShape(
                    binding.Parameter.Value.Shape.Dimensions, state.m.Length) ||
                binding.Parameter.Value.Shape.TotalElements != state.m.Length)
                throw new InvalidOperationException("ADAMW_PORTABLE_SHAPE_INVALID");
            entries.Add(new AdamWPortableParameterState(
                binding.Key,
                binding.Parameter.Value.Shape.Dimensions,
                state.m,
                state.v));
        }

        return new AdamWPortableState(
            AdamWPortableState.CurrentFormatVersion,
            _step,
            entries);
    }

    // Experiment E-OPT-STEP, the only factor. It reads the verified metadata
    // of the portable state: the format version, the step number, the names, shapes and lengths
    // of the accumulated estimates, but does NOT copy the m and v arrays themselves. The order and the kinds
    // of refusals repeat ExportPortableState: first the checks of the bindings, then
    // the skipping of parameters without accumulated state, then the checks of the entry and
    // the header. There is no new scan of the values and no frame size limit here.
    public AdamWPortableMetadata ReadPortableMetadata(
        IReadOnlyList<AdamWParameterBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        var seenParameters = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        var entries = new List<AdamWPortableParameterMetadata>(bindings.Count);

        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(binding);
            ArgumentNullException.ThrowIfNull(binding.Parameter);
            if (string.IsNullOrEmpty(binding.Key))
                throw new InvalidOperationException("ADAMW_PORTABLE_BINDING_KEY_EMPTY");
            if (!seenKeys.Add(binding.Key))
                throw new InvalidOperationException("ADAMW_PORTABLE_BINDING_KEY_DUPLICATE");
            if (!seenParameters.Add(binding.Parameter))
                throw new InvalidOperationException("ADAMW_PORTABLE_BINDING_PARAMETER_DUPLICATE");

            if (!_state.TryGetValue(binding.Parameter, out var state))
                continue;

            ValidateStateEntry(binding.Parameter, state.m, state.v);
            if (!AdamWPortableParameterState.HasValidShape(
                    binding.Parameter.Value.Shape.Dimensions, state.m.Length) ||
                binding.Parameter.Value.Shape.TotalElements != state.m.Length)
                throw new InvalidOperationException("ADAMW_PORTABLE_SHAPE_INVALID");
            entries.Add(new AdamWPortableParameterMetadata(
                binding.Key,
                binding.Parameter.Value.Shape.Dimensions,
                state.m.Length,
                state.v.Length));
        }

        return new AdamWPortableMetadata(
            AdamWPortableState.CurrentFormatVersion,
            _step,
            entries);
    }

    // Imports the loaded state into this optimizer. Returns false and changes
    // nothing if names do not resolve in the current model, shapes do not
    // match, or bindings are ambiguous. Rejection is mandatory: silently
    // falling back to a fresh optimizer would continue the lesson along a different
    // training trajectory from the one before the restart.
    public bool TryImportPortableState(
        IReadOnlyList<AdamWParameterBinding> bindings,
        AdamWPortableState portableState)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(portableState);

        if (portableState.FormatVersion != AdamWPortableState.CurrentFormatVersion ||
            portableState.Step < 0)
        {
            return false;
        }

        var bindingByKey = new Dictionary<string, Parameter>(StringComparer.Ordinal);
        var seenParameters = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        foreach (var binding in bindings)
        {
            if (binding is null ||
                binding.Parameter is null ||
                string.IsNullOrEmpty(binding.Key) ||
                !bindingByKey.TryAdd(binding.Key, binding.Parameter) ||
                !seenParameters.Add(binding.Parameter))
            {
                return false;
            }
        }

        var restored = new Dictionary<Parameter, (float[] m, float[] v)>(
            ReferenceEqualityComparer.Instance);
        foreach (var entry in portableState.Entries)
        {
            if (!bindingByKey.TryGetValue(entry.Key, out var parameter))
                return false;

            var parameterLength = parameter.Value.Data.Length;
            if (entry.FirstMoment.Count != parameterLength ||
                entry.SecondMoment.Count != parameterLength ||
                parameter.Value.Shape.TotalElements != parameterLength ||
                !AdamWPortableParameterState.HasValidShape(
                    parameter.Value.Shape.Dimensions, parameterLength) ||
                !entry.Dimensions.SequenceEqual(parameter.Value.Shape.Dimensions))
            {
                return false;
            }

            if (!restored.TryAdd(
                    parameter,
                    (entry.FirstMoment.ToArray(), entry.SecondMoment.ToArray())))
            {
                return false;
            }
        }

        // Replacement occurs only after every entry has been validated.
        _state = restored;
        _step = portableState.Step;
        return true;
    }

    private static void ValidateStateEntry(
        Parameter parameter,
        float[] firstMoment,
        float[] secondMoment)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        ArgumentNullException.ThrowIfNull(firstMoment);
        ArgumentNullException.ThrowIfNull(secondMoment);
        var parameterLength = parameter.Value.Data.Length;
        if (firstMoment.Length != parameterLength ||
            secondMoment.Length != parameterLength)
        {
            throw new InvalidOperationException("ADAMW_SNAPSHOT_SHAPE_MISMATCH");
        }
    }
}
