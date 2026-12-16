// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using AgentInfrastructure; // The project's shared operation-result envelope: OperationResult<T>.
using System.Buffers.Binary;
using System.Text;
using TensorCore.Layers;

namespace TrainingLoop.Optimizers;

// Binding between a stable parameter name and the parameter in the current process.
// The name comes from the model checkpoint, so the same name identifies
// the same parameter after a restart, even if the in-memory object is different.
public sealed record AdamWParameterBinding(string Key, Parameter Parameter);

// One portable-state entry: the parameter name and two accumulated gradient
// estimates. Arrays are copied at creation so the entry's owner cannot
// silently change them after validation.
public sealed class AdamWPortableParameterState
{
    public AdamWPortableParameterState(
        string key,
        int[] dimensions,
        float[] firstMoment,
        float[] secondMoment)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(dimensions);
        ArgumentNullException.ThrowIfNull(firstMoment);
        ArgumentNullException.ThrowIfNull(secondMoment);
        if (firstMoment.Length != secondMoment.Length)
            throw new ArgumentException("ADAMW_PORTABLE_MOMENT_LENGTH_MISMATCH");
        var shape = dimensions.ToArray();
        if (!HasValidShape(shape, firstMoment.Length))
            throw new ArgumentException("ADAMW_PORTABLE_SHAPE_INVALID");

