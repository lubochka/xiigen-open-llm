// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Globalization;
using System.Text;
using AgentInfrastructure;

// Durable storage for the material admission receipt for training.
//
// Why it is needed, in plain language. The admission receipt existed only in memory for one run:
// one diagnostic trace read it, and nobody else did. After the process ended, nothing remained
// to identify the exact material admitted to that training run or what had been
// proven about it. The "material-training" binding existed only until the method returned, so
// it was not evidence: evidence must survive a restart and be readable afterward.
//
// What this store does. Writes a receipt to one file in an unambiguous line-based format and reads
// it back using the matching rules. A fingerprint of the fields is written alongside them, so
// a modified on-disk file is not silently read: reading reports the mismatch as a refusal.
//
// What it does NOT do, stated explicitly. This is not a signature or forgery protection: the writing rule
// is public, and someone who modifies the file can recompute the fingerprint. The fingerprint catches corruption
// and incomplete writes, not an attacker with access to this directory. Nor does it publish the receipt
// in the external training result or include it in a state snapshot: the external result contract and
// snapshot version belong to their respective owners and are unchanged by this modification.
internal static class CapabilityMaterialAdmissionReceiptStore
{
    // The record format name. Written as the first line so a future reader distinguishes this format
    // from another and does not read a foreign file as its own.
    internal const string FormatVersion = "capability-material-admission-receipt-v1";

    // Store refusal codes. Each names exactly one cause.
    internal const string WriteFailedErrorCode = "CAPABILITY_MATERIAL_RECEIPT_WRITE_FAILED";
    internal const string ReadFailedErrorCode = "CAPABILITY_MATERIAL_RECEIPT_READ_FAILED";
    internal const string NotFoundErrorCode = "CAPABILITY_MATERIAL_RECEIPT_NOT_FOUND";
    internal const string MalformedErrorCode = "CAPABILITY_MATERIAL_RECEIPT_MALFORMED";
    internal const string DigestMismatchErrorCode = "CAPABILITY_MATERIAL_RECEIPT_DIGEST_MISMATCH";

    // The missing-value marker in the file. Kept distinct so that "field absent" never
    // equals "field empty": these are different facts and say different things about the receipt.
    private const string AbsentValueToken = "~absent";

    // ResolvePath names the exact receipt file for this run. The name combines the run and
    // evaluation profile, so two runs do not write to one file.
    internal static string ResolvePath(string receiptRoot, string runId, string profileId)
        // Replace characters invalid in filenames; otherwise the profile name could create a subdirectory.
        => Path.Combine(
            receiptRoot,
            $"{SanitizeNamePart(runId)}--{SanitizeNamePart(profileId)}.receipt");

    // Save writes the receipt to the specified file and immediately reads it back, comparing every field.
    // A write without readback would prove only that the call did not fail.
    internal static OperationResult<string> Save(
        string receiptRoot,
        string runId,
        CapabilityMaterialAdmissionReceipt receipt)
    {
        // Without a receipt, there is nothing to write: this is missing input, not rejected material.
        if (receipt is null)
            return OperationResult<string>.Fail(
                "Расписка допуска обязательна для записи.",
                WriteFailedErrorCode);

        // Compute the path before any write so a refusal can name the exact file.
        var path = ResolvePath(receiptRoot, runId, receipt.ProfileId);
        try
        {
            // Create the receipt directory on the first write and reuse it thereafter.
            Directory.CreateDirectory(receiptRoot);
            // Assemble the entire content in memory: no partially written file remains.
            File.WriteAllText(path, Render(receipt), new UTF8Encoding(false));
        }
        catch (Exception exception) when (exception is IOException or
            UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // The failure reason names the exact path and the filesystem error's own wording.
            return OperationResult<string>.Fail(
                $"Расписку допуска не удалось записать в '{path}': {exception.Message}",
                WriteFailedErrorCode);
        }

        // Read back immediately after writing: what was written must be readable.
        var readBack = Load(path);
        // Propagate readback failure unchanged, including its code.
        if (!readBack.IsSuccess)
            return readBack.MapError<string>();

        // What was read must also match what was written in EVERY field.
        if (!ReceiptsMatch(receipt, readBack.Value!))
            return OperationResult<string>.Fail(
                $"Расписка допуска в '{path}' прочиталась не теми значениями, которые " +
                "записывались. Запись не доказана.",
                WriteFailedErrorCode);

        // Return the saved file path to the caller as evidence of writing.
        return OperationResult<string>.Ok(path);
    }

