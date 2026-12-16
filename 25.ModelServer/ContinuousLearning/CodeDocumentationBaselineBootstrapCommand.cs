// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
using AgentInfrastructure.Logical; // Use the existing nonfatal exception classifier for safe refusal.
using ContinuousLearning; // Read the existing repository-owned manifest and DPO admission contracts.
using TrainableRouter.Training; // Reuse the START and checkpoint publication owners.

namespace ModelServer; // The command remains an internal part of the ModelServer executable.

internal sealed record CodeDocumentationBaselineBootstrapResult( // Return the narrow result of the separate offline bootstrap stage.
    string Status, string Message, string? ErrorCode = null, // Give the operator the status and an explanation of the exact refusal reason.
    CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence? Publication = null) // Preserve publication evidence only when the owner returned it after writing.
{ // Exit codes apply to the separate bootstrap command.
    internal int ExitCode => Status is "INITIAL_BASELINE_CREATED" or "ALREADY_PRESENT" ? 0 : // A successful initial baseline or an already existing model ends the process without error.
        Status == "RECONCILIATION_REQUIRED" ? 2 : 1; // An uncertain publication outcome requires reconciliation; other refusals return code 1.
} // End the result envelope without creating an additional runner.

// The separate offline composition preserves the existing prohibition on hidden cold start in the generation host and DPO coordinator.
internal static class CodeDocumentationBaselineBootstrapCommand // The internal entry does not become HTTP authority over the model or training.
{ // All bootstrap checks live in one offline composition.
    internal const string CommandArgument = "--code-documentation-bootstrap-parent"; // Recognize only the separate explicit initial publication command.
    internal const string EnabledEnvironmentName = "XIIGEN_CODE_DOCUMENTATION_BASELINE_BOOTSTRAP_ENABLED"; // The new startup opt-in independently authorizes this specific stage.
    internal const string DatasetVersionArgument = "--dataset-version"; // The operator selects a saved dataset version without an arbitrary path.
    internal const string DatasetHashArgument = "--dataset-manifest-sha256"; // The operator pins the exact current identity of the DPO manifest.

    internal static bool IsRequested(string[] args) // Detect bootstrap intent before normal server startup.
        => args.Any(argument => argument == CommandArgument || // The explicit switch directs control to the bootstrap parser.
            argument.StartsWith(CommandArgument + "=", StringComparison.Ordinal)); // An unsupported attached argument also reaches the parser and is refused.

    // The production entry pins the canonical root and process-owned startup inputs.
    internal static CodeDocumentationBaselineBootstrapResult Run(CancellationToken token, string[] args) // The only production entry takes the root and environment from the ModelServer process.
        => RunCore(args, Environment.GetEnvironmentVariable, // Capture startup only in the existing offline path.
            Program.RepositoryOwnedTrainingTrustedRepositoryRoot, token); // The canonical root comes from trusted server configuration.

    // The separate internal synthetic fixture does not add a public CLI root override.
    internal static CodeDocumentationBaselineBootstrapResult RunSyntheticFixtureForTesting( // The isolated fixture receives its own synthetic root without a production CLI override.
        string[] args, Func<string, string?> readEnvironment, string syntheticRepositoryRoot, // The synthetic entry preserves the same arguments and startup checks.
        CancellationToken token = default) // The fixture can supply cancellation before the checkpoint is written.
        => RunCore(args, readEnvironment, syntheticRepositoryRoot, token); // The fixture uses exactly the same bootstrap algorithm.