        Key = key;
        Dimensions = Array.AsReadOnly(shape);
        FirstMoment = Array.AsReadOnly(firstMoment.ToArray());
        SecondMoment = Array.AsReadOnly(secondMoment.ToArray());
    }

    public string Key { get; }

    public IReadOnlyList<int> Dimensions { get; }

    public IReadOnlyList<float> FirstMoment { get; }

    public IReadOnlyList<float> SecondMoment { get; }

    // Named rejection code for an invalid number in accumulated gradient estimates.
    // The code is shared by all entry paths, so callers identify the reason by code
    // rather than parsing the message text.
    public const string MomentValueInvalidCode = "ADAMW_PORTABLE_MOMENT_VALUE_INVALID";

    // Named rejection code for an entry whose name, lengths, or shape are inconsistent.
    public const string EntryShapeInvalidCode = "ADAMW_PORTABLE_ENTRY_SHAPE_INVALID";

    // Validates the entry's numbers before they are copied anywhere.
    //
    // Why this matters numerically. An AdamW step (Adaptive Moment estimation with
    // Weight decay — adaptive moment estimation with decoupled weight decay)
    // divides the weight adjustment by the square root of the second moment: w -= lr * mHat /
    // (sqrt(vHat) + eps). The second moment stores the mean squared gradient and
    // therefore cannot be negative. A negative second moment produces
    // the square root of a negative number, that is, NaN (Not a Number);
    // a non-finite value in either moment has the same result. That
    // NaN then silently spreads through all weights on every subsequent step, and
    // training becomes unrecoverable. Rejection must therefore be explicit and occur BEFORE
    // the numbers enter the live optimizer.
    //
    // On acceptance, returns the number of coordinates actually inspected; on the
    // first invalid number, returns a named rejection with the entry key,
    // coordinate position, and value itself.
    public static OperationResult<int> ValidateMomentValues(
        string key,
        IReadOnlyList<float> firstMoment,
        IReadOnlyList<float> secondMoment)
    {
        // Human-readable entry name for the message: an empty name is explicitly identified too.
        var entryName = string.IsNullOrEmpty(key) ? "<без имени>" : key;
        // A missing array is an entry rejection, not a business-logic exception.
        if (firstMoment is null || secondMoment is null)
        {
            return OperationResult<int>.Fail(
                $"запись «{entryName}»: накопленные оценки градиентов отсутствуют",
                MomentValueInvalidCode);
        }

        // Different moment lengths mean their coordinates cannot be matched.
        if (firstMoment.Count != secondMoment.Count)
        {
            return OperationResult<int>.Fail(
                $"запись «{entryName}»: длина первого момента {firstMoment.Count} " +
                $"не совпадает с длиной второго момента {secondMoment.Count}",
                MomentValueInvalidCode);
        }

        // Inspected coordinates are counted so the report shows the extent of validation.
        var inspected = 0;
        for (var index = 0; index < firstMoment.Count; index++)
        {
            // One accumulated gradient direction at this coordinate.
            var first = firstMoment[index];
            // One accumulated squared-gradient estimate at this coordinate.
            var second = secondMoment[index];
            // This coordinate has been inspected in both moments.
            inspected++;

            // The first moment is an accumulated gradient, so negative values
            // are valid; only finiteness is required.
            if (!float.IsFinite(first))
            {
                return OperationResult<int>.Fail(
                    $"запись «{entryName}»: первый момент в координате {index} — " +
                    $"{DescribeNonFinite(first)} ({first}); накопленный градиент " +
                    "обязан быть конечным числом",
                    MomentValueInvalidCode);
            }

            // The second moment must also be finite: otherwise, the square root and division
            // produce NaN on the very first step after import.
            if (!float.IsFinite(second))
            {
                return OperationResult<int>.Fail(
                    $"запись «{entryName}»: второй момент в координате {index} — " +
                    $"{DescribeNonFinite(second)} ({second}); средний квадрат " +
                    "градиента обязан быть конечным числом",
                    MomentValueInvalidCode);
            }

            // Sign of the second moment: the mean squared gradient is nonnegative by
            // definition, and the square root of a negative number is NaN.
            if (second < 0f)
            {
                return OperationResult<int>.Fail(
                    $"запись «{entryName}»: второй момент в координате {index} " +
                    $"равен {second}; средний квадрат градиента не может быть " +
                    "отрицательным, иначе шаг делит на корень из отрицательного числа",
                    MomentValueInvalidCode);
            }
        }

        // All coordinates are valid: the entry is accepted unchanged.
        return OperationResult<int>.Ok(inspected);
    }

    // Human-readable name for a non-finite value in a rejection message.
    private static string DescribeNonFinite(float value)
        => float.IsNaN(value) ? "не число"
            : float.IsPositiveInfinity(value) ? "плюс бесконечность"
            : "минус бесконечность";

    // Validated entry-creation path: the name, lengths, shape, and numbers themselves
    // are checked before object creation, and rejection is returned in the shared
    // operation-result envelope instead of an exception. This guards constructor access for
    // product callers: an invalid entry is simply not created.
    public static OperationResult<AdamWPortableParameterState> Create(
        string key,
        int[] dimensions,
        float[] firstMoment,
        float[] secondMoment)
    {
        // An empty parameter name cannot bind to a model parameter.
        if (string.IsNullOrEmpty(key))
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                "имя параметра записи пустое", EntryShapeInvalidCode);
        }

        // Missing shape or moment arrays cause entry rejection.
        if (dimensions is null || firstMoment is null || secondMoment is null)
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                $"запись «{key}»: форма или накопленные оценки градиентов отсутствуют",
                EntryShapeInvalidCode);
        }

        // The two moment lengths must match: they use the same coordinate grid.
        if (firstMoment.Length != secondMoment.Length)
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                $"запись «{key}»: длина первого момента {firstMoment.Length} " +
                $"не совпадает с длиной второго момента {secondMoment.Length}",
                EntryShapeInvalidCode);
        }

        // The shape must yield exactly as many elements as the numbers supplied.
        if (!HasValidShape(dimensions, firstMoment.Length))
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                $"запись «{key}»: форма [{string.Join(", ", dimensions)}] не даёт " +
                $"{firstMoment.Length} элементов",
                EntryShapeInvalidCode);
        }

        // Numerical validation occurs before creating the entry, not afterward.
        var values = ValidateMomentValues(key, firstMoment, secondMoment);
        if (!values.IsSuccess)
            return values.MapError<AdamWPortableParameterState>();

        // All checks have passed, so the constructor can no longer reject the entry.
        return OperationResult<AdamWPortableParameterState>.Ok(
            new AdamWPortableParameterState(key, dimensions, firstMoment, secondMoment));
    }

    // Check before multiplication: neither overflow nor TensorShape's cached
    // element count can turn an incompatible shape into a valid snapshot.
    internal static bool HasValidShape(IReadOnlyList<int> dimensions, int length)
    {
        if (dimensions.Count == 0 || length <= 0 ||
            length > AdamWPortableState.MaximumMomentLength)
            return false;
        var product = 1;
        foreach (var dimension in dimensions)
        {
            if (dimension <= 0 || product > length / dimension)
                return false;
            product *= dimension;
        }
        return product == length;
    }
}

