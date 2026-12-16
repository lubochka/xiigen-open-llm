// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

// Reader of a claim correction bound to its own source.
//
// Why this is needed, in plain terms. An audit sometimes corrects the INTERPRETATION of an old saved
// result: the raw number stays the same, but its conclusion is weaker than originally stated.
// Such a correction cannot be applied just anywhere: applied to a different attempt, it becomes
// a false claim about an experiment nobody examined.
//
// What existed before this file. Corrections already exist as a saved audit package and
// already carry their source identity: repository, revision, path, exact-byte fingerprint, and
// a pointer into the document. This binding is therefore required here, not invented.
//
// What is deliberately absent. No historical raw data is changed here, no training occurs,
// no quality is assessed, and no independent opinion is offered about which interpretation is correct: the interpretation
// comes from the correction, while this code only ensures that it reaches exactly its own
// source and that the raw value remains visible alongside it.

// ClaimCorrectionSource identifies a correction's source. Without it, no correction exists.
public sealed record ClaimCorrectionSource(
    // Repository is the repository that owns the source.
    string Repository,
    // SourceCommit is the revision at which the source was read.
    string SourceCommit,
    // SourcePath is the source file's path within the repository.
    string SourcePath,
    // SourceSha256 is the fingerprint of the source's exact bytes. The reader recomputes it itself.
    string SourceSha256,
    // JsonPointer points to the exact location within the document addressed by the correction.
    string JsonPointer,
    // Source-line selector: this lets the same saved package address a markup
    // report with no structured-data document parts. Empty means "use the pointer."
    IReadOnlyList<int>? SourceLines = null);

// ClaimCorrection is one interpretation correction together with its source.
//
// Why one container rather than two arguments. Two arguments, the correction and source identity, can
// be mismatched: one source's identity could accompany another's interpretation. Here identity
// is INSIDE the correction; a correction cannot be created without it, and the reader has no input
// accepting interpretation separately. This removes the possibility rather than checking afterward.
public sealed class ClaimCorrection
{
    // Refusal: the correction has no source identity, or that identity is incomplete.
    public const string SourceIdentityRequiredErrorCode = "CLAIM_CORRECTION_SOURCE_IDENTITY_REQUIRED";

    // Refusal: the correction lacks its own identity or interpretation.
    public const string CorrectionFieldsRequiredErrorCode = "CLAIM_CORRECTION_FIELDS_REQUIRED";

    private ClaimCorrection(
        string correctionId,
        ClaimCorrectionSource source,
        string originalClaim,
        string interpretationStatus,
        string authoritativeInterpretation,
        string reason)
    {
        // Fields are populated once and remain unchanged afterward.
        CorrectionId = correctionId;
        Source = source;
        OriginalClaim = originalClaim;
        InterpretationStatus = interpretationStatus;
        AuthoritativeInterpretation = authoritativeInterpretation;
        Reason = reason;
    }

    // Identity of the correction itself within the audit package.
    public string CorrectionId { get; }

    // Source identity is an inseparable part of the correction.
    public ClaimCorrectionSource Source { get; }

    // How the claim was worded in the original report.
    public string OriginalClaim { get; }

    // Short interpretation status, for example "not proven."
    public string InterpretationStatus { get; }

    // Full authoritative interpretation with which the audit replaces the previous wording.
    public string AuthoritativeInterpretation { get; }

    // Human-readable reason for the correction.
    public string Reason { get; }

