// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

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

    // Experiment E-OPT-STEP: the limits are opened inside the assembly, so that the metadata without the m
    // and v arrays are checked by exactly the same values as the full portable state.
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
    {
        if (bytes.Length > MaximumStateBytes)
            return null;
        var offset = 0;
        if (!TryReadHeader(bytes, ref offset, out var step, out var entryCount))
            return null;

        var entries = new List<AdamWPortableParameterState>(entryCount);
        for (var entryIndex = 0; entryIndex < entryCount; entryIndex++)
        {
            if (!TryReadEntry(bytes, ref offset, out var entry) || entry is null)
                return null;
            entries.Add(entry);
        }

        // Extra trailing bytes mean the file is not what it claims to be.
        if (offset != bytes.Length)
            return null;

        try
        {
            return new AdamWPortableState(CurrentFormatVersion, step, entries);
        }
        catch (ArgumentException)
        {
            return null;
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

    private static bool TryReadEntry(
        ReadOnlySpan<byte> bytes,
        ref int offset,
        out AdamWPortableParameterState? entry)
    {
        entry = null;

        if (!TryReadLength(bytes, ref offset, MaximumKeyByteLength, out var keyLength)
            || keyLength <= 0)
        {
            return false;
        }

        if (bytes.Length - offset < keyLength)
            return false;
        var key = Encoding.UTF8.GetString(bytes.Slice(offset, keyLength));
        offset += keyLength;
        if (string.IsNullOrEmpty(key))
            return false;

        if (!TryReadLength(bytes, ref offset, int.MaxValue, out var rank) ||
            rank <= 0 || rank > (bytes.Length - offset) / sizeof(int))
            return false;
        var dimensions = new int[rank];
        for (var index = 0; index < rank; index++)
        {
            dimensions[index] = BinaryPrimitives.ReadInt32LittleEndian(
                bytes.Slice(offset, sizeof(int)));
            offset += sizeof(int);
        }

        if (!TryReadLength(bytes, ref offset, MaximumMomentLength, out var momentLength)
            || !AdamWPortableParameterState.HasValidShape(dimensions, momentLength))
        {
            return false;
        }

        var momentBytes = (long)momentLength * sizeof(float);
        if (bytes.Length - offset < momentBytes * 2)
            return false;

        var firstMoment = new float[momentLength];
        for (var index = 0; index < momentLength; index++)
        {
            firstMoment[index] = BinaryPrimitives.ReadSingleLittleEndian(
                bytes.Slice(offset, sizeof(float)));
            offset += sizeof(float);
        }

        var secondMoment = new float[momentLength];
        for (var index = 0; index < momentLength; index++)
        {
            secondMoment[index] = BinaryPrimitives.ReadSingleLittleEndian(
                bytes.Slice(offset, sizeof(float)));
            offset += sizeof(float);
        }

        try
        {
            entry = new AdamWPortableParameterState(key, dimensions, firstMoment, secondMoment);
        }
        catch (ArgumentException)
        {
            return false;
        }

        return true;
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

// Experiment E-OPT-STEP, the only factor. The metadata of the portable state: the name
// of the parameter, its shape and the lengths of the accumulated estimates, but WITHOUT the m and v arrays themselves.
// This is enough to check the compatibility and to read the step number, and it
// does not transfer the state: the transfer still goes by the full portable codec.
public sealed class AdamWPortableParameterMetadata
{
    public AdamWPortableParameterMetadata(
        string key,
        int[] dimensions,
        int firstMomentLength,
        int secondMomentLength)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(dimensions);
        if (firstMomentLength != secondMomentLength)
            throw new ArgumentException("ADAMW_PORTABLE_MOMENT_LENGTH_MISMATCH");
        var shape = dimensions.ToArray();
        if (!AdamWPortableParameterState.HasValidShape(shape, firstMomentLength))
            throw new ArgumentException("ADAMW_PORTABLE_SHAPE_INVALID");

        Key = key;
        Dimensions = Array.AsReadOnly(shape);
        FirstMomentLength = firstMomentLength;
        SecondMomentLength = secondMomentLength;
    }

    public string Key { get; }

    public IReadOnlyList<int> Dimensions { get; }

    public int FirstMomentLength { get; }

    public int SecondMomentLength { get; }
}

// The header of the portable state without a payload: the format version, the step
// number and the metadata entries. The checks of the header repeat AdamWPortableState,
// including the format version, a non-negative step, the limit on the number of entries, the limit
// on the length of a name in UTF-8 and the ban on repeated names.
public sealed class AdamWPortableMetadata
{
    public AdamWPortableMetadata(
        int formatVersion,
        int step,
        IReadOnlyList<AdamWPortableParameterMetadata> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (formatVersion != AdamWPortableState.CurrentFormatVersion)
            throw new ArgumentException("ADAMW_PORTABLE_FORMAT_VERSION_UNSUPPORTED");
        if (step < 0)
            throw new ArgumentException("ADAMW_PORTABLE_STEP_INVALID");
        if (entries.Count > AdamWPortableState.MaximumEntryCount)
            throw new ArgumentException("ADAMW_PORTABLE_ENTRY_COUNT_INVALID");

        var ownedEntries = entries.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in ownedEntries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (Encoding.UTF8.GetByteCount(entry.Key) > AdamWPortableState.MaximumKeyByteLength)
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

    public IReadOnlyList<AdamWPortableParameterMetadata> Entries { get; }
}
