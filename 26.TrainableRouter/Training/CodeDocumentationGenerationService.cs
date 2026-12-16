// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
using System.Diagnostics;
using System.Runtime.InteropServices; // We read the actual float bytes of the parameters without changing the values.
using System.Security.Cryptography; // The identity of the control is derived from the real full state.
using System.Text.Json; // The canonical local passport of the groups preserves the owner keys.
using AgentInfrastructure; // The new offline boundary returns the existing OperationResult.
using AgentInfrastructure.Logical; // Non-critical exceptions are not turned into a successful generation.
using ContinuousLearning;
using LoRA;
using Tokenizer;
using TransformerModel; // Only the owner-created model stays inside the generation service.

namespace TrainableRouter.Training;

// Explicit trusted host configuration, never an HTTP request or assessment corpus profile.
public sealed record CodeDocumentationGenerationOptions(
    CodeDocumentationRepositoryOwnedModelCheckpointStartRequest StartRequest,
    BpeTokenizer Tokenizer, CodeDocumentationStudentGenerationSettings Settings);

public sealed record CodeDocumentationControlParameterIdentity(string Key, int[] Shape, int ValueCount, string Sha256); // We check each owner-keyed group on the exact bytes.
public sealed record CodeDocumentationControlStateIdentity(string FullCheckpointSha256, long ByteLength, string BaseSha256, string LoraASha256, string LoraBSha256, string RandomStateSha256, IReadOnlyList<CodeDocumentationControlParameterIdentity> Parameters); // We separate the base weights, both LoRA sides and the actual RNG cursors.
public sealed record CodeDocumentationInitialControlReceipt(CodeDocumentationGenerationResult Generation, CodeDocumentationControlStateIdentity? Before, CodeDocumentationControlStateIdentity? After, string PrivateSnapshotRelativePath); // The receipt does not return the model or a trusted handle to the caller.

public sealed class CodeDocumentationGenerationService
{
    private readonly CodeDocumentationRepositoryOwnedModelCheckpointStartRequest _start;
    private readonly CodeDocumentationStudentGenerationSettings _settings;
    private readonly byte[] _tokenizerBytes;
    public string RepositoryRoot => _start.RepositoryRoot;
    public string DomainSlug => _start.DomainSlug;
    public CodeDocumentationGenerationService(CodeDocumentationGenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _start = options.StartRequest with
        {
            ModelConfig = options.StartRequest.ModelConfig with { },
            LoraConfig = options.StartRequest.LoraConfig is null ? null : LoraApplicator.ValidateAndCanonicalize(options.StartRequest.LoraConfig)
        };
        _settings = options.Settings with { };
        using var stream = new MemoryStream(); options.Tokenizer.Save(stream);
        _tokenizerBytes = stream.ToArray();
    }

    public CodeDocumentationGenerationResult Generate(CodeDocumentationGenerationInput input,
        CancellationToken cancellationToken = default)
        => GenerateCore(input, cancellationToken, null, null); // The ordinary consumer keeps the former START and the serving-only path.

    public OperationResult<CodeDocumentationInitialControlReceipt> GenerateInitialControl(CodeDocumentationGenerationInput input, CancellationToken cancellationToken = default) // The separate offline control does not publish accepted state and does not train.
        => GenerateControlCore(input, cancellationToken, retained: false); // The first initialization keeps the former new-only contract.

    public OperationResult<CodeDocumentationInitialControlReceipt> GenerateRetainedInitialControl(CodeDocumentationGenerationInput input, CancellationToken cancellationToken = default) // The separately permitted diagnostic uses the former immutable snapshot without overwriting it.
        => GenerateControlCore(input, cancellationToken, retained: true); // The model stays owner-created; the caller passes neither weights nor a handle.