    // Create is the only way to obtain a correction. Incomplete source identity is rejected
    // here, so a correction without a source never reaches the reader.
    public static OperationResult<ClaimCorrection> Create(
        string? correctionId,
        ClaimCorrectionSource? source,
        string? originalClaim,
        string? interpretationStatus,
        string? authoritativeInterpretation,
        string? reason)
    {
        // The first way to address content within the document is a pointer to the exact location.
        var hasPointer = source is not null && !string.IsNullOrWhiteSpace(source.JsonPointer);
        // The second is a line selector; both are declared by the saved package's own rule.
        var hasLineSelector = source?.SourceLines is { Count: > 0 };
        // Without source identity, no correction is created: there would be nowhere to apply it.
        // Exactly one addressing case is invalid: neither a pointer nor a line selector, leaving no correction target.
        if (source is null ||
            string.IsNullOrWhiteSpace(source.Repository) ||
            string.IsNullOrWhiteSpace(source.SourceCommit) ||
            string.IsNullOrWhiteSpace(source.SourcePath) ||
            string.IsNullOrWhiteSpace(source.SourceSha256) ||
            (!hasPointer && !hasLineSelector))
        {
            return OperationResult<ClaimCorrection>.Fail(
                "Поправка толкования обязана нести полное опознание своего источника: хранилище, " +
                "срез, путь, отпечаток байтов и адресацию внутрь документа — указатель либо " +
                "селектор строк.",
                SourceIdentityRequiredErrorCode);
        }

        // Without correction identity and interpretation, there is nothing to read.
        if (string.IsNullOrWhiteSpace(correctionId) ||
            string.IsNullOrWhiteSpace(interpretationStatus) ||
            string.IsNullOrWhiteSpace(authoritativeInterpretation))
        {
            return OperationResult<ClaimCorrection>.Fail(
                "Поправка толкования обязана нести своё опознание, состояние толкования и само " +
                "авторитетное толкование.",
                CorrectionFieldsRequiredErrorCode);
        }

        // Completed correction: source identity is already inside it.
        return OperationResult<ClaimCorrection>.Ok(new ClaimCorrection(
            correctionId,
            source,
            originalClaim ?? string.Empty,
            interpretationStatus,
            authoritativeInterpretation,
            reason ?? string.Empty));
    }
}

// ActualClaimSource is the ACTUAL source: what is on disk now, together with its
// repository, revision, and path. No fingerprint is accepted here: the reader computes it itself.
public sealed record ActualClaimSource(
    // Repository is the actual source's repository.
    string Repository,
    // SourceCommit is the revision at which the actual source was read.
    string SourceCommit,
    // SourcePath is the path from which it was read.
    string SourcePath,
    // Content is the source document's exact content.
    string Content);

// ClaimCorrectionReading is the correction as read: raw value and authoritative interpretation sit
// SIDE BY SIDE and separately, because neither may replace the other.
public sealed record ClaimCorrectionReading(
    // CorrectionId identifies the exact correction that was read.
    string CorrectionId,
    // Source identifies the source to which it applies.
    ClaimCorrectionSource Source,
    // RawValue is the raw value from the source itself, at the correction's pointer. It remains visible.
    string RawValue,
    // InterpretationStatus is the interpretation's status.
    string InterpretationStatus,
    // AuthoritativeInterpretation is the audit's authoritative interpretation.
    string AuthoritativeInterpretation);

// ClaimCorrectionReader applies a correction ONLY to its own source.
public static class ClaimCorrectionReader
{
    // Refusal: the actual source is missing or empty.
    public const string ActualSourceRequiredErrorCode = "CLAIM_CORRECTION_ACTUAL_SOURCE_REQUIRED";

    // Refusal: the correction belongs to a different repository.
    public const string RepositoryMismatchErrorCode = "CLAIM_CORRECTION_REPOSITORY_MISMATCH";

    // Refusal: the correction belongs to a different path.
    public const string PathMismatchErrorCode = "CLAIM_CORRECTION_PATH_MISMATCH";

    // Refusal: the correction belongs to a different revision. This is an explicit version conflict, not a reason to
    // silently apply the correction to another attempt.
    public const string CommitConflictErrorCode = "CLAIM_CORRECTION_SOURCE_VERSION_CONFLICT";

    // Refusal: source content differs from the content used to prepare the correction.
    public const string ContentMismatchErrorCode = "CLAIM_CORRECTION_SOURCE_CONTENT_MISMATCH";

    // Refusal: the correction's pointer does not exist in this document.
    public const string PointerNotFoundErrorCode = "CLAIM_CORRECTION_POINTER_NOT_FOUND";

    // Refusal: the lines named by the correction's selector do not exist in this source.
    public const string LineSelectorNotFoundErrorCode = "CLAIM_CORRECTION_LINE_SELECTOR_NOT_FOUND";

    // Refusal: the source document cannot be parsed as a data document.
    public const string SourceNotParsableErrorCode = "CLAIM_CORRECTION_SOURCE_NOT_PARSABLE";