    private static CodeDocumentationBaselineBootstrapResult RunCore(string[] args, // Combine authorization, reading, and publication in one bounded command.
        Func<string, string?> readEnvironment, string root, CancellationToken token) // The startup reader and root are supplied only by existing internal entries.
    { // Track an uncertain write outcome separately from refusal before publication.
        var publicationAttempted = false; // Before publication is called, refusal does not yet require reconciling written bytes.
        CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence? publication = null; // Preserve the actual evidence of the last publication attempt.
        try // Nonfatal errors and cancellation have separate safe responses.
        { // Execute bootstrap only inside this protected envelope.
            // Parse the entire operator intent before reaching artifact/custody/model owners.
            if (!TryParse(args, out var version, out var expectedManifestHash)) // Check the complete, unique command before reading configuration and the model.
                return Refused("BOOTSTRAP_ARGUMENTS_INVALID", "Первичная публикация отклонена: нужны точные уникальные параметры команды, версии DPO и SHA manifest."); // Refuse incomplete or unknown operator intent without artifact effects.
            var names = new[] { EnabledEnvironmentName, Program.RepositoryOwnedTrainingEnabledEnvironmentName, // The startup inputs include the new stage switch and the existing training route permission.
                Program.RepositoryOwnedTrainingAllowColdStartEnvironmentName, Program.RepositoryOwnedTrainingColdStartReasonEnvironmentName, // Separately capture the cold-start switch and its human-readable reason.
                Program.RepositoryOwnedTrainingProvenanceRefsEnvironmentName, Program.RepositoryOwnedTrainingRepositoryRootEnvironmentName, // Capture provenance and the optional asserted root before reaching any model owners.
                CodeDocumentationGenerationConfiguration.EnabledEnvironmentName, CodeDocumentationGenerationConfiguration.HashEnvironmentName }; // Capture the existing generation opt-in and exact configuration hash.
            var startup = names.ToDictionary(name => name, readEnvironment, StringComparer.Ordinal); // Read each startup value once so authority does not change between gates.
            if (!IsTrue(startup[EnabledEnvironmentName]) || !IsTrue(startup[Program.RepositoryOwnedTrainingEnabledEnvironmentName]) || // All permissions must be explicit true values, not merely present strings.
                !IsTrue(startup[Program.RepositoryOwnedTrainingAllowColdStartEnvironmentName])) // A fresh baseline is not created without separate cold-start permission.
                return Refused("BOOTSTRAP_STAGE_NOT_AUTHORIZED", "Первичная публикация не разрешена оператором для этой отдельной стадии."); // An unauthorized stage returns refusal before reading configuration or custody.
            var reason = startup[Program.RepositoryOwnedTrainingColdStartReasonEnvironmentName]; // Take the exact human-readable reason from the already captured startup.
            var rawRefs = startup[Program.RepositoryOwnedTrainingProvenanceRefsEnvironmentName]; // Take the original provenance refs without silently correcting the text.
            var refs = rawRefs?.Split(';') ?? []; // Split refs only on the established server separator.
            if (!BoundedText(reason) || refs.Length is < 1 or > 32 || refs.Any(reference => !BoundedText(reference)) || // Check the length, content, and bounded number of evidence refs.
                refs.Distinct(StringComparer.Ordinal).Count() != refs.Length) // A repeated ref is not presented as separate provenance.
                return Refused("BOOTSTRAP_STARTUP_INVALID", "Первичная публикация отклонена: отсутствуют точная причина холодного старта или допустимые provenance refs."); // An invalid reason or refs close the stage before the model.
            var assertedRoot = startup[Program.RepositoryOwnedTrainingRepositoryRootEnvironmentName]; // The optional root asserts only the already pinned repository identity.
            if (assertedRoot is not null && !SamePath(assertedRoot, root)) // A different asserted root does not redirect bootstrap to other files.
                return Refused("BOOTSTRAP_ROOT_INVALID", "Первичная публикация отклонена: startup root не совпадает с закреплённым репозиторием."); // Refusal reports the exact startup root mismatch.
            token.ThrowIfCancellationRequested(); // Cancellation before configuration prevents further effects.

            // Configuration remains strict and denied; only the separately authorized offline stage copies the cold-start policy.
            var configured = CodeDocumentationGenerationConfiguration.Resolve(name => startup.GetValueOrDefault(name), root, token); // Reuse the strict generation configuration owner with the existing denied cold-start request.
            if (configured.Options is null) // A profile or tokenizer that failed validation is not replaced with a default model.
                return Refused(configured.ErrorCode!, "Первичная публикация отклонена: generation profile или tokenizer не прошли существующую проверку."); // Return the exact error from the existing configuration owner.
            var deniedRequest = configured.Options.StartRequest; // Preserve the denied request for an independent fresh readback after publication.
            var address = RepositoryOwnedTrainingArtifactLayout.CreateDpoDatasetAddress(root, // The owner builds the canonical DPO address from the validated model and selected version.
                deniedRequest.DomainSlug, deniedRequest.DesignPatternSlug, version!); // Domain and design pattern never come from an unrestricted CLI path.
            if (!address.IsSuccess || address.Value is null) // An invalid canonical address stops bootstrap before DPO is read.
                return Refused(address.ErrorCode!, "Первичная публикация отклонена: адрес сохранённого DPO недопустим."); // The operator receives the refusal reason from the existing layout owner.
            var identity = RepositoryOwnedDpoDatasetManifestSealer.OpenManifestIdentityOnly(address.Value); // Open the current saved manifest identity through the existing DPO owner.
            if (!identity.IsSuccess || identity.Value is null || identity.Value.Manifest.ManifestSha256 != expectedManifestHash) // Do not accept a stale manifest hash or one different from the operator's selection.
                return Refused(ErrorOr(identity.ErrorCode, "BOOTSTRAP_DPO_IDENTITY_MISMATCH"), "Первичная публикация отклонена: текущий DPO manifest не совпадает с выбранным оператором."); // Return the exact read error or identity mismatch, even when the owner code is empty.
            var dataset = RepositoryOwnedDpoDatasetManifestSealer.OpenSealedTrainingEligible(address.Value, identity.Value.RequestIdentity); // Opening the full saved DPO rechecks bytes and persisted governance admission.
            if (!dataset.IsSuccess || dataset.Value is null || dataset.Value.Manifest.ManifestSha256 != expectedManifestHash) // Sealed identity does not replace validation of actual pair files and material admission.
                return Refused(ErrorOr(dataset.ErrorCode, "BOOTSTRAP_DPO_IDENTITY_MISMATCH"), "Первичная публикация отклонена: полные DPO bytes или сохранённое разрешение на материал не прошли проверку."); // Corrupt or unadmitted DPO bytes stop the stage without a checkpoint.
            token.ThrowIfCancellationRequested(); // Cancellation after DPO validation preserves the boundary before the model.
            var request = deniedRequest with { ColdStartPolicy = RepositoryOwnedIncrementalTrainingColdStartPolicy.Authorize(reason!) }; // Only the authorized offline stage copies the strict request with the exact cold-start reason.
            token.ThrowIfCancellationRequested(); // The final cancellation check precedes the publication call.
            var dpoIdentity = new RepositoryOwnedDpoDatasetManifestIdentity(address.Value.ManifestRelativePath, dataset.Value.Manifest.ManifestSha256); // The initial baseline preserves the genuine DPO identity as provenance without an optimizer update.
            var published = CodeDocumentationRepositoryOwnedModelCheckpointPublicationService.PublishInitialBaseline(request, // The initial publication owner creates the fresh model itself and does not receive a caller Model.
                dpoIdentity, DateTimeOffset.UtcNow, Array.AsReadOnly(refs), token); // Pass the exact saved DPO identity, UTC time, and captured refs to the existing transaction.
            if (!published.IsSuccess || published.Value is null) // The owner confirms that refusal occurred before entering the checkpoint sealer.
                return Refused(ErrorOr(published.ErrorCode, "BOOTSTRAP_UNAVAILABLE"), "Первичная публикация отклонена владельцем START/publication до записи checkpoint."); // An early refusal is not called an unknown write and does not trigger fallback.
            if (published.Value is CodeDocumentationInitialBaselinePublicationOutcome.AlreadyPresent) // The START owner has already found a compatible saved model.
                return new("ALREADY_PRESENT", "Сохранённая совместимая модель уже существует. Первичная публикация не выполнена; новый шаг не создан."); // The command does not create a precheck Model or call a second initial START.
            if (published.Value is CodeDocumentationInitialBaselinePublicationOutcome.ReconciliationRequired uncertain) // The owner reported an error after a possible checkpoint write.
                return Reconcile(uncertain.ErrorCode, null); // Do not retry publication when the disk outcome is unknown.
            if (published.Value is not CodeDocumentationInitialBaselinePublicationOutcome.Created created) // An unknown result type does not become a successful baseline.
                return Refused("BOOTSTRAP_PUBLICATION_OUTCOME_INVALID", "Первичная публикация отклонена: неизвестный результат владельца."); // Fail closed without a Model or string-based caller authority.
            publicationAttempted = true; // Written/reopened evidence requires reconciliation on any subsequent readback failure.
            publication = created.Publication; // Preserve only the actual evidence of the already created checkpoint.
            var fresh = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(deniedRequest, token); // A fresh START with cold start denied must open only saved state.
            var manifest = fresh.Value?.ParentManifest; // Check the manifest from the actual disk reopen, not just the returned publication label.
            if (!fresh.IsSuccess || manifest is null || manifest.Step != 1 || manifest.ParentCheckpoint is not null || // The baseline must be exactly parentless Step 1 and load successfully through denied START.
                manifest.Schema != RepositoryOwnedModelCheckpointManifestSealer.InitialBaselineSchema || // The new sealed initial schema distinguishes provenance from applied history.
                manifest.DpoApplication != RepositoryOwnedModelCheckpointDpoApplication.InitialBaselineNoUpdate || // The typed role must be confirmed after parser/hash/weights validation.
                manifest.ManifestSha256 != publication.ManifestSha256 || manifest.WeightsSha256 != publication.WeightsSha256 || // The fresh manifest and weights must have exactly the identity of the published state.
                manifest.WeightsByteLength != publication.WeightsByteLength || manifest.DpoDatasetManifest != dpoIdentity || // Check the actual weights length and provenance of the selected DPO.
                manifest.RuntimeCompatibility != deniedRequest.RuntimeCompatibility || manifest.Domain != deniedRequest.DomainSlug || // The runtime fingerprint and domain must match the strict generation request.
                manifest.DesignPattern != deniedRequest.DesignPatternSlug || manifest.ModelId != deniedRequest.ModelIdSlug || // The design pattern and model must belong to the original canonical branch.
                manifest.Version != deniedRequest.ModelVersion || manifest.ColdStartReason != reason || // The version and exact reason must remain the same after reading from disk.
                fresh.Value!.ColdStartReason is not null) // A fresh denied load must not report a new cold-start transition.
                return Reconcile(ErrorOr(fresh.ErrorCode, "BOOTSTRAP_DENIED_RELOAD_MISMATCH"), publication); // Any readback mismatch requires disk reconciliation without another checkpoint.
            return new("INITIAL_BASELINE_CREATED", "Сохранено необученное начальное состояние, шаг 1. Свежий START с запретом cold start загрузил те же repository-owned bytes. DPO-пары не использованы для обновления весов; качество обучения не измерялось.", Publication: publication); // Success describes only saving the untrained state and reloading it.
        } // End the safe, successful bootstrap composition.
        catch (OperationCanceledException) when (token.IsCancellationRequested) // Handle only cancellation of the currently supplied token.
        { // Cancellation must not trigger repeated publication.
            return publicationAttempted ? Reconcile("BOOTSTRAP_CANCELLED", publication) : // After a publication attempt, cancellation remains an uncertain disk outcome.
                Refused("BOOTSTRAP_CANCELLED", "Первичная публикация отменена до записи checkpoint."); // Before publication, cancellation means refusal before a checkpoint write.
        } // End the cancellation envelope of the separate stage.
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception)) // Nonfatal errors from configuration, custody, and model owners return a safe status.
        { // Do not allow the error to lead to fallback or continued training.
            return publicationAttempted ? Reconcile("BOOTSTRAP_UNAVAILABLE", publication) : // After publication, an exception requires reconciliation of the current state.
                Refused("BOOTSTRAP_UNAVAILABLE", "Первичная публикация отклонена: конфигурация или repository-owned материалы недоступны."); // Before publication, unavailability remains an ordinary refusal.
        } // End nonfatal exception handling.
    } // Close the algorithm of the separate bootstrap entry.

    private static bool TryParse(string[] args, out string? version, out string? hash) // The parser accepts exactly the command switch, dataset version, and SHA256.
    { // Unsupported parameters do not reach the filesystem owner.
        version = hash = null; // Do not use leftover values from an incomplete command.
        var seen = new HashSet<string>(StringComparer.Ordinal); // Each operator switch must occur exactly once.
        for (var index = 0; index < args.Length; index++) // Parse arguments sequentially, preserving value boundaries.
        { // A value is bound only to the immediately preceding allowed switch.
            var argument = args[index]; // Take the next command switch without trimming or correction.
            if (!seen.Add(argument)) return false; // A repeated argument closes bootstrap before any artifact read.
            if (argument == CommandArgument) continue; // The command flag has no value of its own.
            if (argument is not (DatasetVersionArgument or DatasetHashArgument) || ++index == args.Length) return false; // An unknown switch or missing value causes parser refusal.
            if (argument == DatasetVersionArgument) version = args[index]; else hash = args[index]; // Bind the selected version or SHA to its exact switch.
        } // Finish parsing the next switch/value pair.
        return seen.Contains(CommandArgument) && !string.IsNullOrEmpty(version) && // The command and a nonempty dataset version are required for admission.
            version.Length <= 128 && version.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' or '.') && // Restrict the version to a safe alphabet and length before the canonical layout owner.
            hash is { Length: 64 } && hash.All(c => c is >= 'a' and <= 'f' or >= '0' and <= '9'); // The SHA must be exactly 64 lowercase hex characters, without hidden normalization.
    } // End the strict operator-intent parser.
    private static bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase); // Startup opt-in is accepted only as exact true without a whitespace fallback.
    private static string ErrorOr(string? code, string fallback) => string.IsNullOrEmpty(code) ? fallback : code; // An empty owner error code is replaced with a stable refusal reason.
    private static bool BoundedText(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 512 && // The human-readable reason or ref must be nonempty and bounded in length.
        value == value.Trim() && !value.Any(char.IsControl); // Control characters and surrounding whitespace are not silently corrected.
    private static bool SamePath(string left, string right) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)), // Compare normalized absolute paths without redirecting the canonical root.
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal); // Windows path identity uses the existing case-insensitive comparison.
    private static CodeDocumentationBaselineBootstrapResult Refused(string code, string message) => new("REFUSED", message, code); // Refusals before publication give the operator a stable result type.
    private static CodeDocumentationBaselineBootstrapResult Reconcile(string code, CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence? publication) // The separate reconciliation envelope carries only evidence actually received.
        => new("RECONCILIATION_REQUIRED", "Публикация была вызвана; итоговый checkpoint требует сверки с диском. Не повторяйте запись и не создавайте следующий шаг.", code, publication); // The operator must reconcile the unknown disk outcome, not create a new step.
} // Close the offline bootstrap, which starts neither a host nor a trainer.
