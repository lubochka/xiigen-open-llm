// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace DatasetPipeline;

/// <summary>
/// Streams batches from a list of .npy shards.
/// Each call to NextBatch returns (inputs, targets) where targets = inputs shifted left by 1.
/// The read-position stride between adjacent batch windows is configured
/// by the fourth constructor argument. By default it equals the window length, so
/// windows are consecutive and do not overlap: with the same number of training updates, this
/// covers more distinct source positions without presenting the same
/// segment repeatedly (the result of experiment 68). The previous behavior — a stride of one
/// token with overlapping windows — remains available through an explicit argument.
/// </summary>
public class DataLoader
{
    private readonly int _batchSize;
    private readonly int _seqLen;
    // How many tokens the read position advances after returning one window.
    // Always positive: a zero constructor argument has already been converted to the window
    // length.
    private readonly int _positionStride;
    private readonly string[] _shardPaths;

    private int _shardIdx;
    private int _pos;
    // Start of the last returned window within the current shard. Minus one
    // means no window has yet been returned from this shard. This
    // number indicates whether the shard's tail is still unread.
    private int _lastWindowStart = -1;
    private ushort[] _current = [];

    public DataLoader(string dataDir, int batchSize, int seqLen, int positionStride = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDir);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seqLen);
        // The stride is checked here, before filesystem access, just like
        // the other arguments. A negative stride is rejected; zero is allowed and
        // means "default stride."
        ArgumentOutOfRangeException.ThrowIfNegative(positionStride);

        if (!Directory.Exists(dataDir))
            throw new DirectoryNotFoundException($"Data directory not found: {dataDir}");

        _batchSize = batchSize;
        _seqLen = seqLen;
        // Zero means the default stride, equal to the window length: adjacent batch
        // windows are consecutive and do not overlap.
        _positionStride = positionStride == 0 ? seqLen : positionStride;
        _shardPaths = Directory
            .EnumerateFiles(dataDir, "*.npy", SearchOption.TopDirectoryOnly)
            .Where(path => StringComparer.Ordinal.Equals(Path.GetExtension(path), ".npy"))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        if (_shardPaths.Length == 0)
            throw new InvalidOperationException($"No .npy shards found in {dataDir}");
        LoadShard(0);
    }

    public (long[,] inputs, long[,] targets) NextBatch()
    {
        var inputs = new long[_batchSize, _seqLen];
        var targets = new long[_batchSize, _seqLen];

        for (int b = 0; b < _batchSize; b++)
        {
            EnsureAvailable(_seqLen + 1);
            for (int t = 0; t < _seqLen; t++)
                inputs[b, t] = _current[_pos + t];
            for (int t = 0; t < _seqLen; t++)
                targets[b, t] = _current[_pos + t + 1];
            // Remember the position from which this window was returned: it determines
            // whether an unread shard tail remains.
            _lastWindowStart = _pos;
            // The read position advances by the configured stride. By default, it
            // equals the window length, so the next window starts where
            // the previous one ended, instead of repeating almost all of it.
            _pos += _positionStride;
        }
        return (inputs, targets);
    }

    private void EnsureAvailable(int needed)
    {
        if (_pos + needed <= _current.Length)
            return;

        // The shard tail is shorter than a window. With a stride equal to the window length,
        // stride-aligned positions do not reach the tail, so its tokens would appear in no
        // window — the same tokens on every pass. We therefore return one
        // final window aligned to the shard's end. Overlap with the previous
        // window is an accepted cost here: one repeated presentation per
        // shard is cheaper than permanently losing tokens.
        int tailAlignedStart = _current.Length - needed;
        if (needed <= _current.Length && tailAlignedStart > _lastWindowStart)
        {
            _pos = tailAlignedStart;
            return;
        }

        for (int inspected = 0; inspected < _shardPaths.Length; inspected++)
        {
            _shardIdx = (_shardIdx + 1) % _shardPaths.Length;
            LoadShard(_shardIdx);
            _pos = 0;

            if (needed <= _current.Length)
                return;
        }

        throw new InvalidDataException(
            $"None of the {_shardPaths.Length} .npy shards contains the required {needed} tokens.");
    }

    private void LoadShard(int idx)
    {
        // Read the entire shard into memory.
        _current = NpyReader.Read(_shardPaths[idx]);
        // Window history from the previous shard does not apply to the new one: tracking
        // of the last returned window starts over, otherwise the new shard's tail
        // might be considered already read.
        _lastWindowStart = -1;
    }
}