    // Read binds the correction to the actual source and returns the raw value alongside its
    // interpretation. Source identity comes FROM THE CORRECTION ITSELF: no separate argument supplies it,
    // so there is no way to mismatch the correction and source.
    public static OperationResult<ClaimCorrectionReading> Read(
        ClaimCorrection correction,
        ActualClaimSource actualSource)
    {
        // Without a correction, there is nothing to read: this is caller error, not a version conflict.
        if (correction is null)
            return OperationResult<ClaimCorrectionReading>.Fail(
                "Поправка толкования обязательна.",
                ClaimCorrection.CorrectionFieldsRequiredErrorCode);

        // Without the actual source, there is nothing to compare.
        if (actualSource is null || string.IsNullOrWhiteSpace(actualSource.Content))
            return OperationResult<ClaimCorrectionReading>.Fail(
                "Фактический источник обязателен: сверять отпечаток не с чем.",
                ActualSourceRequiredErrorCode);

        // Check the repository first: a correction from another repository does not apply to this document.
        if (!string.Equals(correction.Source.Repository, actualSource.Repository, StringComparison.Ordinal))
            return OperationResult<ClaimCorrectionReading>.Fail(
                $"Поправка '{correction.CorrectionId}' составлена для хранилища " +
                $"'{correction.Source.Repository}', а предъявлен источник хранилища " +
                $"'{actualSource.Repository}'. Поправка не применяется.",
                RepositoryMismatchErrorCode);

        // Check the path second: the same correction does not apply to a different file.
        if (!string.Equals(correction.Source.SourcePath, actualSource.SourcePath, StringComparison.Ordinal))
            return OperationResult<ClaimCorrectionReading>.Fail(
                $"Поправка '{correction.CorrectionId}' составлена для пути " +
                $"'{correction.Source.SourcePath}', а предъявлен источник по пути " +
                $"'{actualSource.SourcePath}'. Поправка не применяется.",
                PathMismatchErrorCode);

        // Check the revision third and name a mismatch a VERSION CONFLICT: the correction was prepared from another
        // version of the same file and must not be silently applied to this one.
        if (!string.Equals(correction.Source.SourceCommit, actualSource.SourceCommit, StringComparison.Ordinal))
            return OperationResult<ClaimCorrectionReading>.Fail(
                $"Поправка '{correction.CorrectionId}' составлена по срезу " +
                $"'{correction.Source.SourceCommit}', а предъявлен источник среза " +
                $"'{actualSource.SourceCommit}'. Это конфликт версии: поправка не применяется.",
                CommitConflictErrorCode);

        // Recompute the fingerprint from actual bytes: do not trust the declared fingerprint here.
        var recomputed = ComputeSha256(actualSource.Content);
        // Content mismatch is a refusal: the correction was prepared from different text.
        if (!string.Equals(correction.Source.SourceSha256, recomputed, StringComparison.OrdinalIgnoreCase))
            return OperationResult<ClaimCorrectionReading>.Fail(
                $"Поправка '{correction.CorrectionId}' составлена по источнику с отпечатком " +
                $"'{correction.Source.SourceSha256}', а у предъявленного содержимого отпечаток " +
                $"'{recomputed}'. Поправка не применяется.",
                ContentMismatchErrorCode);

        // Read the raw value from the document itself at the correction's pointer.
        // The correction itself selects the addressing method: a pointer uses the previous path with unchanged
        // behavior; without a pointer, the raw value is read from the named line numbers.
        var rawValue = string.IsNullOrWhiteSpace(correction.Source.JsonPointer)
            ? ReadRawValueAtLines(actualSource.Content, correction.Source.SourceLines)
            : ReadRawValueAtPointer(actualSource.Content, correction.Source.JsonPointer);
        // Pass through parsing or missing-pointer refusal unchanged, with its own code.
        if (!rawValue.IsSuccess)
            return rawValue.MapError<ClaimCorrectionReading>();

        // Correction as read: raw value and interpretation sit side by side and separately.
        return OperationResult<ClaimCorrectionReading>.Ok(new ClaimCorrectionReading(
            correction.CorrectionId,
            correction.Source,
            rawValue.Value!,
            correction.InterpretationStatus,
            correction.AuthoritativeInterpretation));
    }

    // ReadRawValueAtPointer retrieves the raw value at a pointer within the data document.
    //
    // The pointer uses the standard notation: segments are slash-separated, while a slash or
    // tilde within a name is encoded as "~1" or "~0". Segment names may be in any language:
    // in the saved audit packages, they are Russian.
    private static OperationResult<string> ReadRawValueAtPointer(string content, string pointer)
    {
        // Parse the entire document; an invalid document produces a named refusal, not an exception.
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(content);
        }
        catch (JsonException exception)
        {
            // Preserve the parsing reason in the human-readable refusal message.
            return OperationResult<string>.Fail(
                $"Источник не разбирается как документ данных: {exception.Message}",
                SourceNotParsableErrorCode);
        }