// Portable AdamW state: the step counter and accumulated gradient estimates,
// bound to stable parameter names rather than in-memory references. This
// is precisely the part of training state that previously existed only in the process and
// was lost on restart.
//
// The class deliberately exposes no direct path into the current optimizer: import into
// the live optimizer goes through AdamW's name and shape checks, so unrelated or
// corrupt state cannot replace accumulated estimates.
public sealed class AdamWPortableState
{
    public const int CurrentFormatVersion = 2;

    // The header distinguishes an optimizer-state file from a weights file or any
    // other binary artifact, preventing silent file substitution.
    private static readonly byte[] FormatMagic = Encoding.ASCII.GetBytes("XIIGADWS");

    // FIX-OSR: the same two bounds now also guard the metadata-only reader at the end of
    // this file. They are shared inside the assembly rather than copied as a second pair of
    // numbers, so a caller that reads only metadata cannot accept a state the full reader
    // would reject.
    internal const int MaximumEntryCount = 1_000_000;
    internal const int MaximumKeyByteLength = 1024;
    internal const int MaximumMomentLength = 1_000_000_000;
    private const long MaximumStateBytes = 1024L * 1024L * 1024L;
    private const int MinimumEntryBytes = 25;

    public AdamWPortableState(
        int formatVersion,
        int step,
        IReadOnlyList<AdamWPortableParameterState> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (formatVersion != CurrentFormatVersion)
            throw new ArgumentException("ADAMW_PORTABLE_FORMAT_VERSION_UNSUPPORTED");
        if (step < 0)
            throw new ArgumentException("ADAMW_PORTABLE_STEP_INVALID");
        if (entries.Count > MaximumEntryCount)
            throw new ArgumentException("ADAMW_PORTABLE_ENTRY_COUNT_INVALID");

        var ownedEntries = entries.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in ownedEntries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (Encoding.UTF8.GetByteCount(entry.Key) > MaximumKeyByteLength)
                throw new ArgumentException("ADAMW_PORTABLE_KEY_LENGTH_INVALID");
            if (!seen.Add(entry.Key))
                throw new ArgumentException("ADAMW_PORTABLE_PARAMETER_DUPLICATE");
        }

