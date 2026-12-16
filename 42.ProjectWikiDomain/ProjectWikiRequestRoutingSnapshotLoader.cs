// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// The loader of the saved snapshot of the trained state of the Wiki request router.
///
/// Why it is needed, in human terms. The injection point of the admitting route selection unit in
/// the composition already existed, but there was nothing to fill it with: the repository had no product
/// owner of the saved state, and only a test put the unit in by hand.
/// This file is the named product owner: it reads the snapshot from the file named
/// by the composition setting through the REAL read entry of the domain
/// (<see cref="ProjectWikiRequestRoutingTrainableModel.FromSnapshot"/>) and builds a real
/// <see cref="ProjectWikiRequestRoutingUnit"/>.
///
/// Which two file forms it reads. A raw snapshot that lies directly at the root of the file, and the envelope
/// of this same domain's publisher, which has the marks <c>kind</c> and <c>unit_id</c> at the root, while
/// the snapshot itself lies inside the run result under the name <c>modelSnapshot</c>. The envelope
/// is recognised by the PRESENCE of the root mark <c>kind</c>; a raw snapshot has no field with this name
/// under any naming policy. An explicitly marked but damaged envelope gets its own refusal and does NOT
/// fall back to the raw path, otherwise the refusal reason would become unclear. From there both forms go
/// through one and the same typed parsing, the same checks and the same read entry of the domain.
///
/// What it deliberately does NOT do. It does not train, does not assemble a snapshot with the default
/// builder, does not invent weights and does not weaken the held-out evaluation gate: the snapshot that was
/// read brings its own gate evidence, and admission is still decided by the route selection
/// contract itself. An absent setting is NOT an error: then the injection point
/// stays empty and the ordinary entry of the composition behaves byte for byte as before.
/// </summary>
public static class ProjectWikiRequestRoutingSnapshotLoader
{
    // The name of the composition setting that names the file with the trained state snapshot.
    // The setting is read in the same way in which the host reads the other environment settings,
    // so no new configuration channel is invented here.
    public const string SnapshotPathSettingName = "PROJECT_WIKI_REQUEST_ROUTING_SNAPSHOT_PATH";

    // Refusal: the caller did not pass the way of reading the composition settings.
    public const string SettingReaderRequiredCode = "PROJECT_WIKI_REQUEST_ROUTING_SETTING_READER_REQUIRED";

    // Refusal: the snapshot path is empty although reading the snapshot was requested by a direct call.
    public const string SnapshotPathRequiredCode = "PROJECT_WIKI_REQUEST_ROUTING_SNAPSHOT_PATH_REQUIRED";

    // Refusal: the setting names a file that is not on disk. A silent "as if not
    // configured" is forbidden here: a configured but missing snapshot is a defect
    // of the composition, not the former behaviour.
    public const string SnapshotFileMissingCode = "PROJECT_WIKI_REQUEST_ROUTING_SNAPSHOT_FILE_MISSING";

    // Refusal: the file exists but could not be read (permissions, file in use, input/output).
    public const string SnapshotReadFailedCode = "PROJECT_WIKI_REQUEST_ROUTING_SNAPSHOT_READ_FAILED";

    // Refusal: the file was read, but its contents are not a usable snapshot of this router.
    public const string SnapshotInvalidCode = "PROJECT_WIKI_REQUEST_ROUTING_SNAPSHOT_INVALID";

    // The name of the root mark field by whose PRESENCE the publisher envelope is recognised. A raw
    // snapshot has no field with this name under any naming policy, so this mark cannot mistake a raw
    // snapshot for an envelope.
    private const string EnvelopeKindPropertyName = "kind";

    // The expected value of the envelope mark: exactly the one that this same domain's publisher writes.
    private const string EnvelopePolicyStateKind = "project_wiki_request_routing_policy_state";

    // The name of the envelope's root field with the identifying name of the unit whose state lies inside.
    private const string EnvelopeUnitIdPropertyName = "unit_id";

    // The name of the envelope's root field with the training run result inside which the snapshot lies.
    private const string EnvelopeTrainingResultPropertyName = "training_result";