        // An empty document does not contain the pointer.
        if (node is null)
            return OperationResult<string>.Fail(
                "Источник пуст и указателя не содержит.",
                SourceNotParsableErrorCode);

        // A pointer to the root itself is valid and denotes the entire document.
        if (pointer == "/" || pointer.Length == 0)
            return OperationResult<string>.Ok(node.ToJsonString());

        // Pointer segments follow the first slash.
        foreach (var rawSegment in pointer.TrimStart('/').Split('/'))
        {
            // Decode special characters: slash first, then tilde.
            var segment = rawSegment.Replace("~1", "/", StringComparison.Ordinal)
                                    .Replace("~0", "~", StringComparison.Ordinal);
            // Step into a document object by segment name.
            if (node is JsonObject jsonObject && jsonObject.TryGetPropertyValue(segment, out var child))
            {
                // The next step starts from the location just found.
                node = child;
                continue;
            }

            // Step into an array by segment index.
            if (node is JsonArray jsonArray &&
                int.TryParse(segment, out var index) &&
                index >= 0 &&
                index < jsonArray.Count)
            {
                // The next step starts from the array element.
                node = jsonArray[index];
                continue;
            }

            // This segment does not exist in the document: the correction has nothing to correct, producing a named refusal.
            return OperationResult<string>.Fail(
                $"Указатель '{pointer}' в этом источнике не найден: нет части '{segment}'.",
                PointerNotFoundErrorCode);
        }

        // A null location at an existing pointer also means the value is absent.
        if (node is null)
            return OperationResult<string>.Fail(
                $"Указатель '{pointer}' в этом источнике не ведёт к значению.",
                PointerNotFoundErrorCode);

        // Return the raw value as it is: strings without quotation marks, everything else in its own representation.
        return OperationResult<string>.Ok(
            node is JsonValue value && value.TryGetValue<string>(out var text)
                ? text
                : node.ToJsonString());
    }

    // ReadRawValueAtLines reads the raw value by source line numbers.
    //
    // Why this method is needed, in plain terms. Some corrections in the same saved package
    // refer to a markup report with no structured-data document parts, so
    // a pointer cannot address that location. The package's own rule already
    // states this: "verify the source fingerprint and path, and the document pointer OR line
    // selector; keep the raw value visible." Line numbering is human-oriented, starting at one,
    // and lines are returned in the order named by the correction.
    private static OperationResult<string> ReadRawValueAtLines(string content, IReadOnlyList<int>? lines)
    {
        // Defensive case: without an address, there is nothing to read. Correction creation already rejects this.
        if (lines is null || lines.Count == 0)
            return OperationResult<string>.Fail(
                "Поправка не несёт ни указателя внутрь документа, ни селектора строк.",
                ClaimCorrection.SourceIdentityRequiredErrorCode);

        // Split the source into human-readable lines: a line does not include its line ending.
        var sourceLines = content.Split('\n');

        // Collect the named lines in the same order as listed by the correction.
        var selected = new List<string>(lines.Count);
        foreach (var lineNumber in lines)
        {
            // An out-of-range line number is rejected with its named code, not silently skipped.
            if (lineNumber < 1 || lineNumber > sourceLines.Length)
                return OperationResult<string>.Fail(
                    $"Селектор строк поправки называет строку {lineNumber}, а в этом источнике " +
                    $"строк {sourceLines.Length}. Поправка не применяется.",
                    LineSelectorNotFoundErrorCode);

            // Read the line as is, removing only the carriage return from a Windows line ending.
            selected.Add(sourceLines[lineNumber - 1].TrimEnd('\r'));
        }

        // The raw value is exactly the named lines joined with newlines: it remains visible.
        return OperationResult<string>.Ok(string.Join("\n", selected));
    }

    // ComputeSha256 fingerprints the text's exact UTF-8 bytes.
    private static string ComputeSha256(string value)
        // Empty text cannot reach this point: it was rejected above as a missing source.
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

// ClaimCorrectionLoader loads an audit correction package.
//
// Why the loader lives alongside the reader. The only way to obtain a correction is to create it
// through source-identity validation. If the loader assembled corrections through its own path, it could
// admit a row without a source, reopening the hole from another side. It therefore passes through
// the very same validation.
public static class ClaimCorrectionLoader
{
    // Refusal: the correction package cannot be parsed or contains no correction list.
    public const string PackageNotParsableErrorCode = "CLAIM_CORRECTION_PACKAGE_NOT_PARSABLE";