        FormatVersion = formatVersion;
        Step = step;
        Entries = Array.AsReadOnly(ownedEntries);
    }

    public int FormatVersion { get; }

    public int Step { get; }

    public IReadOnlyList<AdamWPortableParameterState> Entries { get; }

    // Serialization is deterministic: the same state produces the same bytes,
    // so callers can compare hashes and prove that
    // state read from disk matches the state written.
    public byte[] ToBytes()
    {
        long totalLength = FormatMagic.Length + sizeof(int) + sizeof(int) + sizeof(int);
        foreach (var entry in Entries)
        {
            var keyLength = Encoding.UTF8.GetByteCount(entry.Key);
            totalLength = checked(totalLength + sizeof(int) + keyLength + sizeof(int) +
                (long)entry.Dimensions.Count * sizeof(int) + sizeof(int) +
                (long)entry.FirstMoment.Count * sizeof(float) * 2);
            if (totalLength > MaximumStateBytes)
                throw new ArgumentException("ADAMW_PORTABLE_FRAME_TOO_LARGE");
        }

        var buffer = new byte[checked((int)totalLength)];
        var offset = 0;

        FormatMagic.CopyTo(buffer, offset);
        offset += FormatMagic.Length;

        BinaryPrimitives.WriteInt32LittleEndian(
            buffer.AsSpan(offset, sizeof(int)), FormatVersion);
        offset += sizeof(int);
        BinaryPrimitives.WriteInt32LittleEndian(
            buffer.AsSpan(offset, sizeof(int)), Step);
        offset += sizeof(int);
        BinaryPrimitives.WriteInt32LittleEndian(
            buffer.AsSpan(offset, sizeof(int)), Entries.Count);
        offset += sizeof(int);

        foreach (var entry in Entries)
        {
            var keyBytes = Encoding.UTF8.GetBytes(entry.Key);
            BinaryPrimitives.WriteInt32LittleEndian(
                buffer.AsSpan(offset, sizeof(int)), keyBytes.Length);
            offset += sizeof(int);
            keyBytes.CopyTo(buffer, offset);
            offset += keyBytes.Length;

            BinaryPrimitives.WriteInt32LittleEndian(
                buffer.AsSpan(offset, sizeof(int)), entry.Dimensions.Count);
            offset += sizeof(int);
            foreach (var dimension in entry.Dimensions)
            {
                BinaryPrimitives.WriteInt32LittleEndian(
                    buffer.AsSpan(offset, sizeof(int)), dimension);
                offset += sizeof(int);
            }

            BinaryPrimitives.WriteInt32LittleEndian(
                buffer.AsSpan(offset, sizeof(int)), entry.FirstMoment.Count);
            offset += sizeof(int);

            for (var index = 0; index < entry.FirstMoment.Count; index++)
            {
                BinaryPrimitives.WriteSingleLittleEndian(
                    buffer.AsSpan(offset, sizeof(float)), entry.FirstMoment[index]);
                offset += sizeof(float);
            }

            for (var index = 0; index < entry.SecondMoment.Count; index++)
            {
                BinaryPrimitives.WriteSingleLittleEndian(
                    buffer.AsSpan(offset, sizeof(float)), entry.SecondMoment[index]);
                offset += sizeof(float);
            }
        }

        return buffer;
    }

    // Reading fails closed: any truncated, extra, inconsistent, or
    // foreign-header byte sequence yields null rather than partially assembled
    // state. The caller must stop the path instead of starting
    // training with a fresh optimizer.
    public static AdamWPortableState? FromBytes(ReadOnlySpan<byte> bytes)
        // The previous reading contract is preserved: rejection still returns a null
        // reference. The reason is now available to callers through Read.
        => Read(bytes) is { IsSuccess: true } read ? read.Value : null;

    // Named header rejection: the bytes do not look like AdamW state.
    public const string HeaderInvalidCode = "ADAMW_PORTABLE_HEADER_INVALID";

    // Named rejection for extra bytes at the end of the sequence.
    public const string TrailingBytesCode = "ADAMW_PORTABLE_TRAILING_BYTES";

    // Named rejection for an inconsistent composition of the loaded state.
    public const string StateInvalidCode = "ADAMW_PORTABLE_STATE_INVALID";

    // Named rejection for an oversized byte sequence.
    public const string FrameTooLargeCode = "ADAMW_PORTABLE_FRAME_TOO_LARGE";

    // Reading from disk with a named rejection reason. The second entry path is guarded here:
    // numbers read from disk are checked for finiteness and sign before
    // a state entry is created from them at all.
    public static OperationResult<AdamWPortableState> Read(ReadOnlySpan<byte> bytes)
    {
        // An oversized byte sequence is not parsed at all.
        if (bytes.Length > MaximumStateBytes)
        {
            return OperationResult<AdamWPortableState>.Fail(
                $"набор байтов длиной {bytes.Length} превышает предел состояния оптимизатора",
                FrameTooLargeCode);
        }

        // Read position within the byte sequence.
        var offset = 0;
        // The header specifies the format version, step counter, and entry count.
        if (!TryReadHeader(bytes, ref offset, out var step, out var entryCount))
        {
            return OperationResult<AdamWPortableState>.Fail(
                "заголовок состояния оптимизатора не прочитан: не тот формат, " +
                "обрезанные байты или отрицательный счётчик шага",
                HeaderInvalidCode);
        }

        // Collected state entries; each has already been validated during reading.
        var entries = new List<AdamWPortableParameterState>(entryCount);
        for (var entryIndex = 0; entryIndex < entryCount; entryIndex++)
        {
            // One entry: parameter name, shape, and two accumulated estimates.
            var entry = ReadEntry(bytes, ref offset);
            // Rejection of one entry stops reading the entire state.
            if (!entry.IsSuccess)
            {
                return OperationResult<AdamWPortableState>.Fail(
                    $"запись номер {entryIndex} не прочитана: {entry.ErrorMessage}",
                    entry.ErrorCode);
            }

            // The valid entry that was read becomes part of the state.
            entries.Add(entry.Value!);
        }

        // Extra trailing bytes mean the file is not what it claims to be.
        if (offset != bytes.Length)
        {
            return OperationResult<AdamWPortableState>.Fail(
                $"после последней записи осталось {bytes.Length - offset} лишних байтов",
                TrailingBytesCode);
        }

        try
        {
            // The state composition is checked by the existing constructor.
            return OperationResult<AdamWPortableState>.Ok(
                new AdamWPortableState(CurrentFormatVersion, step, entries));
        }
        catch (ArgumentException exception)
        {
            // An inconsistent composition becomes a named rejection without an exception.
            return OperationResult<AdamWPortableState>.Fail(
                $"состав состояния оптимизатора отвергнут: {exception.Message}",
                StateInvalidCode);
        }
    }

    private static bool TryReadHeader(
        ReadOnlySpan<byte> bytes,
        ref int offset,
        out int step,
        out int entryCount)
    {
        step = 0;
        entryCount = 0;

        var headerLength = FormatMagic.Length + (sizeof(int) * 3);
        if (bytes.Length < headerLength)
            return false;
        if (!bytes.Slice(0, FormatMagic.Length).SequenceEqual(FormatMagic))
            return false;

        offset = FormatMagic.Length;
        var formatVersion = BinaryPrimitives.ReadInt32LittleEndian(
            bytes.Slice(offset, sizeof(int)));
        offset += sizeof(int);
        if (formatVersion != CurrentFormatVersion)
            return false;

        step = BinaryPrimitives.ReadInt32LittleEndian(
            bytes.Slice(offset, sizeof(int)));
        offset += sizeof(int);
        if (step < 0)
            return false;

        entryCount = BinaryPrimitives.ReadInt32LittleEndian(
            bytes.Slice(offset, sizeof(int)));
        offset += sizeof(int);
        if (entryCount < 0 || entryCount > MaximumEntryCount ||
            entryCount > (bytes.Length - offset) / MinimumEntryBytes)
            return false;

        return true;
    }

    // Reads one entry with a named rejection. Numbers are decoded from bytes, but
    // the entry is created only through the validating factory, so an invalid number
    // from disk does not become optimizer state.
    private static OperationResult<AdamWPortableParameterState> ReadEntry(
        ReadOnlySpan<byte> bytes,
        ref int offset)
    {
        // Length of the parameter name in bytes.
        if (!TryReadLength(bytes, ref offset, MaximumKeyByteLength, out var keyLength)
            || keyLength <= 0)
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                "длина имени параметра не прочитана или не положительна",
                HeaderInvalidCode);
        }

        // The entire name must fit within the byte sequence.
        if (bytes.Length - offset < keyLength)
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                "имя параметра выходит за границу набора байтов",
                HeaderInvalidCode);
        }

        // The stable parameter name itself, from the model checkpoint.
        var key = Encoding.UTF8.GetString(bytes.Slice(offset, keyLength));
        offset += keyLength;
        // An empty name cannot bind to a model parameter.
        if (string.IsNullOrEmpty(key))
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                "имя параметра пустое", HeaderInvalidCode);
        }

        // Number of dimensions in the parameter shape.
        if (!TryReadLength(bytes, ref offset, int.MaxValue, out var rank) ||
            rank <= 0 || rank > (bytes.Length - offset) / sizeof(int))
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                $"запись «{key}»: число измерений формы не прочитано",
                HeaderInvalidCode);
        }

        // The parameter shape, by dimension.
        var dimensions = new int[rank];
        for (var index = 0; index < rank; index++)
        {
            dimensions[index] = BinaryPrimitives.ReadInt32LittleEndian(
                bytes.Slice(offset, sizeof(int)));
            offset += sizeof(int);
        }

        // Number of coordinates in one moment; the shape must yield the same number.
        if (!TryReadLength(bytes, ref offset, MaximumMomentLength, out var momentLength)
            || !AdamWPortableParameterState.HasValidShape(dimensions, momentLength))
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                $"запись «{key}»: длина момента не согласована с формой " +
                $"[{string.Join(", ", dimensions)}]",
                AdamWPortableParameterState.EntryShapeInvalidCode);
        }

        // Two moments, four bytes per number, must fit in the remaining bytes.
        var momentBytes = (long)momentLength * sizeof(float);
        if (bytes.Length - offset < momentBytes * 2)
        {
            return OperationResult<AdamWPortableParameterState>.Fail(
                $"запись «{key}»: накопленные оценки градиентов обрезаны",
                HeaderInvalidCode);
        }

        // Accumulated gradient direction by coordinate.
        var firstMoment = new float[momentLength];
        for (var index = 0; index < momentLength; index++)
        {
            firstMoment[index] = BinaryPrimitives.ReadSingleLittleEndian(
                bytes.Slice(offset, sizeof(float)));
            offset += sizeof(float);
        }

        // Accumulated squared-gradient estimate by coordinate.
        var secondMoment = new float[momentLength];
        for (var index = 0; index < momentLength; index++)
        {
            secondMoment[index] = BinaryPrimitives.ReadSingleLittleEndian(
                bytes.Slice(offset, sizeof(float)));
            offset += sizeof(float);
        }

        // Validating factory: the name, lengths, shape, and numbers themselves are checked here,
        // and an invalid entry is simply not created.
        return AdamWPortableParameterState.Create(key, dimensions, firstMoment, secondMoment);
    }

    private static bool TryReadLength(
        ReadOnlySpan<byte> bytes,
        ref int offset,
        int maximum,
        out int length)
    {
        length = 0;
        if (bytes.Length - offset < sizeof(int))
            return false;

        length = BinaryPrimitives.ReadInt32LittleEndian(
            bytes.Slice(offset, sizeof(int)));
        offset += sizeof(int);
        return length >= 0 && length <= maximum;
    }
}