    // The name of the field with the trained state snapshot inside the run result. The publisher writes
    // nested names in lower camel case, because it serializes with the web settings.
    private const string EnvelopeModelSnapshotPropertyName = "modelSnapshot";

    // The snapshot is parsed without sensitivity to the case of field names, so that reading does not
    // depend on exactly which naming policy the publisher wrote the snapshot with.
    private static readonly JsonSerializerOptions SnapshotJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Reads the snapshot from the named file and restores the trained routing model
    /// from it through the real read entry of the domain.
    /// </summary>
    public static OperationResult<ProjectWikiRequestRoutingTrainableModel> LoadModel(string snapshotPath)
    {
        // An empty path is unusable input: the place of the snapshot must not be invented on the caller's behalf.
        if (string.IsNullOrWhiteSpace(snapshotPath))
        {
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot path is required.",
                SnapshotPathRequiredCode);
        }

        // The file contents are read once; the read result is declared before the guard so that
        // the guard covers the file system call itself.
        string snapshotText;
        try
        {
            // The named file may not exist at all: this is a separate named refusal reason,
            // not grounds for behaving as with an absent setting.
            if (!File.Exists(snapshotPath))
            {
                return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                    "Project wiki request routing snapshot file does not exist.",
                    SnapshotFileMissingCode);
            }

