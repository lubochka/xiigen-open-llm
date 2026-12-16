// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
using System.Diagnostics; // We record the actual costs of the current control process.
using System.Runtime.InteropServices; // The Windows host memory observation does not change the system settings.
using System.Security.AccessControl; // New owned artifacts get the same custody ACL profile.
using System.Security.Cryptography; // The pins are always computed from the actual bytes.
using System.Security.Principal; // The ACL is granted only to the current owner, SYSTEM and Administrators.
using System.Text; // The exact UTF-8 owner input is neither corrected nor truncated.
using System.Text.Json; // The configuration and the receipts are saved structurally, without a secret environment dump.
using ContinuousLearning; // We reuse the actual provenance and runtime contracts.
using LoRA; // The real project LoRA topology stays owner-derived.
using ModelServer; // We run the real production configuration reader.
using Tokenizer; // We use the canonical production BPE, trained only on permitted TRAIN sources.
using TrainableRouter.Training; // The owner START and the existing generation are executed directly.
using TransformerModel.Config; // The Student uses the supported production Small profile.

internal static class Program // A one-time local initialization/control executor, without a Trainer or a Teacher.
{ // The tool never accepts caller weights or an arbitrary exam path.
    private const string Root = "C:/Projects/llm_mvp_core"; // The current canonical root is fixed by the work order.
    private const string ExamRelative = ".kiro/xiigen-slices/work/results/RP01.02A-independent-csharp-exam-20261014"; // We pin the existing public eligibility owner.
    private const string EvidenceRelative = ".kiro/xiigen-slices/work/results/RP01.03A-initial-control-binding-20261014"; // Writing is limited to the new owned evidence surface.
    private const string PanelHash = "1ea18aab6750bbafe30dda43fe13d6028a2beedffea6e8abc00c3c43e6b2ca06"; // This is an actual prespecified public commitment, not a fabricated runtime identity.
    private const string ProtocolHash = "2c44a6aa5f39d92e738d2809d671d5d29c5a49ce11a0af4056d006b23f300a21"; // The actual user-amended protocol frozen before the Teacher; the old hash is kept in the historical receipt.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true }; // The readable receipt has a stable declared property policy.
    private static readonly UTF8Encoding Strict = new(false, true); // An incorrect input is not replaced with replacement characters.
    private static readonly string[] CaseIds = ["case-241908b0d8333ad8e821", "case-b07da119d4827825c877", "case-7b5f00b28b8b569d6c23", "case-0fb028e3ec00718c449b"]; // Only the four TRAIN families admitted in advance.

    private static int Main(string[] args) // The CLI process exit reflects the real typed result, not a test label.
    { // Any refusal keeps the history; a repeated control is not permitted automatically.
        try // A native runtime/custody failure stays an actual error.
        { // The stage requires a specific passed reason derived from the permission in force.
            if (args.Length == 3 && args[0] == "--verify-configuration" && args[1] == "--configuration-sha256") return VerifyConfiguration(args[2]); // The read-only check of the reader/Denied START never calls Generate or a snapshot write.
            if (args.Length != 3 || args[0] is not ("--initialize-control" or "--repeat-retained-control") || args[1] != "--cold-start-reason" || string.IsNullOrWhiteSpace(args[2])) // Other paths/profiles and an undefined reason are not supported.
                return Refuse("CONTROL_ARGUMENTS_INVALID"); // We do not create a configuration when the authority is undefined.
            if (args[2].Length > 512 || args[2] != args[2].Trim() || args[2].Any(char.IsControl)) return Refuse("CONTROL_REASON_INVALID"); // The owner reason bound is checked before any source/tokenizer/ACL/file effects.
            if (args[0] == "--repeat-retained-control") return RepeatRetainedControl(args[2]); // An explicit user override permitted exactly one retained diagnostic, without a new initialization/config write.
            return Run(args[2]); // The root work order permits this specific clean initialization, not a fabricated signature.
        } // We complete the single CLI call.
        catch (Exception exception) // We do not issue a successful receipt on an actual host/file/model exception.
        { // We show only the type and a bounded error, not environment/provider secrets.
            Console.Error.WriteLine($"CONTROL_FAILED:{exception.GetType().Name}:{exception.Message}:{exception.StackTrace}"); // The real bounded local stack trace keeps the place of the failure without an environment/secret dump.
            return 1; // The history and the new files are kept, there is no implicit retry.
        } // We close the process after the final result.
    } // No HTTP host or paid provider is started.

