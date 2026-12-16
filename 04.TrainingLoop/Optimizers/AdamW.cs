// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using AgentInfrastructure; // The project's shared operation-result envelope: OperationResult<T>.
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

    // FIX-OSR: reads the checked metadata of the portable state — format version, step
    // counter, parameter names, shapes and the lengths of the accumulated estimates — and
    // deliberately does NOT copy the m and v arrays themselves.
    //
    // Why this method exists. A caller that needs only the step counter previously had to
    // call ExportPortableState, which copies both accumulated estimates of every bound
    // parameter and then throws that copy away. For a LoRA (Low-Rank Adaptation) profile
    // that is hundreds of kilobytes of copying per read, for one integer.
    //
    // What is preserved. The order and the meaning of every rejection repeat
    // ExportPortableState exactly: binding checks first, then parameters without
    // accumulated state are skipped, then the entry checks, then the header checks. No new
    // scan of the numbers is introduced, no earlier check is dropped, and no serialized
    // frame is built here. The reader grants no permit and no right to publish anything.
    //
    // Rejection is returned in the shared operation-result envelope with the same named
    // codes the export path raises, so an ordinary contract violation is a named reason
    // rather than an exception; a missing argument stays a programming error.
    public OperationResult<AdamWPortableMetadata> ReadPortableMetadata(
        IReadOnlyList<AdamWParameterBinding> bindings)
    {
        // A missing binding list is a caller programming error, not a state rejection.
        ArgumentNullException.ThrowIfNull(bindings);

        // Names already seen: a repeated name would make the state ambiguous.
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        // Parameter objects already seen: two names for one parameter are ambiguous too.
        var seenParameters = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        // Collected metadata; the capacity matches the binding count, as in the full export.
        var entries = new List<AdamWPortableParameterMetadata>(bindings.Count);

        foreach (var binding in bindings)
        {
            // A missing binding or parameter is a caller programming error.
            ArgumentNullException.ThrowIfNull(binding);
            ArgumentNullException.ThrowIfNull(binding.Parameter);
            // An empty name cannot identify this parameter after a restart.
            if (string.IsNullOrEmpty(binding.Key))
            {
                return OperationResult<AdamWPortableMetadata>.Fail(
                    "имя параметра в связке пустое",
                    "ADAMW_PORTABLE_BINDING_KEY_EMPTY");
            }

            // The same name twice would leave it unclear which parameter the entry describes.
            if (!seenKeys.Add(binding.Key))
            {
                return OperationResult<AdamWPortableMetadata>.Fail(
                    $"имя «{binding.Key}» встречается в связках больше одного раза",
                    "ADAMW_PORTABLE_BINDING_KEY_DUPLICATE");
            }

            // One parameter under two names would be exported twice from one memory.
            if (!seenParameters.Add(binding.Parameter))
            {
                return OperationResult<AdamWPortableMetadata>.Fail(
                    $"параметр под именем «{binding.Key}» уже связан другим именем",
                    "ADAMW_PORTABLE_BINDING_PARAMETER_DUPLICATE");
            }

            // A parameter the optimizer has never stepped has no estimates yet, and zeros
            // must not be invented for it: it is skipped exactly as in the full export.
            if (!_state.TryGetValue(binding.Parameter, out var state))
                continue;

            try
            {
                // The length contract of the full export is reused here rather than repeated,
                // so the two readers cannot drift apart.
                ValidateStateEntry(binding.Parameter, state.m, state.v);
            }
            catch (InvalidOperationException exception)
            {
                // The same named reason as the export path, returned instead of thrown.
                return OperationResult<AdamWPortableMetadata>.Fail(
                    $"запись «{binding.Key}»: {exception.Message}",
                    exception.Message);
            }

            // Shape and length must agree with the live parameter, as in the full export.
            if (!AdamWPortableParameterState.HasValidShape(
                    binding.Parameter.Value.Shape.Dimensions, state.m.Length) ||
                binding.Parameter.Value.Shape.TotalElements != state.m.Length)
            {
                return OperationResult<AdamWPortableMetadata>.Fail(
                    $"запись «{binding.Key}»: форма живого параметра не даёт " +
                    $"{state.m.Length} элементов",
                    "ADAMW_PORTABLE_SHAPE_INVALID");
            }

            // Only the two lengths are taken: the numbers stay inside the live optimizer.
            // The checks above already satisfy every precondition of this constructor, so it
            // cannot reject what is passed here.
            entries.Add(new AdamWPortableParameterMetadata(
                binding.Key,
                binding.Parameter.Value.Shape.Dimensions,
                state.m.Length,
                state.v.Length));
        }

        try
        {
            // The header composition is checked by the metadata constructor itself, exactly
            // as the full state's composition is checked by its own constructor.
            return OperationResult<AdamWPortableMetadata>.Ok(
                new AdamWPortableMetadata(
                    AdamWPortableState.CurrentFormatVersion,
                    _step,
                    entries));
        }
        catch (ArgumentException exception)
        {
            // An inconsistent composition becomes a named rejection without an exception.
            return OperationResult<AdamWPortableMetadata>.Fail(
                $"состав метаданных состояния оптимизатора отвергнут: {exception.Message}",
                AdamWPortableState.StateInvalidCode);
        }
    }

    // Imports the loaded state into this optimizer. Returns false and changes
    // nothing if names do not resolve in the current model, shapes do not
    // match, or bindings are ambiguous. Rejection is mandatory: silently
    // falling back to a fresh optimizer would continue the lesson along a different
    // training trajectory from the one before the restart.
    public bool TryImportPortableState(
        IReadOnlyList<AdamWParameterBinding> bindings,
        AdamWPortableState portableState)
        // The previous import contract is preserved for callers: rejection remains
        // the value false. The rejection reason is available through ImportPortableState.
        => ImportPortableState(bindings, portableState).IsSuccess;

    // Named import rejection for an unsupported format version.
    public const string ImportFormatVersionUnsupportedCode =
        "ADAMW_PORTABLE_FORMAT_VERSION_UNSUPPORTED";

    // Named import rejection for a negative step counter.
    public const string ImportStepInvalidCode = "ADAMW_PORTABLE_STEP_INVALID";

    // Named import rejection for ambiguous or empty name bindings.
    public const string ImportBindingInvalidCode = "ADAMW_PORTABLE_BINDING_INVALID";

    // Named import rejection when an entry's name does not resolve in the current model.
    public const string ImportKeyNotBoundCode = "ADAMW_PORTABLE_KEY_NOT_BOUND";

    // Named import rejection for a shape or length mismatch.
    public const string ImportShapeMismatchCode = "ADAMW_PORTABLE_SHAPE_INVALID";

    // Named import rejection for a duplicate entry for one parameter.
    public const string ImportParameterDuplicateCode = "ADAMW_PORTABLE_PARAMETER_DUPLICATE";

    // Imports loaded state into this optimizer with a named rejection
    // reason. The third entry path is guarded here: moment values themselves are checked before
    // assigning _state and _step, so a negative or non-finite moment does not
    // enter the live optimizer and the previous state remains unchanged.
    //
    // On acceptance, returns the number of imported entries.
    public OperationResult<int> ImportPortableState(
        IReadOnlyList<AdamWParameterBinding> bindings,
        AdamWPortableState portableState)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(portableState);

        // The format version must match the current one; otherwise, the fields have different meanings.
        if (portableState.FormatVersion != AdamWPortableState.CurrentFormatVersion)
        {
            return OperationResult<int>.Fail(
                $"версия формата {portableState.FormatVersion} не поддерживается; " +
                $"ожидается {AdamWPortableState.CurrentFormatVersion}",
                ImportFormatVersionUnsupportedCode);
        }

        // The step counter participates in moment correction and cannot be negative.
        if (portableState.Step < 0)
        {
            return OperationResult<int>.Fail(
                $"счётчик шага {portableState.Step} отрицателен",
                ImportStepInvalidCode);
        }

        // Binding from a stable name to a parameter in the current process.
        var bindingByKey = new Dictionary<string, Parameter>(StringComparer.Ordinal);
        // One parameter cannot be bound to two names.
        var seenParameters = new HashSet<Parameter>(ReferenceEqualityComparer.Instance);
        foreach (var binding in bindings)
        {
            // An empty, incomplete, or duplicate binding makes the import ambiguous.
            if (binding is null ||
                binding.Parameter is null ||
                string.IsNullOrEmpty(binding.Key) ||
                !bindingByKey.TryAdd(binding.Key, binding.Parameter) ||
                !seenParameters.Add(binding.Parameter))
            {
                return OperationResult<int>.Fail(
                    "связки имён параметров заданы неоднозначно: пустое имя, " +
                    "пустой параметр, повторное имя или повторный параметр",
                    ImportBindingInvalidCode);
            }
        }

        // Prepared state is assembled separately from live state.
        var restored = new Dictionary<Parameter, (float[] m, float[] v)>(
            ReferenceEqualityComparer.Instance);
        foreach (var entry in portableState.Entries)
        {
            // The entry's name must resolve to a parameter in the current model.
            if (!bindingByKey.TryGetValue(entry.Key, out var parameter))
            {
                return OperationResult<int>.Fail(
                    $"запись «{entry.Key}» не разрешается ни в один параметр текущей модели",
                    ImportKeyNotBoundCode);
            }

            // Number of parameter coordinates in the current process.
            var parameterLength = parameter.Value.Data.Length;
            // The entry's length and shape must match the parameter exactly.
            if (entry.FirstMoment.Count != parameterLength ||
                entry.SecondMoment.Count != parameterLength ||
                parameter.Value.Shape.TotalElements != parameterLength ||
                !AdamWPortableParameterState.HasValidShape(
                    parameter.Value.Shape.Dimensions, parameterLength) ||
                !entry.Dimensions.SequenceEqual(parameter.Value.Shape.Dimensions))
            {
                return OperationResult<int>.Fail(
                    $"запись «{entry.Key}»: форма [{string.Join(", ", entry.Dimensions)}] " +
                    $"или длина {entry.FirstMoment.Count} не совпадает с параметром " +
                    $"[{string.Join(", ", parameter.Value.Shape.Dimensions)}] длиной {parameterLength}",
                    ImportShapeMismatchCode);
            }

            // Numerical validation occurs before any assignment to live state:
            // a negative second moment would produce the square root of a negative number.
            var values = AdamWPortableParameterState.ValidateMomentValues(
                entry.Key, entry.FirstMoment, entry.SecondMoment);
            if (!values.IsSuccess)
                return values;

            // A duplicate entry for the same parameter makes the import ambiguous.
            if (!restored.TryAdd(
                    parameter,
                    (entry.FirstMoment.ToArray(), entry.SecondMoment.ToArray())))
            {
                return OperationResult<int>.Fail(
                    $"запись «{entry.Key}» повторно задаёт состояние того же параметра",
                    ImportParameterDuplicateCode);
            }
        }

        // Replacement occurs only after every entry has been validated.
        _state = restored;
        _step = portableState.Step;
        // The number of imported entries is the useful result of the operation.
        return OperationResult<int>.Ok(restored.Count);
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