    // Load reads the receipt back and checks its field fingerprint.
    internal static OperationResult<CapabilityMaterialAdmissionReceipt> Load(string path)
    {
        string text;
        try
        {
            // A missing file is a distinct named case, not a read error.
            if (!File.Exists(path))
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Файла расписки допуска '{path}' нет.",
                    NotFoundErrorCode);

            // Read the entire file: the receipt is small and read in one piece.
            text = File.ReadAllText(path, Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or
            UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // The reason names the exact path and the filesystem error's wording.
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                $"Расписку допуска из '{path}' не удалось прочитать: {exception.Message}",
                ReadFailedErrorCode);
        }

        // Parse lines in write order: the record format defines the order unambiguously.
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        var cursor = 0;
        try
        {
            // The first line names the record format: do not parse a foreign format further.
            var format = NextValue(lines, ref cursor, "format");
            if (!string.Equals(format, FormatVersion, StringComparison.Ordinal))
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Файл '{path}' записан видом '{format}', а не '{FormatVersion}'.",
                    MalformedErrorCode);

            // Read fields in exactly the order Render wrote them.
            var profileId = NextValue(lines, ref cursor, "profileId") ?? string.Empty;
            var schemaVersion = NextValue(lines, ref cursor, "schemaVersion") ?? string.Empty;
            var checkedRowCount = NextInt(lines, ref cursor, "checkedRowCount");
            var trainRowCount = NextInt(lines, ref cursor, "trainRowCount");
            var devRowCount = NextInt(lines, ref cursor, "devRowCount");
            var testRowCount = NextInt(lines, ref cursor, "testRowCount");
            var trainFamilies = NextList(lines, ref cursor, "trainFamilies");
            var heldOutFamilies = NextList(lines, ref cursor, "heldOutFamilies");
            var normalization = (CapabilityMaterialNormalizationPolicy)
                NextInt(lines, ref cursor, "normalizationPolicy");
            var intersection = new CapabilityMaterialIntersectionPolicy(
                NextBool(lines, ref cursor, "forbidTrainTestContentOverlap"),
                NextBool(lines, ref cursor, "forbidTrainDevContentOverlap"),
                NextBool(lines, ref cursor, "forbidTrainTestFamilyOverlap"),
                NextBool(lines, ref cursor, "forbidTrainDevFamilyOverlap"),
                NextBool(lines, ref cursor, "compareByNormalizedContent"));
            var modelVisibleCollisionCheck =
                NextValue(lines, ref cursor, "modelVisibleCollisionCheck") ?? string.Empty;
            var consumedPreferenceRowCount = NextInt(lines, ref cursor, "consumedPreferenceRowCount");
            var consumedMaterialSha256 = NextValue(lines, ref cursor, "consumedMaterialSha256");
            var consumedMaterialBinding =
                NextValue(lines, ref cursor, "consumedMaterialBinding") ?? string.Empty;
            var consumedIdentitySha256 = NextValue(lines, ref cursor, "consumedIdentitySha256");
            var consumedRetrievalCorpusRowCount =
                NextInt(lines, ref cursor, "consumedRetrievalCorpusRowCount");
            // The final field contains the fingerprint of the fields themselves.
            var storedDigest = NextValue(lines, ref cursor, "fieldsDigest") ?? string.Empty;

            // Reconstruct the receipt from the values read.
            var restored = new CapabilityMaterialAdmissionReceipt(
                profileId,
                schemaVersion,
                checkedRowCount,
                trainRowCount,
                devRowCount,
                testRowCount,
                trainFamilies,
                heldOutFamilies,
                normalization,
                intersection,
                modelVisibleCollisionCheck,
                consumedPreferenceRowCount,
                consumedMaterialSha256,
                consumedMaterialBinding)
            {
                ConsumedIdentitySha256 = consumedIdentitySha256,
                ConsumedRetrievalCorpusRowCount = consumedRetrievalCorpusRowCount
            };