// FIX-OSR: metadata of one portable-state entry — the parameter name, its shape and the
// LENGTHS of both accumulated gradient estimates, without the numbers themselves.
//
// Why a separate type is needed. Saving, continuing a lesson and rolling a step back need
// the accumulated estimates themselves, so those paths keep using
// AdamWPortableParameterState. A caller that needs only the step counter still has to
// prove that the state it reads belongs to the parameters it is bound to, and that proof
// uses names, shapes and lengths alone. This type carries exactly that much, so such a
// caller no longer forces a copy of every accumulated number in order to read one integer.
public sealed class AdamWPortableParameterMetadata
{
    public AdamWPortableParameterMetadata(
        string key,
        IReadOnlyList<int> dimensions,
        int firstMomentLength,
        int secondMomentLength)
    {
        // An empty parameter name binds to nothing after a restart, exactly as in the full entry.
        ArgumentException.ThrowIfNullOrEmpty(key);
        // A missing shape cannot be compared with a live parameter.
        ArgumentNullException.ThrowIfNull(dimensions);
        // Both estimates live on one coordinate grid, so unequal lengths cannot be matched.
        if (firstMomentLength != secondMomentLength)
            throw new ArgumentException("ADAMW_PORTABLE_MOMENT_LENGTH_MISMATCH");
        // The shape is copied at creation so the caller cannot change it after validation.
        var shape = dimensions.ToArray();
        // The same shape-to-length agreement the full entry requires, with the same code.
        if (!AdamWPortableParameterState.HasValidShape(shape, firstMomentLength))
            throw new ArgumentException("ADAMW_PORTABLE_SHAPE_INVALID");

        // The stable parameter name this metadata entry describes.
        Key = key;
        // The owned, read-only shape: no caller shares the array with this entry.
        Dimensions = Array.AsReadOnly(shape);
        // Length of the accumulated gradient direction, without its numbers.
        FirstMomentLength = firstMomentLength;
        // Length of the accumulated squared-gradient estimate, without its numbers.
        SecondMomentLength = secondMomentLength;
    }