    private OperationResult<CodeDocumentationInitialControlReceipt> GenerateControlCore(CodeDocumentationGenerationInput input, CancellationToken cancellationToken, bool retained) // Both control stages share the former START→shared Generate chain.
    { // The effect is limited to the single new private snapshot of the current RP01 control.
        const string relative = ".kiro/xiigen-slices/work/results/RP01.03A-initial-control-binding-20261014/private/initial.weights.bin"; // The export must not be redirected into the exam or accepted tree.
        CodeDocumentationControlStateIdentity? before = null, after = null; // Until the actual owner START the states are not considered observed.
        var snapshotMismatch = false; // A mismatch of the recreated state with the snapshot does not admit a prediction.
        string? snapshotError = null; // The destination/length checks keep the former typed refusal codes after the deferred open.
        try // We keep the typed refusal on a custody or model error.
        { // An explicit seed and cold authorization are mandatory only for this offline control.
            if (!_start.ColdStartPolicy.IsAuthorized || _start.BaseInitializationSeed is null || _start.LoraConfig is null || _start.AdapterSeedAuthority is null) // We do not open a new path of a hidden cold start.
                return OperationResult<CodeDocumentationInitialControlReceipt>.Fail("Initial control requires explicit clean-start and independent base/adapter seed authority.", "INITIAL_CONTROL_AUTHORITY_INVALID"); // There is no substitution of the human reason or of the caller's Model.
            var path = Path.GetFullPath(Path.Combine(RepositoryRoot, relative)); // The address is computed by the owner from the already verified canonical root.
            var directory = Path.GetDirectoryName(path)!; // The new snapshot stays in the fixed private directory.
            if (!CodeDocumentationRepositoryOwnedModelCheckpointStartService.ValidateRequest(_start).IsSuccess || SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(path) || !SecureLocalFileBoundary.HasCustodyOwnerOnlyDirectoryMode(directory) || Directory.Exists(path) || (retained ? !File.Exists(path) || !SecureLocalFileBoundary.HasCustodyOwnerOnlyFileMode(path) : File.Exists(path))) // Reuse admits only the former protected file; the new mode does not overwrite existing state.
                return OperationResult<CodeDocumentationInitialControlReceipt>.Fail("Initial control custody or new-only destination is invalid.", "INITIAL_CONTROL_DESTINATION_INVALID"); // The refusal precedes the owner START and the creation of the file.
            FileStream? snapshot = null; // We neither open nor create a snapshot before the initial-only admission of the real START.
            try // The lifetime of the handle is limited to the single shared control call.
            { // The presence of an accepted candidate must refuse before any snapshot effect.
                var result = GenerateCore(input, cancellationToken, model => // The public caller receives neither this private observer nor the model.
                { // Freeze the actual state before the first prediction, using the existing serializer.
                    snapshot = SecureLocalFileBoundary.OpenCustodyOwnerOnlyFile(path, retained ? FileMode.Open : FileMode.CreateNew, retained ? FileAccess.Read : FileAccess.ReadWrite, FileShare.None, FileOptions.SequentialScan, 81920); // The snapshot is opened only after the discovery-only START admission.
                    if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(snapshot.SafeFileHandle, path)) throw new IOException(snapshotError = "INITIAL_CONTROL_DESTINATION_INVALID"); // We do not serialize into an unknown surface.
                    if (retained && (snapshot.Length <= 0 || snapshot.Length > _start.MaximumCheckpointBytes)) throw new IOException(snapshotError = "INITIAL_CONTROL_RETAINED_SNAPSHOT_INVALID"); // An empty/corrupt boundary is not replaced by a fresh state.
                    var retainedHash = retained ? TrainingSourceProvenance.Sha256(snapshot) : null; // The identity of the actual protected snapshot is fixed before the prediction.
                    if (retained) // The recreated owner model must match the former full bytes.
                    { // We do not load caller weights and do not rewrite the immutable snapshot.
                        using var actual = new MemoryStream(); model.SaveCheckpointToStream(actual); // The existing serializer reads the recreated production state.
                        var actualHash = TrainingSourceProvenance.Sha256(actual); // We check all weights, including the actual project LoRA.
                        snapshotMismatch = actualHash != retainedHash || actual.Length != snapshot.Length; // Any change of init/config/source is detected before the prediction.
                        if (snapshotMismatch) throw new IOException("INITIAL_CONTROL_RETAINED_SNAPSHOT_MISMATCH"); // The private observer interrupts the shared Generate before model inference.
                        before = CaptureControlState(model, actualHash, actual.Length); // Only a byte-identical state is admitted as a retained no-update control.
                    } // We finish the retained hash guard without write effects.
                    else // The initial mode saves a full new snapshot with the former serializer.
                    { // The new-only file is opened under verified custody after a clean initial admission.
                        model.SaveCheckpointToStream(snapshot); // We write the full owner-created LlmModel, including the real project LoRA.
                        snapshot.Flush(flushToDisk: true); // The snapshot must be durable before the generation.
                        before = CaptureControlState(model, TrainingSourceProvenance.Sha256(snapshot), snapshot.Length); // We hash the same open full checkpoint bytes.
                    } // We do not mix the new snapshot with the retained runtime receipt.
                }, model => // The readback is performed also after a cooperative cancellation of the generation.
                { // We do not turn a timeout into a loss of the before/after evidence.
                    using var state = new MemoryStream(); // This is a serialization comparison, not a new trainer/accepted artifact.
                    model.SaveCheckpointToStream(state); // The former serializer reads the real post-inference state.
                    after = CaptureControlState(model, TrainingSourceProvenance.Sha256(state), state.Length); // We keep the actual state identity without a repeated prediction.
                }, initialOnly: true); // BOTH initial controls use the same owner refusal before accepted payload reads/import.
                if (snapshotError is not null) return OperationResult<CodeDocumentationInitialControlReceipt>.Fail("Initial control snapshot validation failed before inference.", snapshotError); // The deferred open does not turn the former typed guards into a generic generation error.
                if (snapshotMismatch) return OperationResult<CodeDocumentationInitialControlReceipt>.Fail("Recreated model differs from the retained snapshot; inference was not started.", "INITIAL_CONTROL_RETAINED_SNAPSHOT_MISMATCH"); // We do not turn a mismatch into a valid control or a fallback.
                if (before is not null && after is not null && (before.FullCheckpointSha256 != after.FullCheckpointSha256 || before.RandomStateSha256 != after.RandomStateSha256)) // Inference must not change the weights or the adapter RNG.
                    return OperationResult<CodeDocumentationInitialControlReceipt>.Fail("Read-only inference changed model state.", "INITIAL_CONTROL_STATE_CHANGED"); // A changed state never becomes a valid control.
                return OperationResult<CodeDocumentationInitialControlReceipt>.Ok(new(result, before, after, relative)); // A generation error is kept inside the real receipt; no quality is assigned.
            } // All result branches leave disposal to the owner of the handle.
            finally { snapshot?.Dispose(); } // A START refusal creates neither a handle nor a file; the other branches close the snapshot.
        } // We finish the limited offline effect.
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception)) // An error stays an error, the snapshot/history is kept.
        { // We do not start a repeated START, a fallback or an optimizer.
            return OperationResult<CodeDocumentationInitialControlReceipt>.Fail("Initial control failed; inspect the retained diagnostic state before any retry.", "INITIAL_CONTROL_FAILED"); // A refusal does not give out a fake pass or an accepted state.
        } // We close the nonfatal boundary.
    } // We close the real private no-update control.

    private CodeDocumentationControlStateIdentity CaptureControlState(LlmModel model, string fullSha256, long byteLength) // The identity is always derived from the actual owner model.
    { // The only checkpoint key catalogue is defined by LlmModel, not by a new parser.
        var parameters = model.GetCheckpointParameterEntries().OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => new CodeDocumentationControlParameterIdentity(entry.Key, entry.Parameter.Value.Shape.Dimensions.ToArray(), entry.Parameter.Value.Data.Length, Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(entry.Parameter.Value.Data.AsSpan()))).ToLowerInvariant())).ToArray(); // All float bytes and shapes are read without writing.
        string Group(string prefix, string? suffix = null) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(parameters.Where(entry => entry.Key.StartsWith(prefix, StringComparison.Ordinal) && (suffix is null || entry.Key.EndsWith(suffix, StringComparison.Ordinal))).ToArray()))).ToLowerInvariant(); // The diagnostic digest contains exact keys, shapes, lengths and raw-value hashes.
        var random = model.CaptureRandomState(_start.RuntimeCompatibility.TopologySha256, LoraRandomStateIdentity.ComputeLoraConfigurationSha256(_start.LoraConfig!, _start.AdapterSeedAuthority!), 0); // The real owner fixes each initialization/dropout cursor.
        return new(fullSha256, byteLength, Group("base."), Group("lora.", ".lora_a"), Group("lora.", ".lora_b"), Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(random))).ToLowerInvariant(), parameters); // The actual suffixes are defined by LoraLinear, not by new placeholder labels.
    } // We close the observation-only fingerprint.

    private CodeDocumentationGenerationResult GenerateCore(CodeDocumentationGenerationInput input, CancellationToken cancellationToken, Action<LlmModel>? beforeGeneration, Action<LlmModel>? afterGeneration, bool initialOnly = false) // The offline control and the ordinary consumer share exactly one START→Generate chain; the default leaves the ordinary loading.
    {
        var elapsed = Stopwatch.StartNew(); double loadMilliseconds = 0;
        Stopwatch? generationElapsed = null;
        CodeDocumentationStudentSourceIdentity? identity = null;
        string? tokenizerHash = null;
        string digest = string.Empty;
        try
        {
            CodeDocumentationStudentGeneration.ValidateInput(input, DomainSlug);
            digest = CodeDocumentationStudentGeneration.InputSha256(input.OwnerInput);
            cancellationToken.ThrowIfCancellationRequested();
            using var tokenizerStream = new MemoryStream(_tokenizerBytes, writable: false);
            var tokenizer = BpeTokenizer.Load(tokenizerStream);
            tokenizerHash = tokenizer.ComputeStateSha256();
            if (tokenizerHash != _start.RuntimeCompatibility.TokenizerSha256)
                return Failure("CODE_DOCUMENTATION_GENERATION_TOKENIZER_MISMATCH", "ERROR");
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(_start, cancellationToken, initialOnly); // The initial-only refusal happens inside the discovery owner before the accepted payload, not in a late manifest check.
            loadMilliseconds = elapsed.Elapsed.TotalMilliseconds;
            if (!loaded.IsSuccess || loaded.Value is null)
                return Failure(loaded.ErrorCode ?? "CODE_DOCUMENTATION_GENERATION_SOURCE_UNAVAILABLE",
                    loaded.ErrorCode == CodeDocumentationRepositoryOwnedModelCheckpointStartService.CancelledErrorCode
                        ? "CANCELLED" : "ERROR");
            var manifest = loaded.Value.ParentManifest;
            identity = manifest is null
                ? new("explicitly_authorized_clean_initial_state", DomainSlug, _start.ModelIdSlug, _start.ModelVersion, null, null, null)
                : new("repository_published_checkpoint", manifest.Domain, manifest.ModelId, manifest.Version,
                    manifest.Step, manifest.ManifestSha256, manifest.WeightsSha256);
            // This isolated loaded instance is serving-only; do not mutate flags, weights or RNG.
            var handle = CodeDocumentationStudentHandle.BindVerified(loaded.Value.Model, tokenizer, identity);
            beforeGeneration?.Invoke(loaded.Value.Model); // The private control observer fixes exactly the serving instance before the prediction.
            generationElapsed = Stopwatch.StartNew();
            Inference.TextGenerationReceipt receipt; // We keep the same real generation receipt.
            try { receipt = CodeDocumentationStudentGeneration.Generate(handle, input, _settings, cancellationToken); } // The single prediction uses the former framing and decoder.
            finally { afterGeneration?.Invoke(loaded.Value.Model); } // Even a timeout keeps the actual post-inference state hash.
            if (receipt.Text.Length > _settings.MaxAnswerChars)
                return Failure("CODE_DOCUMENTATION_GENERATION_OUTPUT_BOUND_EXCEEDED", "ERROR");
            return new(input.RequestId, input.DomainSlug, input.ContractVersion,
                CodeDocumentationStudentGeneration.FramingVersion, digest, receipt.Text, identity, tokenizerHash,
                CodeDocumentationStudentGeneration.SettingsSha256(_settings), receipt.PromptTokenCount,
                receipt.GeneratedTokenCount, receipt.StopReason, loadMilliseconds, receipt.ElapsedMilliseconds,
                elapsed.Elapsed.TotalMilliseconds, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        { return Failure("CODE_DOCUMENTATION_GENERATION_CANCELLED", "CANCELLED"); }
        catch (ArgumentException exception)
        { return Failure(exception.Message.StartsWith("TEXT_GENERATOR_", StringComparison.Ordinal) ||
            exception.Message.StartsWith("CODE_DOCUMENTATION_GENERATION_", StringComparison.Ordinal)
                ? exception.Message : CodeDocumentationStudentGeneration.InvalidErrorCode, "ERROR"); }
        catch (Exception exception) when (AgentInfrastructure.Logical.SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        { return Failure("CODE_DOCUMENTATION_GENERATION_FAILED", "ERROR"); }

        CodeDocumentationGenerationResult Failure(string code, string stop)
            => new(input?.RequestId ?? "", input?.DomainSlug ?? "", CodeDocumentationStudentGeneration.ContractVersion,
                CodeDocumentationStudentGeneration.FramingVersion, digest, null, identity, tokenizerHash,
                CodeDocumentationStudentGeneration.SettingsSha256(_settings), null, null, stop,
                loadMilliseconds, generationElapsed?.Elapsed.TotalMilliseconds ?? 0, elapsed.Elapsed.TotalMilliseconds, code);
    }
}