            // Reading the snapshot text in the same way that is adopted in this domain for reading files.
            snapshotText = File.ReadAllText(snapshotPath);
        }
        catch (Exception exception) when (IsNonFatalLoadException(exception))
        {
            // A non-fatal input/output trouble is not let out as an exception: the caller
            // gets a refusal envelope with its own readable reason code.
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot file could not be read.",
                SnapshotReadFailedCode);
        }

        // An empty file is not a usable snapshot: there is nothing to parse.
        if (string.IsNullOrWhiteSpace(snapshotText))
        {
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot file is empty.",
                SnapshotInvalidCode);
        }

        // The text that is parsed below as a trained state snapshot. By default this is the whole
        // file that was read: this is exactly how the former raw path behaves, and this behaviour is preserved.
        var snapshotStateText = snapshotText;

        // The document is parsed separately from the typed snapshot for the sake of one question: whether
        // the snapshot lies inside the publisher envelope. The document is released at once, so it is taken into
        // a using wrapper; the extracted node text outlives it, because it is a new string.
        try
        {
            using var snapshotDocument = JsonDocument.Parse(snapshotText);

            // The root of the publisher's envelope is always an object. If the root is not an object, the question of
            // an envelope does not arise at all, and the former path works on without a single change.
            if (snapshotDocument.RootElement.ValueKind == JsonValueKind.Object
                && TryFindPropertyIgnoreCase(
                    snapshotDocument.RootElement,
                    EnvelopeKindPropertyName,
                    out var envelopeKind))
            {
                // An explicitly marked envelope with a corrupted mark value is an envelope refusal and NOT
                // grounds for falling back to the raw path: otherwise the refusal reason would become unclear.
                if (envelopeKind.ValueKind != JsonValueKind.String
                    || !StringComparer.Ordinal.Equals(envelopeKind.GetString(), EnvelopePolicyStateKind))
                {
                    return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                        "Project wiki request routing snapshot envelope declares an unexpected kind.",
                        SnapshotInvalidCode);
                }

                // The identifying name of the unit must be exactly the one whose trained state this
                // loader can read: a foreign envelope must not be quietly picked up.
                if (!TryFindPropertyIgnoreCase(
                        snapshotDocument.RootElement,
                        EnvelopeUnitIdPropertyName,
                        out var envelopeUnitId)
                    || envelopeUnitId.ValueKind != JsonValueKind.String
                    || !StringComparer.Ordinal.Equals(
                        envelopeUnitId.GetString(),
                        ProjectWikiRequestRouterUnit.UnitId))
                {
                    return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                        "Project wiki request routing snapshot envelope names a different unit.",
                        SnapshotInvalidCode);
                }

                // The training run result inside the envelope: without it there is nowhere to extract the snapshot from.
                if (!TryFindPropertyIgnoreCase(
                        snapshotDocument.RootElement,
                        EnvelopeTrainingResultPropertyName,
                        out var envelopeTrainingResult)
                    || envelopeTrainingResult.ValueKind != JsonValueKind.Object)
                {
                    return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                        "Project wiki request routing snapshot envelope is missing its training result.",
                        SnapshotInvalidCode);
                }

                // The trained state snapshot itself inside the run result.
                if (!TryFindPropertyIgnoreCase(
                        envelopeTrainingResult,
                        EnvelopeModelSnapshotPropertyName,
                        out var envelopeModelSnapshot)
                    || envelopeModelSnapshot.ValueKind != JsonValueKind.Object)
                {
                    return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                        "Project wiki request routing snapshot envelope is missing its model snapshot.",
                        SnapshotInvalidCode);
                }

                // From here on ONLY the extracted node is parsed. There is no fallback to the envelope root from here on
                // any violation: the former checks already receive the text of this node.
                snapshotStateText = envelopeModelSnapshot.GetRawText();
            }
        }
        catch (Exception exception) when (IsNonFatalLoadException(exception))
        {
            // Unusable document text is the same named parsing refusal, with the same text as on
            // the former path, so that the behaviour of the raw path on unusable text stays as it was.
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot file is not a valid snapshot document.",
                SnapshotInvalidCode);
        }

        // The parsed snapshot is declared before the guard for the same reason as the text above.
        ProjectWikiRequestRoutingModelSnapshot? snapshot;
        try
        {
            // Parsing the text into a typed snapshot of the domain: for a raw file this is the whole text, for
            // an envelope, the trained state node extracted above.
            snapshot = JsonSerializer.Deserialize<ProjectWikiRequestRoutingModelSnapshot>(
                snapshotStateText,
                SnapshotJsonOptions);
        }
        catch (Exception exception) when (IsNonFatalLoadException(exception))
        {
            // Unusable text is a named parsing refusal, not an exception let out.
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot file is not a valid snapshot document.",
                SnapshotInvalidCode);
        }

        // Parsing could return a null value for the text "null": this is also an unusable snapshot.
        if (snapshot is null)
        {
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot file is not a valid snapshot document.",
                SnapshotInvalidCode);
        }

        // The mandatory parts of the snapshot are checked BEFORE the model is restored: the restoration
        // accesses them directly, and a null part would turn into an exception.
        if (snapshot.TokenWeights is null || snapshot.Biases is null || snapshot.Labels is null)
        {
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot is missing its trained-state fields.",
                SnapshotInvalidCode);
        }

        // Not a single weight value may be missing: the restoration copies the whole vector.
        if (snapshot.TokenWeights.Values.Any(weights => weights is null))
        {
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot has an empty token weight vector.",
                SnapshotInvalidCode);
        }

        // The model restoration is declared before the guard: this is the only real read entry of
        // the trained state, and its own checks are not substituted here.
        try
        {
            // The real read entry of the domain: the named coordinates and the gate evidence
            // come from the snapshot itself.
            var model = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(snapshot);

            // The restored model is returned to the caller through the project's result envelope.
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Ok(model);
        }
        catch (Exception exception) when (IsNonFatalLoadException(exception))
        {
            // An unusable internal form of the snapshot also becomes a named refusal.
            return OperationResult<ProjectWikiRequestRoutingTrainableModel>.Fail(
                "Project wiki request routing snapshot could not be restored into a trainable model.",
                SnapshotInvalidCode);
        }
    }

    /// <summary>
    /// Reads the snapshot from the named file and builds the real admitting route selection
    /// unit, which the composition passes to the existing link of the assistant assembly.
    /// </summary>
    public static OperationResult<ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>>
        LoadUnit(string snapshotPath)
    {
        // First the model itself is restored: without it the unit is meaningless.
        var model = LoadModel(snapshotPath);

        // The read refusal is carried over as is: neither the reason code nor the text is substituted here.
        if (!model.IsSuccess)
        {
            return model.MapError<
                ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>>();
        }

        // A null model on success is an unusable read result, not grounds for building a unit
        // without trained state.
        if (model.Value is null)
        {
            return OperationResult<
                ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>>.Fail(
                "Project wiki request routing snapshot produced no trainable model.",
                SnapshotInvalidCode);
        }

        // The real unit of the domain with the restored model inside.
        return OperationResult<
            ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>>.Ok(
            new ProjectWikiRequestRoutingUnit(model.Value));
    }

    /// <summary>
    /// Answers the composition whether a saved snapshot is configured and, if so, returns the ready unit.
    ///
    /// A null answer means "the setting is not set": the injection point stays empty and the ordinary
    /// entry of the composition behaves exactly as before this edit. A named but unusable
    /// snapshot is not masked by a null answer: it returns its own refusal.
    /// </summary>
    public static OperationResult<ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?>
        ResolveConfiguredUnit(Func<string, string?> readCompositionSetting)
    {
        // Without a way of reading the settings the composition cannot ask anything: this is unusable input.
        if (readCompositionSetting is null)
        {
            return OperationResult<
                ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?>.Fail(
                "Project wiki request routing composition setting reader is required.",
                SettingReaderRequiredCode);
        }

        // The setting value is declared before the guard: the settings reader is someone else's implementation.
        string? snapshotPath;
        try
        {
            // One question to the composition: whether the trained state snapshot file is named.
            snapshotPath = readCompositionSetting(SnapshotPathSettingName);
        }
        catch (Exception exception) when (IsNonFatalLoadException(exception))
        {
            // A non-fatal exception of the settings reader becomes a named read refusal.
            return OperationResult<
                ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?>.Fail(
                "Project wiki request routing composition setting could not be read.",
                SnapshotReadFailedCode);
        }

        // An unset setting is the legitimate former composition: the injection point stays empty.
        if (string.IsNullOrWhiteSpace(snapshotPath))
        {
            return OperationResult<
                ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?>.Ok(null);
        }

        // The setting is set: from here on the ordinary read of the named file works.
        var unit = LoadUnit(snapshotPath);

        // The read refusal is carried over as is, without being turned into "not configured".
        if (!unit.IsSuccess)
        {
            return unit.MapError<
                ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?>();
        }

        // The ready unit is given to the composition for the existing link of the assistant assembly.
        return OperationResult<
            ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?>.Ok(unit.Value);
    }

    // Lookup of an object property by name IGNORING case. The regular property lookup of a document
    // element compares names exactly, so it must not be used here: the file declares
    // the snapshot read to be case-insensitive, and the envelope reader must behave the same way
    // and not merely claim it. Enumerating the properties is the only way to compare names with our own
    // comparer.
    private static bool TryFindPropertyIgnoreCase(
        JsonElement objectElement,
        string propertyName,
        out JsonElement value)
    {
        // Iteration over the object's properties in the order in which they are written in the document.
        foreach (var property in objectElement.EnumerateObject())
        {
            // Case-insensitive name comparison with the same culture-independent measure by which the other
            // strings in this file are compared.
            if (StringComparer.OrdinalIgnoreCase.Equals(property.Name, propertyName))
            {
                // The found value is given to the caller, and the iteration stops.
                value = property.Value;
                return true;
            }
        }

        // There is no property with this name in the object; what this means is decided by the caller.
        value = default;
        return false;
    }

    // The same non-fatality pattern that is adopted in this repository: truly fatal
    // process exceptions are not swallowed, the others turn into a refusal envelope.
    private static bool IsNonFatalLoadException(Exception exception)
        => exception is not OperationCanceledException
           && exception is not OutOfMemoryException
           && exception is not StackOverflowException
           && exception is not AccessViolationException
           && exception is not AppDomainUnloadedException
           && exception is not BadImageFormatException
           && !StringComparer.Ordinal.Equals(
               exception.GetType().FullName,
               "System.Threading.ThreadAbortException");
}