    public string Key { get; }

    public IReadOnlyList<int> Dimensions { get; }

    public int FirstMomentLength { get; }

    public int SecondMomentLength { get; }
}

// FIX-OSR: the portable state's header plus per-entry metadata, without the accumulated
// numbers. The composition checks are the ones the full state performs: a supported format
// version, a non-negative step counter, the entry-count bound, the name-length bound and no
// repeated names. This type never participates in saving or restoring: it exists so that
// reading the step counter does not have to build the full state first.
public sealed class AdamWPortableMetadata
{
    public AdamWPortableMetadata(
        int formatVersion,
        int step,
        IReadOnlyList<AdamWPortableParameterMetadata> entries)
    {
        // A missing entry collection is a programming error, not a state rejection.
        ArgumentNullException.ThrowIfNull(entries);
        // A different format version would give the same fields a different meaning.
        if (formatVersion != AdamWPortableState.CurrentFormatVersion)
            throw new ArgumentException("ADAMW_PORTABLE_FORMAT_VERSION_UNSUPPORTED");
        // A negative step counter cannot describe any completed update.
        if (step < 0)
            throw new ArgumentException("ADAMW_PORTABLE_STEP_INVALID");
        // The count is inspected before anything is enumerated, so an oversized collection
        // is rejected without materialising a single entry.
        if (entries.Count > AdamWPortableState.MaximumEntryCount)
            throw new ArgumentException("ADAMW_PORTABLE_ENTRY_COUNT_INVALID");

        // The collection is copied so later changes by the caller cannot alter this object.
        var ownedEntries = entries.ToArray();
        // Names already seen, compared byte by byte as everywhere else in this format.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in ownedEntries)
        {
            // A missing entry cannot describe a parameter.
            ArgumentNullException.ThrowIfNull(entry);
            // An over-long name would not fit the saved format's name field.
            if (Encoding.UTF8.GetByteCount(entry.Key) > AdamWPortableState.MaximumKeyByteLength)
                throw new ArgumentException("ADAMW_PORTABLE_KEY_LENGTH_INVALID");
            // A repeated name would make two entries claim one parameter.
            if (!seen.Add(entry.Key))
                throw new ArgumentException("ADAMW_PORTABLE_PARAMETER_DUPLICATE");
        }

        // The format version these fields are interpreted under.
        FormatVersion = formatVersion;
        // The number of completed optimizer updates: the single value the snapshot asks for.
        Step = step;
        // The owned, read-only entry list.
        Entries = Array.AsReadOnly(ownedEntries);
    }

    public int FormatVersion { get; }

    public int Step { get; }

    public IReadOnlyList<AdamWPortableParameterMetadata> Entries { get; }
}
