// ─────────────────────────────────────────────────────────────────────────────
// An explanation of the host of the experiment (this block is not in the product file).
//
// This is a narrow copy of the product loader of the training data
// (02.DatasetPipeline/DataLoader.cs) for arm B of the experiment about the step of advancing
// the position in the pretraining data loader (card number 68, subcase
// number 68.1). The copy is needed because the only factor of the experiment is one line
// inside this class, and changing the product file is forbidden.
//
// The differences of the copy from the product file, exactly five lines:
//   1) the namespace line is a technical one: otherwise two classes with one name
//      would collide in one assembly;
//   2) the added line using DatasetPipeline is a technical one: the reading of the shards
//      is still performed by the product reader of the npy format;
//   3) the name of the class is a technical one;
//   4) the name of the constructor is a technical one;
//   5) THE FACTOR ITSELF: in the product file after one sample is given out
//      the reading position moves by one token (_pos++), here by the whole length
//      of the window (_pos += _seqLen).
//
// The whole rest of the body is copied without changes: the ordinal order of the shards,
// the check of availability, the shift of the target by one token to the right, the transition to the next
// shard. The exact diff is fixed in the file one-factor.diff next to the readings.
// ─────────────────────────────────────────────────────────────────────────────

// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using DatasetPipeline;

namespace P6801Experiment.NarrowCopy;

/// <summary>
/// Streams batches from a list of .npy shards.
/// Each call to NextBatch returns (inputs, targets) where targets = inputs shifted left by 1.
/// </summary>
public class DataLoaderWindowStride
{
    private readonly int _batchSize;
    private readonly int _seqLen;
    private readonly string[] _shardPaths;

    private int _shardIdx;
    private int _pos;
    private ushort[] _current = [];

    public DataLoaderWindowStride(string dataDir, int batchSize, int seqLen)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDir);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seqLen);

        if (!Directory.Exists(dataDir))
            throw new DirectoryNotFoundException($"Data directory not found: {dataDir}");

        _batchSize = batchSize;
        _seqLen = seqLen;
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
            _pos += _seqLen;
        }
        return (inputs, targets);
    }

    private void EnsureAvailable(int needed)
    {
        if (_pos + needed <= _current.Length)
            return;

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

    private void LoadShard(int idx) => _current = NpyReader.Read(_shardPaths[idx]);
}