    // Name of the correction list in the saved audit package.
    private const string CorrectionsPropertyName = "corrections";

    // The line-selector name in the saved audit package, used by corrections without a pointer.
    private const string SourceLinesPropertyName = "source_lines";

    // Load parses the package and returns corrections. A row without complete source identity
    // never becomes a correction: refusal comes from the same single validation.
    public static OperationResult<IReadOnlyList<ClaimCorrection>> Load(string packageJson)
    {
        // An empty package produces a named refusal, not an empty list.
        if (string.IsNullOrWhiteSpace(packageJson))
            return OperationResult<IReadOnlyList<ClaimCorrection>>.Fail(
                "Пакет поправок пуст.",
                PackageNotParsableErrorCode);

        // Parse the package: an invalid package produces a named refusal rather than throwing outward.
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(packageJson);
        }
        catch (JsonException exception)
        {
            // Preserve the parsing reason in the human-readable message.
            return OperationResult<IReadOnlyList<ClaimCorrection>>.Fail(
                $"Пакет поправок не разбирается: {exception.Message}",
                PackageNotParsableErrorCode);
        }

        // The correction list is required: without it, there is nothing to read from the package.
        if (root is not JsonObject rootObject ||
            !rootObject.TryGetPropertyValue(CorrectionsPropertyName, out var correctionsNode) ||
            correctionsNode is not JsonArray corrections)
        {
            return OperationResult<IReadOnlyList<ClaimCorrection>>.Fail(
                "Пакет поправок не несёт списка поправок.",
                PackageNotParsableErrorCode);
        }

        // Collect completed corrections in package order.
        var loaded = new List<ClaimCorrection>(corrections.Count);
        foreach (var node in corrections)
        {
            // A row that is not an object cannot become a correction.
            if (node is not JsonObject row)
                return OperationResult<IReadOnlyList<ClaimCorrection>>.Fail(
                    "Строка пакета поправок не является записью.",
                    PackageNotParsableErrorCode);

            // Assemble source identity from the row's fields as they are, without guesses.
            var source = new ClaimCorrectionSource(
                Text(row, "repository"),
                Text(row, "source_commit"),
                Text(row, "source_path"),
                Text(row, "source_sha256"),
                Text(row, "json_pointer"),
                // Read the line selector in the same pass over the package row as the other fields.
                Lines(row, SourceLinesPropertyName));

            // The same single validation: incomplete source identity cannot become a correction.
            var correction = ClaimCorrection.Create(
                Text(row, "id"),
                source,
                Text(row, "original_claim"),
                Text(row, "interpretation_status"),
                Text(row, "authoritative_interpretation"),
                Text(row, "reason"));
            // Pass creation refusal outward unchanged, with its own code and reason.
            if (!correction.IsSuccess)
                return correction.MapError<IReadOnlyList<ClaimCorrection>>();

            // Add the accepted correction to the list.
            loaded.Add(correction.Value!);
        }

        // Completed list of the package's corrections.
        return OperationResult<IReadOnlyList<ClaimCorrection>>.Ok(loaded);
    }

    // Text reads an object's string field; an absent field yields an empty string, rejected above
    // by identity validation.
    private static string Text(JsonObject row, string propertyName)
        // A missing value and a non-string value both mean "field absent."
        => row.TryGetPropertyValue(propertyName, out var value) &&
           value is JsonValue jsonValue &&
           jsonValue.TryGetValue<string>(out var text)
            ? text
            : string.Empty;

    // Lines reads the package row's line selector: a list of integer line numbers.
    //
    // A missing field, a field of the wrong shape, and a nonnumeric item all mean the same thing:
    // no selector. The pointer must then provide the address, which correction creation checks.
    private static IReadOnlyList<int>? Lines(JsonObject row, string propertyName)
    {
        // The field is missing or is not a list: this package row carries no line selector.
        if (!row.TryGetPropertyValue(propertyName, out var value) || value is not JsonArray array)
            return null;

        // Collect numbers in the order recorded by the audit.
        var numbers = new List<int>(array.Count);
        foreach (var item in array)
        {
            // A nonnumeric item invalidates the entire selector: the number must not be guessed.
            if (item is not JsonValue jsonValue || !jsonValue.TryGetValue<int>(out var number))
                return null;

            // Accept the number as is; the reader checks whether the line exists in the source.
            numbers.Add(number);
        }

        // An empty list means no selector, not an address.
        return numbers.Count > 0 ? numbers : null;
    }
}