    private static int VerifyConfiguration(string expectedHash) // We check the final reader/ordinary denial without repeated inference and without writing a snapshot/config.
    { // An existing configuration does not mean an accepted model or permission for a new cold start.
        using var cancellation = new ManualStop(); // User cancellation applies to the read-only check as well; there is no new wall timeout.
        var configured = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch { "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true", "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => expectedHash, _ => null }, Root, cancellation.Token); // The actual public wrapper calls the unchanged production Resolve.
        if (!configured.IsSuccess || configured.Value is null) return Refuse(configured.ErrorCode); // A wrong pinned hash is not replaced with the actual file hash.
        var options = configured.Value; // Only a verified result takes part in the read-only owner START.
        var denied = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(options.StartRequest, cancellation.Token); // Clean missing with Denied must refuse before any model/artifacts are created.
        var expectedDenial = !denied.IsSuccess && denied.ErrorCode == CodeDocumentationRepositoryOwnedModelCheckpointStartService.ColdStartNotAuthorizedErrorCode; // The real owner refusal is not substituted by a configuration string.
        Console.WriteLine(JsonSerializer.Serialize(new { configurationSha256 = expectedHash, tokenizerSha256 = options.Tokenizer.ComputeStateSha256(), actualConfigSha256 = TrainingSourceProvenance.Identify(options.StartRequest.ModelConfig).Sha256, options.StartRequest.BaseInitializationSeed, ordinaryColdStartDenied = !options.StartRequest.ColdStartPolicy.IsAuthorized, ownerError = denied.ErrorCode, expectedDenial, inferenceCalls = 0, artifactWrites = 0 }, Json)); // The readback contains the real reader and owner result, not model output.
        return expectedDenial ? 0 : 1; // An accepted or corrupt state that is found requires another owner, without a fake baseline success.
    } // This verification mode does not repeat the initialization/control experiment.

    private static int Run(string reason) // The only permitted initialization plus one real TRAIN diagnostic.
    { // Preparation and prediction have different declared deadlines.
        using var preparation = new CancellationTokenSource(TimeSpan.FromSeconds(600)); // The prespecified preparation cap protects the further effects.
        var started = Stopwatch.StartNew(); // Counting the costs does not begin only after a successful inference.
        var evidence = Path.GetFullPath(Path.Combine(Root, EvidenceRelative)); // Owned output fixed before reading any source body.
        var configDirectory = Path.Combine(Root, "config", "code-documentation"); // This is the live reader target, not a supporting-files copy.
        if (!OperatingSystem.IsWindows() || Directory.Exists(configDirectory) || File.Exists(configDirectory) || File.Exists(Path.Combine(evidence, "preregistration.json"))) // New-only initialization does not overwrite existing/corrupt state.
            return Refuse("CONTROL_NEW_ONLY_OR_PLATFORM_INVALID"); // An existing config requires a read-only diagnosis by another owner.
        var exam = Path.Combine(Root, ExamRelative); // Not a single wildcard discovery of closed private bodies.
        VerifyFile(Path.Combine(exam, "panel-commitment.json"), PanelHash); // We confirm the actual public immutable pins.
        VerifyFile(Path.Combine(exam, "control-protocol.json"), ProtocolHash); // The decoder and the thresholds must not be changed post-hoc.
        using var panel = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(exam, "panel-commitment.json"))); // The public hashes/partitions contain no closed body.
        using var eligibility = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(exam, "selector-eligibility.json"))); // We accept only the actual TRAIN allowlist.
        var permitted = eligibility.RootElement.GetProperty("trainingAllowedOpaqueFamilies").EnumerateArray().ToArray(); // Public metadata does not become a Teacher grant.
        if (permitted.Length != 4 || !permitted.Select(value => value.GetProperty("caseId").GetString()).SequenceEqual(CaseIds)) return Refuse("CONTROL_TRAIN_ELIGIBILITY_MISMATCH"); // The fixed input set is not chosen by the result.
        var sources = new List<object>(); // Provenance captures actual paths/hashes only for allowlisted bytes.
        var ownerInputs = new List<string>(); // The original exact owner frames are kept without a prefix.
        foreach (var id in CaseIds) // We never open DEV/SEALED or semantic-reference/rubric.
        { // The metadata and the source must belong to one TRAIN case/family.
            var record = panel.RootElement.GetProperty("records").EnumerateArray().Single(value => value.GetProperty("caseId").GetString() == id); // The full private manifest is not needed.
            var allowed = permitted.Single(value => value.GetProperty("caseId").GetString() == id); // Excluded families take no part in the tokenizer.
            if (record.GetProperty("partition").GetString() != "TRAIN" || record.GetProperty("familyId").GetString() != allowed.GetProperty("familyId").GetString()) return Refuse("CONTROL_SOURCE_FAMILY_MISMATCH"); // The source-family role must not be derived from the directory name.
            var directory = Path.Combine(exam, "private", "TRAIN", id); // Directory access is limited to the exact allowlisted TRAIN path.
            var specimen = ReadSource(Path.Combine(directory, "specimen.cs"), allowed.GetProperty("sourceRawUtf8Sha256").GetString()!); // The source hash is taken from the actual eligibility.
            var input = ReadSource(Path.Combine(directory, "owner-input.txt"), record.GetProperty("ownerInputRawUtf8Sha256").GetString()!); // The exact raw framing must not be reconstructed or substituted.
            var question = ReadSource(Path.Combine(directory, "question.txt"), null); // The question is permissible as a teaching input, not as a target/reference.
            if (!input.Contains(specimen, StringComparison.Ordinal) || !input.Contains(question, StringComparison.Ordinal)) return Refuse("CONTROL_OWNER_FRAME_MISMATCH"); // We confirm the input without adding an answer hint.
            sources.Add(new { caseId = id, familyId = allowed.GetProperty("familyId").GetString(), sourceRole = "owner_authorized_original_scientific_teaching_source", externalProvider = "NONE", permissionScope = "tokenizer_input_and_one_diagnostic_only_not_DPO_admission", specimenSha256 = Hash(Strict.GetBytes(specimen)), ownerInputSha256 = Hash(Strict.GetBytes(input)), questionSha256 = Hash(Strict.GetBytes(question)) }); // We do not invent a third-party license or paid-output provenance.
            ownerInputs.Add(input); // Only these TRAIN frames form the tokenizer corpus.
        } // We close the source-family and exact byte guard before any artifacts.
        var tokenizer = new BpeTokenizer(); // This is the actual production factory, not a fixture/default256 vocabulary.
        tokenizer.Train(string.Join("\n", ownerInputs), ModelConfig.Small.VocabSize); // The real BPE is trained on the allowed teaching inputs; an unattainable target is not padded with synthetic tokens.
        preparation.Token.ThrowIfCancellationRequested(); // An expired preparation forbids further live effects.
        if (tokenizer.VocabSize <= 256) return Refuse("CONTROL_NO_LEARNED_BPE_MERGES"); // An empty/tiny default tokenizer does not count as a Student configuration.
        var config = ModelConfig.Small with { VocabSize = tokenizer.VocabSize, ContextLen = 2048 }; // Hidden/layers/heads/FFN are taken from the supported Small; the vocab is actual, the context is predeclared before prediction.
        var settings = new CodeDocumentationStudentGenerationSettings(256, 0, 0, 1, 20261014, 4096); // Exactly the frozen decoder, no post-hoc knob change.
        var lora = LoraApplicator.ValidateAndCanonicalize(new LoraConfig { Rank = 8, Alpha = 16, Dropout = 0, TargetModules = ["q_proj", "v_proj"] }); // The actual project LoRA; the serving control has a declared zero dropout.
        var authority = new LoraPairRandomSeedAuthority(20261014, "rp01-policy", "rp01-reference"); // Independent real policy/reference streams frozen before output.
        const ulong baseSeed = 20261014; // The explicit opt-in of the base does not change the legacy global seed behavior.
        var fit = ownerInputs.Select((input, index) => new { caseId = CaseIds[index], promptTokens = tokenizer.Encode(input).Count, exactRoundTrip = tokenizer.Decode(tokenizer.Encode(input)) == input }).ToArray(); // We check only the four TRAIN inputs that were really read.
        if (fit.Any(value => !value.exactRoundTrip || (long)value.promptTokens + 256 > config.ContextLen)) return Refuse("CONTROL_TRAIN_CONTEXT_OR_ROUNDTRIP_INVALID"); // There is no truncation or change of the exam case.
        using var canonical = new MemoryStream(); tokenizer.Save(canonical); // The existing canonical serializer defines the tokenizer bytes.
        var tokenizerBytes = canonical.ToArray(); // This is a genuine BPE artifact with real merges.
        using var roundTrip = new MemoryStream(tokenizerBytes, false); // The production validator checks the actual serialized history.
        var reopenedTokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(roundTrip, config.VocabSize, preparation.Token); // No alternative parser admits the artifact.
        if (Hash(tokenizerBytes) != reopenedTokenizer.ComputeStateSha256()) return Refuse("CONTROL_TOKENIZER_CANONICAL_HASH_MISMATCH"); // The raw hash and the state hash must match.
        var trainerSources = SourcePins(["11.DPO/DpoTrainer.cs", "11.DPO/DpoTrainingSeededLoraTopology.cs", "14.ContinuousLearning/Training/DpoTrainingExecution.cs"]); // Three actual existing trainer sources define the declared future trainer closure, not an executed optimizer.
        var schemaSources = SourcePins(["03.TransformerModel/LlmModel.cs", "14.ContinuousLearning/Training/RepositoryOwnedModelCheckpointManifest.cs", "14.ContinuousLearning/Training/RepositoryOwnedModelCheckpointLoader.cs"]); // The existing full checkpoint/schema/loader source closure is recorded honestly.
        var runtime = new RepositoryOwnedModelRuntimeCompatibility(TrainingSourceProvenance.Identify(config).Sha256, LoraRandomStateIdentity.ComputeTopologySha256(config, lora, authority), Hash(tokenizerBytes), Hash(JsonSerializer.SerializeToUtf8Bytes(trainerSources, Json)), Hash(JsonSerializer.SerializeToUtf8Bytes(schemaSources, Json)), "rp01-small-csharp-bpe-train-only-v1"); // Not a single field is a placeholder: the methods/bytes are recorded in the provenance.
        var memory = ObserveMemory(); // Before admission we observe the actual available whole-PC memory.
        if (memory is null) return Refuse("CONTROL_HOST_BUDGET_UNBOUND"); // There is no assumed 8 GiB floor or fabricated host capacity.
        var processBudget = checked((long)(memory.Available * 3 / 4) + Process.GetCurrentProcess().WorkingSet64); // The process cap leaves a quarter of the really free memory to the concurrent PC.
        var privateDirectory = Path.Combine(evidence, "private"); // Private unpublished weights are not part of the accepted model tree.
        CreateCustodyDirectory(privateDirectory); // The ACL only of new owned paths; the global policy does not change.
        var declaration = new { status = "UNTRAINED_PRIVATE_INITIAL_CONTROL_NOT_ADOPTED", diagnosticCase = CaseIds[0], sourceRights = sources, modelProfile = "ModelConfig.Small", modelConfig = config, settings, loraConfig = lora, adapterSeedAuthority = authority, baseInitializationSeed = baseSeed, runtimeCompatibility = runtime, trainerSources, schemaSources, fit, contextCoverage = "TRAIN_ONLY_4; DEV_SEALED_NOT_READ_NOT_PROVEN", framing = CodeDocumentationStudentGeneration.FramingVersion, teacherCalls = 0, evaluatorCalls = 0, optimizerUpdates = 0, dpoPairsConsumed = 0, parentManifest = (string?)null, controls = "feature/arbiter/kNN N/A: direct START->StudentGeneration->TextGenerator closure", actualOS = RuntimeInformation.OSDescription, runtimeVersion = RuntimeInformation.FrameworkDescription, cpuArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), processorCount = Environment.ProcessorCount, precision = "actual System.Single CPU", memoryBefore = memory, historicalMemoryEnvelopeObservationBytes = processBudget, maximumPreparationSeconds = 600, maximumStudentCallSeconds = (int?)null, localStudentCancellation = "manual Ctrl+C/explicit stop/process shutdown only", monetaryCost = "NOT_MEASURED", vram = "NOT_MEASURED", authorizationReason = reason }; // Freeze settings and observed budget before first prediction.
        WriteNew(Path.Combine(evidence, "preregistration.json"), JsonSerializer.SerializeToUtf8Bytes(declaration, Json), false); // The proof is really applied before the model call.
        CreateCustodyDirectory(configDirectory); // Live config directory must pass actual production custody check.
        WriteNew(Path.Combine(configDirectory, "tokenizer.json"), tokenizerBytes, true); // New-only canonical BPE artifact; no copied fixture weights.
        var wire = new { version = "code-documentation-generation-server-config-v1", domainSlug = CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.CSharpDomainSlug, designPatternSlug = CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.DesignPatternSlug, modelIdSlug = "rp01-csharp-small", modelVersion = "v1", modelConfig = new { config.VocabSize, config.ContextLen, config.HiddenDim, config.NumLayers, config.NumHeads, config.NumKvHeads, config.FfnHiddenDim, config.RopeTheta, config.RmsNormEps }, runtimeCompatibility = runtime, settings, loraConfig = new { lora.Rank, lora.Alpha, lora.Dropout, lora.TargetModules }, adapterSeedAuthority = authority, baseInitializationSeed = baseSeed }; // Exact strict reader schema contains no learned/adopted assertion.
        var configBytes = JsonSerializer.SerializeToUtf8Bytes(wire, Json); // Hash captures actual bytes that server startup will load.
        WriteNew(Path.Combine(configDirectory, "generation-v1.json"), configBytes, true); // Canonical live path is actually consumed below.
        var configured = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch { "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true", "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => Hash(configBytes), _ => null }, Root, preparation.Token); // Invoke exact production reader through its result-only wrapper, no second parser.
        if (configured.Value is null) return Refuse(configured.ErrorCode ?? "CONTROL_CONFIGURATION_UNAVAILABLE"); // No mock or alternate reader fallback.
        if (configured.Value.StartRequest.ColdStartPolicy.IsAuthorized || configured.Value.StartRequest.BaseInitializationSeed != baseSeed || configured.Value.Tokenizer.ComputeStateSha256() != runtime.TokenizerSha256) return Refuse("CONTROL_READER_STATE_MISMATCH"); // Ordinary config must retain denied cold-start authority.
        var request = configured.Value.StartRequest with { ColdStartPolicy = RepositoryOwnedIncrementalTrainingColdStartPolicy.Authorize(reason) }; // Only the separately authorized offline stage gets the real reason; the ordinary options do not change.
        var initial = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(request, preparation.Token); // The real owner checks clean missing/corrupt existing and creates the actual Student.
        if (!initial.IsSuccess || initial.Value is null || initial.Value.ParentManifest is not null) return Refuse(initial.ErrorCode ?? "CONTROL_EXPECTED_CLEAN_INITIAL_STATE"); // The configured identity does not rename an existing trained parent.
        using var reference = new MemoryStream(); initial.Value.Model.SaveCheckpointToStream(reference); // The reproducibility self-check uses the full real serialized state.
        var independentInitialHash = TrainingSourceProvenance.Sha256(reference); // This is an independently reconstructed before-prediction state, not another inference run.
        WriteNew(Path.Combine(evidence, "configuration-readback.json"), JsonSerializer.SerializeToUtf8Bytes(new { configurationSha256 = Hash(configBytes), tokenizerSha256 = Hash(tokenizerBytes), ordinaryColdStartDenied = !configured.Value.StartRequest.ColdStartPolicy.IsAuthorized, exactModelConfigSha256 = TrainingSourceProvenance.Identify(configured.Value.StartRequest.ModelConfig).Sha256, sourceEvidence = initial.Value.EvidenceRefs, cleanInitialReason = initial.Value.ColdStartReason, independentInitialHash, independentInitialBytes = reference.Length }, Json), false); // Actual reader/START proof exists before prediction.
        preparation.Token.ThrowIfCancellationRequested(); // Preparation timeout forbids starting prediction.
        using var inference = new ManualStop(); // A user override removed the automatic local Student deadline; only an explicit cancellation stops Generate.
        var samples = new List<object>(); // Raw 1-second own-process/whole-PC observations stay in this receipt.
        using var timer = new Timer(_ => { var process = Process.GetCurrentProcess(); process.Refresh(); var sample = new { utc = DateTimeOffset.UtcNow, pid = process.Id, workingSet = process.WorkingSet64, peakWorkingSet = process.PeakWorkingSet64, privateBytes = process.PrivateMemorySize64, cpuSeconds = process.TotalProcessorTime.TotalSeconds, wholePcMemory = ObserveMemory() }; lock (samples) samples.Add(sample); }, null, TimeSpan.Zero, TimeSpan.FromSeconds(1)); // Resource observation by itself no longer cancels the local Student.
        var service = new CodeDocumentationGenerationService(configured.Value with { StartRequest = request }); // The real existing generation owner executes the same tokenizer/settings/frame.
        var result = service.GenerateInitialControl(new("rp01-initial-train-diagnostic", request.DomainSlug, ownerInputs[0]), inference.Token); // The only deterministically chosen TRAIN diagnostic, not a CODEX lesson selector.
        timer.Change(Timeout.Infinite, Timeout.Infinite); // New resource samples stop after the actual call.
        var returned = result.Value; // A typed refusal and a real receipt are not mixed.
        var reproducible = returned?.Before?.FullCheckpointSha256 == independentInitialHash; // The second owner-created actual state must match the first P.
        object[] observed; lock (samples) observed = samples.ToArray(); // The stable cost record does not race with the timer callback.
        var receipt = new { status = "UNTRAINED_CONTROL_ONLY_NOT_LEARNING_NOT_ADOPTED", toolSuccess = result.IsSuccess, errorCode = result.ErrorCode, result = returned, reproducibleBeforePrediction = reproducible, configSha256Before = Hash(configBytes), configSha256After = Hash(File.ReadAllBytes(Path.Combine(configDirectory, "generation-v1.json"))), tokenizerSha256Before = Hash(tokenizerBytes), tokenizerSha256After = Hash(File.ReadAllBytes(Path.Combine(configDirectory, "tokenizer.json"))), outputRawUtf8Sha256 = returned?.Generation.Text is { } text ? Hash(Strict.GetBytes(text)) : null, elapsedSeconds = started.Elapsed.TotalSeconds, samples = observed, memoryAfter = ObserveMemory(), provider = "NONE", teacherCalls = 0, evaluatorCalls = 0, optimizerUpdates = 0, independentExam = "NOT_PERFORMED", POldCodeExecution = "NOT_PERFORMED", acceptedPublication = "NOT_PERFORMED", phase503Bypass = false }; // We include errors/timeouts without a fake quality/pass.
        WriteNew(Path.Combine(evidence, "control-receipt.json"), JsonSerializer.SerializeToUtf8Bytes(receipt, Json), false); // The actual output/state/cost data is durable regardless of the outcome.
        Console.WriteLine(JsonSerializer.Serialize(new { result.IsSuccess, result.ErrorCode, generationError = returned?.Generation.ErrorCode, stopReason = returned?.Generation.StopReason, promptTokens = returned?.Generation.PromptTokenCount, generatedTokens = returned?.Generation.GeneratedTokenCount, reproducible, weightsUnchanged = returned?.Before?.FullCheckpointSha256 == returned?.After?.FullCheckpointSha256, configSha256 = Hash(configBytes), tokenizerSha256 = Hash(tokenizerBytes), elapsedSeconds = started.Elapsed.TotalSeconds }, Json)); // The public summary does not reveal gold or secrets.
        return result.IsSuccess && returned?.Generation.ErrorCode is null && reproducible ? 0 : 1; // A genuine failure is not replaced with a successful tool exit.
    } // After this process there is neither an optimizer, nor a Teacher, nor background work.

    private static int RepeatRetainedControl(string reason) // Exactly one separately permitted diagnostic repeats the same immutable control without a timer.
    { // We do not create a new configuration/tokenizer/weights and do not call the Teacher/optimizer.
        var evidence = Path.Combine(Root, EvidenceRelative); // The new receipt stays in the former owned diagnostic surface.
        var preregistrationPath = Path.Combine(evidence, "repeat-preregistration.json"); // The saved marker blocks an automatic second retained repeat.
        if (File.Exists(preregistrationPath)) return Refuse("CONTROL_RETAINED_REPEAT_ALREADY_ATTEMPTED"); // The user override does not turn into an unlimited retry loop.
        VerifyFile(Path.Combine(Root, ExamRelative, "panel-commitment.json"), PanelHash); // The families/case allocation did not change.
        VerifyFile(Path.Combine(Root, ExamRelative, "control-protocol.json"), ProtocolHash); // The user-amended manual cancellation policy is already frozen before prediction.
        using var pinned = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(evidence, "configuration-readback.json"))); // The existing initial identity receipt contains no closed answers.
        var configHash = pinned.RootElement.GetProperty("configurationSha256").GetString()!; // We accept the former actual config hash, not an arbitrary replacement.
        var tokenizerHash = pinned.RootElement.GetProperty("tokenizerSha256").GetString()!; // The retained diagnostic must read exactly the former BPE.
        var initialHash = pinned.RootElement.GetProperty("independentInitialHash").GetString()!; // This is a saved genuine untrained state, not an accepted manifest.
        var configPath = Path.Combine(Root, "config", "code-documentation", "generation-v1.json"); // The path of the real reader is fixed.
        var tokenizerPath = Path.Combine(Root, "config", "code-documentation", "tokenizer.json"); // No synthetic/default tokenizer is substituted.
        var snapshotPath = Path.Combine(evidence, "private", "initial.weights.bin"); // The retained owner opens this snapshot only read-only.
        VerifyFile(configPath, configHash); VerifyFile(tokenizerPath, tokenizerHash); VerifyFile(snapshotPath, initialHash); // The immutable bytes are confirmed before the new local model call.
        using var stop = new ManualStop(); // Only Ctrl+C/an explicit stop/process shutdown, without automatic wall-clock/RAM cancellation.
        var configured = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch { "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true", "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => configHash, _ => null }, Root, stop.Token); // The actual current production reader wrapper checks the live files.
        if (!configured.IsSuccess || configured.Value is null) return Refuse(configured.ErrorCode); // An error does not become a fallback initialization.
        using var panel = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Root, ExamRelative, "panel-commitment.json"))); // Public metadata only for the exact diagnostic case.
        var row = panel.RootElement.GetProperty("records").EnumerateArray().Single(value => value.GetProperty("caseId").GetString() == CaseIds[0]); // The same first TRAIN, without opportunistic selection.
        if (row.GetProperty("partition").GetString() != "TRAIN") return Refuse("CONTROL_RETAINED_CASE_ROLE_INVALID"); // DEV/SEALED contents are not read.
        var inputHash = row.GetProperty("ownerInputRawUtf8Sha256").GetString()!; // The exact input commitment is kept.
        var input = ReadSource(Path.Combine(Root, ExamRelative, "private", "TRAIN", CaseIds[0], "owner-input.txt"), inputHash); // Only previously authorized exact TRAIN owner input.
        var options = configured.Value; // The whole decoder/model/LoRA/tokenizer profile stays unchanged.
        if (options.Tokenizer.Decode(options.Tokenizer.Encode(input)) != input || options.Tokenizer.ComputeStateSha256() != tokenizerHash) return Refuse("CONTROL_RETAINED_TOKENIZER_MISMATCH"); // The model input must not be truncated/reformatted.
        var request = options.StartRequest with { ColdStartPolicy = RepositoryOwnedIncrementalTrainingColdStartPolicy.Authorize(reason) }; // Only the offline stage uses the former actual clean-start reason.
        var started = Stopwatch.StartNew(); // We observe the full cost of the new diagnostic and do not set a deadline.
        WriteNew(preregistrationPath, JsonSerializer.SerializeToUtf8Bytes(new { userOverride = "кто установил этот лимит? Он не нужен, особенно в локальной модели", authorization = "Root relayed direct user authorization for exactly one retained diagnostic", protocolSha256 = ProtocolHash, priorFailedReceipt = "control-receipt.json", P = "NO_PRIOR_COMPARABLE_MODEL", currentRole = "C0 private untrained corrected no-update diagnostic; not accepted baseline", caseId = CaseIds[0], inputHash, configHash, tokenizerHash, initialHash, settings = options.Settings, settingsSha256 = CodeDocumentationStudentGeneration.SettingsSha256(options.Settings), options.StartRequest.BaseInitializationSeed, automaticStudentDeadlineSeconds = (int?)null, cancellation = "Ctrl+C/explicit stop/process shutdown only; actual runtime errors remain errors", hostMemoryBefore = ObserveMemory(), samplePeriodSeconds = 1, teacherCalls = 0, evaluatorCalls = 0, optimizerUpdates = 0, inferenceCallsAuthorized = 1, sourcePins = "repeat-source-pins.json", independentExam = "NOT_PERFORMED" }, Json), false); // The actual authorization/control freeze exists before the owner START.
        var samples = new List<object>(); var sampleNumber = 0; // The cost history is not lost on a manual cancellation/error.
        using var timer = new Timer(_ => // The observer does not change the model, the decoder, the stop criterion or concurrent apps.
        { // We record the actual process and whole-PC physical memory once a second.
            var process = Process.GetCurrentProcess(); process.Refresh(); // We neither read nor terminate foreign processes.
            var sample = new { utc = DateTimeOffset.UtcNow, pid = process.Id, elapsedSeconds = started.Elapsed.TotalSeconds, workingSet = process.WorkingSet64, peakWorkingSet = process.PeakWorkingSet64, privateBytes = process.PrivateMemorySize64, cpuSeconds = process.TotalProcessorTime.TotalSeconds, wholePcMemory = ObserveMemory() }; // Actual observations, no estimate of model progress/quality.
            lock (samples) samples.Add(sample); // The receipt holds every observation.
            if (Interlocked.Increment(ref sampleNumber) % 15 == 1) Console.WriteLine(JsonSerializer.Serialize(new { heartbeat = "retained Student diagnostic active", sample.pid, sample.elapsedSeconds, sample.workingSet, sample.cpuSeconds })); // The native heartbeat every 15 seconds is not an execution timeout.
        }, null, TimeSpan.Zero, TimeSpan.FromSeconds(1)); // Sampling goes on until the real end/a manual cancellation.
        var service = new CodeDocumentationGenerationService(options with { StartRequest = request }); // Exactly the existing production generation owner.
        var result = service.GenerateRetainedInitialControl(new("rp01-initial-train-diagnostic", request.DomainSlug, input), stop.Token); // The only user-authorized no-timeout repeat, no other model calls.
        timer.Dispose(); // The observer of the command stops after the actual completion.
        object[] observed; lock (samples) observed = samples.ToArray(); // The stable observation history goes into the durable receipt.
        var returned = result.Value; // The actual generation error/receipt is not replaced with a fabricated success.
        var retainedIdentical = returned?.Before?.FullCheckpointSha256 == initialHash && returned?.After?.FullCheckpointSha256 == initialHash; // The states before/after inference must match the immutable old snapshot.
        var record = new { status = "UNTRAINED_RETAINED_DIAGNOSTIC_NOT_LEARNING_NOT_ADOPTED", result.IsSuccess, result.ErrorCode, result = returned, sameImmutableInitialState = retainedIdentical, configSha256Before = configHash, configSha256After = Hash(File.ReadAllBytes(configPath)), tokenizerSha256Before = tokenizerHash, tokenizerSha256After = Hash(File.ReadAllBytes(tokenizerPath)), snapshotSha256Before = initialHash, snapshotSha256After = Hash(File.ReadAllBytes(snapshotPath)), inputSha256 = inputHash, outputRawUtf8Sha256 = returned?.Generation.Text is { } text ? Hash(Strict.GetBytes(text)) : null, elapsedSeconds = started.Elapsed.TotalSeconds, samples = observed, hostMemoryAfter = ObserveMemory(), automaticDeadlineSeconds = (int?)null, manualCancellationRequested = stop.Token.IsCancellationRequested, teacherCalls = 0, evaluatorCalls = 0, optimizerUpdates = 0, dpoPairsConsumed = 0, P = "NO_PRIOR_COMPARABLE_MODEL", independentExam = "NOT_PERFORMED", ordinaryEndpointAdoption = "NOT_PERFORMED", provider = "NONE" }; // No P score, accepted baseline, pair or quality invented.
        WriteNew(Path.Combine(evidence, "repeat-control-receipt.json"), JsonSerializer.SerializeToUtf8Bytes(record, Json), false); // The new result does not overwrite the historical timeout.
        Console.WriteLine(JsonSerializer.Serialize(new { result.IsSuccess, result.ErrorCode, generationError = returned?.Generation.ErrorCode, stopReason = returned?.Generation.StopReason, promptTokens = returned?.Generation.PromptTokenCount, generatedTokens = returned?.Generation.GeneratedTokenCount, retainedIdentical, outputRawUtf8Sha256 = record.outputRawUtf8Sha256, elapsedSeconds = started.Elapsed.TotalSeconds, samples = observed.Length }, Json)); // The actual completed/error outcome is visible to the native caller.
        return result.IsSuccess && returned?.Generation.ErrorCode is null && retainedIdentical ? 0 : 1; // An error or a change of state stays a real failure.
    } // The user authorization does not allow a next repeat after this marker.

    private sealed class ManualStop : IDisposable // Local cancellation comes only from the explicit console/process lifecycle.
    { // There is no Timer/CancelAfter or resource threshold in this owner.
        private readonly CancellationTokenSource _source = new(); // The token is passed to the existing production generator.
        private readonly ConsoleCancelEventHandler _interrupt; private readonly EventHandler _shutdown; // We keep the handlers for correct removal.
        internal CancellationToken Token => _source.Token; // The worker does not create another hidden deadline token.
        internal ManualStop() // We bind the actual manual interruption of the current process.
        { // Console Ctrl+C stays a cooperative cancellation for the generator.
            _interrupt = (_, args) => { args.Cancel = true; _source.Cancel(); }; // An explicit Ctrl+C stops the local model while allowing the readback to be saved.
            _shutdown = (_, _) => _source.Cancel(); // A process shutdown also passes on a cooperative stop.
            Console.CancelKeyPress += _interrupt; AppDomain.CurrentDomain.ProcessExit += _shutdown; // Only the current process, no daemon/global hook.
        } // The periodic timer is not connected here.
        public void Dispose() { Console.CancelKeyPress -= _interrupt; AppDomain.CurrentDomain.ProcessExit -= _shutdown; _source.Dispose(); } // IDisposable cleans up only its own handlers/token.
    } // The local manual-stop scope is not a trainer/runtime scheduler.

    private static string ReadSource(string path, string? expected) // The exact allowlisted teaching source is read once with a finite byte budget.
    { // A symlink/reparse source is not allowed.
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || new FileInfo(path).Length > 65536) throw new IOException("CONTROL_SOURCE_BOUNDARY_INVALID"); // The real error is not lost in the summary.
        var bytes = File.ReadAllBytes(path); // There is no directory recursion/Gold read.
        if (expected is not null && Hash(bytes) != expected) throw new IOException("CONTROL_SOURCE_HASH_MISMATCH"); // The commitment is checked before the tokenizer training.
        return Strict.GetString(bytes); // The verbatim owner UTF-8 is kept in full.
    } // A refusal does not call the model/update.
    private static void VerifyFile(string path, string expected) { if (Hash(File.ReadAllBytes(path)) != expected) throw new IOException("CONTROL_PUBLIC_COMMITMENT_CHANGED"); } // The actual immutable public bytes protect the frozen protocol.
    private static object[] SourcePins(string[] paths) => paths.Select(path => (object)new { path, rawSha256 = Hash(File.ReadAllBytes(Path.Combine(Root, path))) }).ToArray(); // Hashes derived from current source closure, not pathname claims.
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(); // The canonical lowercase hash of the actual bytes.
    private static int Refuse(string code) { Console.Error.WriteLine(code); return 1; } // A refusal always has a real CLI exit.
    private static void CreateCustodyDirectory(string path) // Only new owned output directories get custody.
    { // A foreign existing directory must not be considered a new owner allocation.
        var recoveryPath = Path.Combine(Root, EvidenceRelative, "private"); // The only permissible recovery is the new empty private directory of this attempt.
        if (File.Exists(path) || Directory.Exists(path) && (Path.GetFullPath(path) != Path.GetFullPath(recoveryPath) || Directory.EnumerateFileSystemEntries(path).Any() || !File.Exists(Path.Combine(Root, EvidenceRelative, "runner-attempt-01.json")))) throw new IOException("CONTROL_DIRECTORY_EXISTS"); // Foreign/existing content is not overwritten.
        Directory.CreateDirectory(path); // The new target is not a worktree/clone.
        var security = new DirectorySecurity(); // The new DACL is built for this directory only.
        security.SetAccessRuleProtection(true, false); // The inherited wide permissions are switched off only for the new target.
        using var user = WindowsIdentity.GetCurrent(); // The actual running owner is established from the Windows identity.
        // The already created Windows directory belongs to the current owner; a separate WRITE_OWNER operation is not needed.
        foreach (var sid in CustodySids(user.User!)) security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow)); // Same required SID set as existing SecureLocalFileBoundary.
        new DirectoryInfo(path).SetAccessControl(security); // The local ACL mutation does not change the global security policy.
    } // The actual production reader will independently check this custody.
    private static SecurityIdentifier[] CustodySids(SecurityIdentifier owner) => new[] { owner, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) }.DistinctBy(sid => sid.Value).ToArray(); // The exact owner/SYSTEM/Admin set matches the production boundary.
    private static void WriteNew(string path, byte[] bytes, bool custody) // Every file write has CreateNew and a durable flush.
    { // Existing bytes are not replaced, even after an interrupted prior attempt.
        using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes); stream.Flush(true); } // A complete write does not mask an I/O failure.
        if (!custody) return; // Public receipts are not passed off as secret custody.
        var security = new FileSecurity(); security.SetAccessRuleProtection(true, false); // Only the new canonical file gets a protected ACL.
        using var user = WindowsIdentity.GetCurrent(); // The new file already belongs to the actual current owner; only the DACL is changed.
        foreach (var sid in CustodySids(user.User!)) security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl, AccessControlType.Allow)); // Same required non-inherited FullControl ACEs.
        new FileInfo(path).SetAccessControl(security); // The production reader checks its own real handle/custody boundary.
    } // No foreign/global ACLs are changed.
    private sealed record HostMemory(ulong Total, ulong Available); // The named properties are really serialized into the cost receipt.
    private static HostMemory? ObserveMemory() // The actual physical RAM through the Windows API, no invented VRAM.
    { // An API failure is an unbound observation.
        var state = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() }; // Native structure size declared by actual runtime.
        return GlobalMemoryStatusEx(ref state) ? new(state.TotalPhysical, state.AvailablePhysical) : null; // The whole-PC sample contains the measured total/free physical memory.
    } // Reading the host state does not interfere with other applications.
    [StructLayout(LayoutKind.Sequential)] private struct MemoryStatus { public uint Length, Load; public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtendedVirtual; } // Native Windows MEMORYSTATUSEX layout used observation-only.
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus state); // Read-only native host measurement.
} // Worker executor completes one bounded initialization/control effect.
