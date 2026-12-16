// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AutonomousLearning;

using AgentInfrastructure;
using ContinuousLearning;

// ReplayBuffer stores past training examples and mixes them with new data.
// E43 keeps the final training batch at roughly 70% new and 30% replay.
public sealed class ReplayBuffer : BaseService
{
    public const float ReplayRatio = 0.3f;

    // Keep replay memory bounded across long autonomous learning sessions.
    public const int DefaultMaxCapacity = 4096;

    private readonly List<TrainingExample> _buffer = [];
    private readonly Random _rng;
    private readonly int _maxCapacity;

    public ReplayBuffer(ISessionStorage storage, int? seed = null, int maxCapacity = DefaultMaxCapacity) : base(storage)
    {
        _rng = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        _maxCapacity = Math.Max(1, maxCapacity);
    }

    public int Count => _buffer.Count;

    public void Add(TrainingExample example)
    {
        ArgumentNullException.ThrowIfNull(example);
        // Keep the new lesson in insertion order before choosing which older lesson no longer fits.
        _buffer.Add(example);
        // Shed one stored lesson at a time until the shared memory is back inside its hard capacity.
        while (_buffer.Count > _maxCapacity)
            _buffer.RemoveAt(IndexOfLessonToDropWhenSharedBufferOverflows());
    }

    // Overflow keeps the last lesson of a domain that would otherwise vanish.
    // A domain that still has an earlier extra loses that extra first.
    // When every domain already has only one lesson, the oldest lesson leaves, because capacity stays binding.
    private int IndexOfLessonToDropWhenSharedBufferOverflows()
    {
        // Tally lessons by domain name so two domains are not treated as one shared prefix.
        var lessonsPerDomain = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var stored in _buffer)
        {
            // This stored lesson belongs to its own domain and increases only that domain's count.
            var seen = lessonsPerDomain.TryGetValue(stored.Domain, out var count) ? count : 0;
            lessonsPerDomain[stored.Domain] = seen + 1;
        }

        // The first extra, in insertion order, is the lesson a repeated domain can spare.
        for (var index = 0; index < _buffer.Count; index++)
        {
            // A domain with more than one lesson can give up this older copy and still keep a later one.
            if (lessonsPerDomain[_buffer[index].Domain] > 1)
            {
                // This is the oldest spare lesson, so it is the one removed.
                return index;
            }
        }

        // No domain has a spare lesson, so the oldest lesson is the one that must leave.
        return 0;
    }

    public IReadOnlyList<TrainingExample> Sample(IReadOnlyList<TrainingExample> newExamples)
    {
        ArgumentNullException.ThrowIfNull(newExamples);
        if (_buffer.Count == 0 || newExamples.Count == 0)
            return newExamples;

        var requestedDomains = new HashSet<string>(
            newExamples.Select(static example => example.Domain),
            StringComparer.Ordinal);
        var eligibleIndices = Enumerable.Range(0, _buffer.Count)
            .Where(index => requestedDomains.Contains(_buffer[index].Domain))
            .ToArray();
        if (eligibleIndices.Length == 0)
            return newExamples;

        var replayCount = (int)Math.Round(newExamples.Count * ReplayRatio / (1f - ReplayRatio));
        replayCount = Math.Min(replayCount, eligibleIndices.Length);

        for (int i = 0; i < replayCount; i++)
        {
            var j = _rng.Next(i, eligibleIndices.Length);
            (eligibleIndices[i], eligibleIndices[j]) = (eligibleIndices[j], eligibleIndices[i]);
        }

        var replayed = eligibleIndices.Take(replayCount)
            .Select(idx => _buffer[idx])
            .ToList();

        return newExamples.Concat(replayed).ToList();
    }
}