            // Recompute the fingerprint from the READ fields and compare it with the stored one.
            var recomputed = ComputeFieldsDigest(restored);
            if (!string.Equals(recomputed, storedDigest, StringComparison.Ordinal))
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Отпечаток полей расписки в '{path}' не совпал: в файле '{storedDigest}', " +
                    $"посчитанный из прочитанных полей '{recomputed}'. Файл изменён или записан " +
                    "не полностью.",
                    DigestMismatchErrorCode);

            // The receipt has been read and checked.
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Ok(restored);
        }
        catch (FormatException exception)
        {
            // Describe an invalid line with a human-readable reason rather than exposing an exception.
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                $"Файл расписки допуска '{path}' разобрать не удалось: {exception.Message}",
                MalformedErrorCode);
        }
    }

    // Render assembles file content. Line order is defined here and only here.
    private static string Render(CapabilityMaterialAdmissionReceipt receipt)
    {
        // The file-line accumulator.
        var builder = new StringBuilder();
        // The record format is the first line.
        AppendValue(builder, "format", FormatVersion);
        // Then the receipt fields in declaration order.
        AppendValue(builder, "profileId", receipt.ProfileId);
        AppendValue(builder, "schemaVersion", receipt.SchemaVersion);
        AppendInt(builder, "checkedRowCount", receipt.CheckedRowCount);
        AppendInt(builder, "trainRowCount", receipt.TrainRowCount);
        AppendInt(builder, "devRowCount", receipt.DevRowCount);
        AppendInt(builder, "testRowCount", receipt.TestRowCount);
        AppendList(builder, "trainFamilies", receipt.TrainFamilies);
        AppendList(builder, "heldOutFamilies", receipt.HeldOutFamilies);
        AppendInt(builder, "normalizationPolicy", (int)receipt.NormalizationPolicy);
        AppendBool(builder, "forbidTrainTestContentOverlap", receipt.IntersectionPolicy.ForbidTrainTestContentOverlap);
        AppendBool(builder, "forbidTrainDevContentOverlap", receipt.IntersectionPolicy.ForbidTrainDevContentOverlap);
        AppendBool(builder, "forbidTrainTestFamilyOverlap", receipt.IntersectionPolicy.ForbidTrainTestFamilyOverlap);
        AppendBool(builder, "forbidTrainDevFamilyOverlap", receipt.IntersectionPolicy.ForbidTrainDevFamilyOverlap);
        AppendBool(builder, "compareByNormalizedContent", receipt.IntersectionPolicy.CompareByNormalizedContent);
        AppendValue(builder, "modelVisibleCollisionCheck", receipt.ModelVisibleCollisionCheck);
        AppendInt(builder, "consumedPreferenceRowCount", receipt.ConsumedPreferenceRowCount);
        AppendValue(builder, "consumedMaterialSha256", receipt.ConsumedMaterialSha256);
        AppendValue(builder, "consumedMaterialBinding", receipt.ConsumedMaterialBinding);
        AppendValue(builder, "consumedIdentitySha256", receipt.ConsumedIdentitySha256);
        AppendInt(builder, "consumedRetrievalCorpusRowCount", receipt.ConsumedRetrievalCorpusRowCount);
        // The field fingerprint is the last line: it is computed from values already known.
        AppendValue(builder, "fieldsDigest", ComputeFieldsDigest(receipt));
        // Return the completed file content as one string.
        return builder.ToString();
    }

    // ComputeFieldsDigest fingerprints receipt fields using the same sole owner of unambiguous
    // encoding as the lineage guard: field length before field bytes.
    private static string ComputeFieldsDigest(CapabilityMaterialAdmissionReceipt receipt)
    {
        // The stream purpose explicitly names the receipt: the same values in another stream yield
        // a different fingerprint.
        var writer = new UnambiguousFieldEncoding.Writer("capability-material-admission-receipt");
        // Text and count fields follow the receipt declaration order.
        writer.WriteField(receipt.ProfileId)
              .WriteField(receipt.SchemaVersion)
              .WriteCount(receipt.CheckedRowCount)
              .WriteCount(receipt.TrainRowCount)
              .WriteCount(receipt.DevRowCount)
              .WriteCount(receipt.TestRowCount);
        // The family count enters the stream before the families: losing a family changes the fingerprint.
        writer.WriteCount(receipt.TrainFamilies.Count);
        foreach (var family in receipt.TrainFamilies)
            writer.WriteField(family);
        writer.WriteCount(receipt.HeldOutFamilies.Count);
        foreach (var family in receipt.HeldOutFamilies)
            writer.WriteField(family);
        // The selected rules enter as their numeric values.
        writer.WriteCount((int)receipt.NormalizationPolicy)
              .WriteCount(receipt.IntersectionPolicy.ForbidTrainTestContentOverlap ? 1 : 0)
              .WriteCount(receipt.IntersectionPolicy.ForbidTrainDevContentOverlap ? 1 : 0)
              .WriteCount(receipt.IntersectionPolicy.ForbidTrainTestFamilyOverlap ? 1 : 0)
              .WriteCount(receipt.IntersectionPolicy.ForbidTrainDevFamilyOverlap ? 1 : 0)
              .WriteCount(receipt.IntersectionPolicy.CompareByNormalizedContent ? 1 : 0)
              .WriteField(receipt.ModelVisibleCollisionCheck)
              .WriteCount(receipt.ConsumedPreferenceRowCount)
              .WriteField(receipt.ConsumedMaterialSha256)
              .WriteField(receipt.ConsumedMaterialBinding)
              .WriteField(receipt.ConsumedIdentitySha256)
              .WriteCount(receipt.ConsumedRetrievalCorpusRowCount);
        // Compute the fingerprint once over the entire stream.
        return writer.Digest();
    }

    // ReceiptsMatch compares two receipts field by field. Written and read values are compared this way,
    // not by fingerprint: the fingerprint is computed from the same fields and alone is circular evidence.
    private static bool ReceiptsMatch(
        CapabilityMaterialAdmissionReceipt written,
        CapabilityMaterialAdmissionReceipt read)
        // First simple fields, then family collections by order and contents.
        => string.Equals(written.ProfileId, read.ProfileId, StringComparison.Ordinal) &&
           string.Equals(written.SchemaVersion, read.SchemaVersion, StringComparison.Ordinal) &&
           written.CheckedRowCount == read.CheckedRowCount &&
           written.TrainRowCount == read.TrainRowCount &&
           written.DevRowCount == read.DevRowCount &&
           written.TestRowCount == read.TestRowCount &&
           written.TrainFamilies.SequenceEqual(read.TrainFamilies, StringComparer.Ordinal) &&
           written.HeldOutFamilies.SequenceEqual(read.HeldOutFamilies, StringComparer.Ordinal) &&
           written.NormalizationPolicy == read.NormalizationPolicy &&
           written.IntersectionPolicy == read.IntersectionPolicy &&
           string.Equals(written.ModelVisibleCollisionCheck, read.ModelVisibleCollisionCheck, StringComparison.Ordinal) &&
           written.ConsumedPreferenceRowCount == read.ConsumedPreferenceRowCount &&
           string.Equals(written.ConsumedMaterialSha256, read.ConsumedMaterialSha256, StringComparison.Ordinal) &&
           string.Equals(written.ConsumedMaterialBinding, read.ConsumedMaterialBinding, StringComparison.Ordinal) &&
           string.Equals(written.ConsumedIdentitySha256, read.ConsumedIdentitySha256, StringComparison.Ordinal) &&
           written.ConsumedRetrievalCorpusRowCount == read.ConsumedRetrievalCorpusRowCount;

    // AppendValue writes one "name, tab, encoded value" line.
    private static void AppendValue(StringBuilder builder, string name, string? value)
        // Encode the value so a newline inside it does not create another file line.
        => builder.Append(name).Append('\t').Append(Encode(value)).Append('\n');

    // AppendInt writes an integer in a culture-invariant format independent of the machine language.
    private static void AppendInt(StringBuilder builder, string name, int value)
        => AppendValue(builder, name, value.ToString(CultureInfo.InvariantCulture));

    // AppendBool writes a yes/no flag in an invariant machine representation.
    private static void AppendBool(StringBuilder builder, string name, bool value)
        => AppendValue(builder, name, value ? "1" : "0");

    // AppendList writes the element count first, then the elements, one per line.
    private static void AppendList(StringBuilder builder, string name, IReadOnlyList<string> values)
    {
        // Write the element count first: it tells the reader how many lines to take.
        AppendInt(builder, name + ".count", values.Count);
        for (var index = 0; index < values.Count; index++)
        {
            // Each element receives an indexed name: the order is visible in the file itself.
            AppendValue(builder, $"{name}.{index}", values[index]);
        }
    }

    // NextValue takes the next line, checks its name, and returns the decoded value.
    private static string? NextValue(string[] lines, ref int cursor, string expectedName)
    {
        // Running out of lines means the file is incomplete.
        if (cursor >= lines.Length)
            throw new FormatException($"поле '{expectedName}' отсутствует: файл кончился");

        // Split the line at exactly the first tab: tabs inside the value are already encoded.
        var line = lines[cursor++];
        var separator = line.IndexOf('\t');
        if (separator < 0)
            throw new FormatException($"строка поля '{expectedName}' не содержит разделителя");

        // The field name must match the expected name; otherwise the field order is wrong.
        var name = line[..separator];
        if (!string.Equals(name, expectedName, StringComparison.Ordinal))
            throw new FormatException($"ожидалось поле '{expectedName}', прочитано '{name}'");

        // Decode the value using the inverse rule.
        return Decode(line[(separator + 1)..]);
    }

    // NextInt reads an integer using the same paired rules.
    private static int NextInt(string[] lines, ref int cursor, string expectedName)
    {
        // Read the value as text and parse its invariant representation.
        var value = NextValue(lines, ref cursor, expectedName);
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            throw new FormatException($"поле '{expectedName}' не является целым числом");

        // Return the parsed number to the caller.
        return parsed;
    }

    // NextBool reads a flag from the same invariant representation.
    private static bool NextBool(string[] lines, ref int cursor, string expectedName)
        // One means yes, zero means no; any other value means an invalid file.
        => NextInt(lines, ref cursor, expectedName) switch
        {
            0 => false,
            1 => true,
            _ => throw new FormatException($"поле '{expectedName}' не является признаком")
        };

    // NextList reads the element count, then the elements by their indexed names.
    private static IReadOnlyList<string> NextList(string[] lines, ref int cursor, string expectedName)
    {
        // Read the element count first; it determines how many lines to take next.
        var count = NextInt(lines, ref cursor, expectedName + ".count");
        if (count < 0)
            throw new FormatException($"у набора '{expectedName}' отрицательное число элементов");

        // The accumulator for a collection of known size.
        var values = new List<string>(count);
        for (var index = 0; index < count; index++)
        {
            // Read each element by its indexed name: reading itself checks the order.
            values.Add(NextValue(lines, ref cursor, $"{expectedName}.{index}") ?? string.Empty);
        }

        // Return the completed collection for reading only.
        return values;
    }

    // Encode encodes a value so that neither an embedded newline nor a tab
    // becomes a file line or field boundary.
    private static string Encode(string? value)
    {
        // A missing value has its own marker and does not equal an empty string.
        if (value is null)
            return AbsentValueToken;

        // Escape the backslash itself first; otherwise it could not be distinguished.
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal);
    }

    // Decode reconstructs the value using the inverse rule, character by character.
    private static string? Decode(string encoded)
    {
        // Read the absence marker back specifically as an absent value.
        if (string.Equals(encoded, AbsentValueToken, StringComparison.Ordinal))
            return null;

        // The decoded-value accumulator.
        var builder = new StringBuilder(encoded.Length);
        for (var index = 0; index < encoded.Length; index++)
        {
            // Copy an ordinary character unchanged.
            if (encoded[index] != '\\')
            {
                builder.Append(encoded[index]);
                continue;
            }

            // A trailing backslash means an invalid record.
            if (index + 1 >= encoded.Length)
                throw new FormatException("незавершённое экранирование в значении поля");

            // The next character identifies what was encoded.
            index++;
            builder.Append(encoded[index] switch
            {
                '\\' => '\\',
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                _ => throw new FormatException("неизвестное экранирование в значении поля")
            });
        }

        // Return the completed value to the caller.
        return builder.ToString();
    }

    // SanitizeNamePart replaces characters invalid in filenames so the run or profile name
    // cannot create a subdirectory or escape the designated receipt directory.
    private static string SanitizeNamePart(string? value)
    {
        // Replace an empty name with a word; otherwise the file would have no name.
        if (string.IsNullOrWhiteSpace(value))
            return "unnamed";

        // The safe-name accumulator.
        var builder = new StringBuilder(value.Length);
        // Get invalid filename characters from the system itself, plus both path separators.
        var invalid = Path.GetInvalidFileNameChars();
        foreach (var character in value)
        {
            // Replace an invalid character or any path separator with an underscore.
            builder.Append(
                invalid.Contains(character) || character is '/' or '\\' or ':'
                    ? '_'
                    : character);
        }

        // Return the completed name to the caller.
        return builder.ToString();
    }
}
