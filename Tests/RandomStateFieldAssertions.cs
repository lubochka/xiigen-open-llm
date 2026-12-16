// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The common contract of comparing the state of the model's random stream.
//
// Why it is needed. A state snapshot is a record with a header and a list of entries,
// one for each installed adapter. The text form of the snapshot (ToString) PRINTS
// only the name of the list's type and not its content: `Entries =
// System.Collections.Generic.List`1[TransformerModel.LlmModelRandomStateEntry]`.
// Therefore a comparison of two snapshots by text sees the header and sees NOTHING
// inside the entries: neither the stream position, nor the seeds, nor the set of keys itself. This is precisely
// "comparing the name of a collection instead of the state", which the fifth
// work of the late transfers plan closes (the section "Check the RNG state and not the name of its
// collection", file 102 of the repair plan of 29 October).
//
// What it compares. The header of the snapshot: the version of the record, the construction of the stream, the fingerprint
// of the topology, the fingerprint of the adapter settings, the step and the number of entries. Each entry:
// the scope of the stream, the seed of the initialization, the dropout seed and the spent
// position of the stream, and on top of that the whole entry, so that a field added to
// the entry later does not pass by the contract silently.
//
// The policy of an entry's identity. An entry is identified by the adapter key
// (`AdapterKey`, the comparison StringComparer.Ordinal) and not by its place in
// the array and not by a reference to the array. The correspondence must be
// one-to-one: a repetition of a key inside either side is by itself a divergence,
// because the identity of an entry is ambiguous in this case; an absent and an extra
// key are named separately. The order of the entries does not govern the comparison: two snapshots with
// one set of keys in a permissible order are considered equal if all
// the fields of each pair are equal.
//
// What it does NOT prove. It trains nothing, does not read from disk and does not claim
// that the spent random trajectory of two runs matched: the equality of the stream
// positions with zero dropout is an equality of the state and not a proof
// of an equal spending of randomness.

namespace LlmFromScratch.Tests;

using TransformerModel;

/// <summary>A comparison of random stream state snapshots by fields and not by text.</summary>
internal static class RandomStateFieldAssertions
{
    /// <summary>
    /// The full list of divergences between two snapshots, one human-readable
    /// line for each. An empty list means equality over the whole contract.
    /// A pure function without assertions: the acceptance of the helper itself uses it too.
    /// </summary>
    public static IReadOnlyList<string> Differences(
        LlmModelRandomStateSnapshot expected,
        LlmModelRandomStateSnapshot actual)
    {
        // The accumulator of divergences: all of them are collected at once and not only the first.
        var differences = new List<string>();

        // The header of the snapshot. The version of the record answers for both sides being
        // described by one and the same structure of fields at all.
        if (expected.FormatVersion != actual.FormatVersion)
            differences.Add(
                $"версия записи: ожидалась {expected.FormatVersion}, получена {actual.FormatVersion}");
        // The construction of the stream is the name of the random number generator itself.
        if (!string.Equals(expected.Algorithm, actual.Algorithm, StringComparison.Ordinal))
            differences.Add(
                $"устройство потока: ожидалось «{expected.Algorithm}», получено «{actual.Algorithm}»");
        // The fingerprint of the topology binds the snapshot to the same form of the model.
        if (!string.Equals(expected.TopologySha256, actual.TopologySha256, StringComparison.Ordinal))
            differences.Add(
                $"отпечаток топологии: ожидался «{expected.TopologySha256}», получен «{actual.TopologySha256}»");
        // The fingerprint of the adapter settings binds the snapshot to the same fine-tuning settings.
        if (!string.Equals(expected.LoraConfigurationSha256, actual.LoraConfigurationSha256, StringComparison.Ordinal))
            differences.Add(
                $"отпечаток настройки адаптеров: ожидался «{expected.LoraConfigurationSha256}»,"
                + $" получен «{actual.LoraConfigurationSha256}»");
        // The training step at which the snapshot is taken.
        if (expected.RandomStateStep != actual.RandomStateStep)
            differences.Add(
                $"шаг снимка: ожидался {expected.RandomStateStep}, получен {actual.RandomStateStep}");
        // The cardinality of the set of entries: an added or removed entry is visible here at once.
        if (expected.Entries.Count != actual.Entries.Count)
            differences.Add(
                $"число записей: ожидалось {expected.Entries.Count}, получено {actual.Entries.Count}");

        // An ambiguous identity is checked before the matching: if a key repeats inside
        // one side, it is no longer possible to match by the key honestly.
        differences.AddRange(DuplicateKeyDifferences("ожидаемом", expected.Entries));
        differences.AddRange(DuplicateKeyDifferences("полученном", actual.Entries));

        // An index from an adapter key to the entry of the received side. A repetition of a key
        // is already named a divergence above, so the last entry is taken here.
        var actualByKey = new Dictionary<string, LlmModelRandomStateEntry>(StringComparer.Ordinal);
        foreach (var entry in actual.Entries)
            actualByKey[entry.AdapterKey] = entry;

        // The set of keys of the expected side: extra keys are found by it afterwards.
        var expectedKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var expectedEntry in expected.Entries)
        {
            // The key is remembered regardless of whether a pair was found.
            expectedKeys.Add(expectedEntry.AdapterKey);
            // There may be no entry with such a key in the received snapshot at all.
            if (!actualByKey.TryGetValue(expectedEntry.AdapterKey, out var actualEntry))
            {
                differences.Add(
                    $"запись ключа адаптера «{expectedEntry.AdapterKey}» отсутствует в полученном состоянии");
                continue;
            }

            // The scope of the stream: to which stream of randomness precisely the adapter is bound.
            if (!string.Equals(expectedEntry.StreamDomain, actualEntry.StreamDomain, StringComparison.Ordinal))
                differences.Add(
                    $"ключ адаптера «{expectedEntry.AdapterKey}», область потока:"
                    + $" ожидалась «{expectedEntry.StreamDomain}», получена «{actualEntry.StreamDomain}»");
            // The seed of the adapter's initialization.
            if (expectedEntry.InitializationSeed != actualEntry.InitializationSeed)
                differences.Add(
                    $"ключ адаптера «{expectedEntry.AdapterKey}», зерно начальной установки:"
                    + $" ожидалось {expectedEntry.InitializationSeed}, получено {actualEntry.InitializationSeed}");
            // The dropout seed: a separate stream of randomness of the same adapter.
            if (expectedEntry.DropoutSeed != actualEntry.DropoutSeed)
                differences.Add(
                    $"ключ адаптера «{expectedEntry.AdapterKey}», зерно отсева:"
                    + $" ожидалось {expectedEntry.DropoutSeed}, получено {actualEntry.DropoutSeed}");
            // The spent position of the stream: how much randomness has already been taken.
            if (expectedEntry.ConsumedCursor != actualEntry.ConsumedCursor)
                differences.Add(
                    $"ключ адаптера «{expectedEntry.AdapterKey}», израсходованная позиция потока:"
                    + $" ожидалась {expectedEntry.ConsumedCursor}, получена {actualEntry.ConsumedCursor}");
            // The insurance of the contract: if the fields named above matched but the entries
            // as a whole did not, it means that a field outside this contract has appeared in the entry.
            if (!expectedEntry.Equals(actualEntry))
                differences.Add(
                    $"запись ключа адаптера «{expectedEntry.AdapterKey}» различается полем,"
                    + " не названным в договоре сравнения");
        }

        // The extra keys of the received side are named separately and by name.
        foreach (var actualEntry in actual.Entries)
            if (!expectedKeys.Contains(actualEntry.AdapterKey))
                differences.Add(
                    $"в полученном состоянии появилась лишняя запись ключа адаптера «{actualEntry.AdapterKey}»");

        return differences;
    }

    /// <summary>
    /// An assertion of the equality of snapshots by fields. All the divergences are shown
    /// by one message, so that a red run names the whole reason at once.
    /// </summary>
    public static void AssertEqual(
        LlmModelRandomStateSnapshot expected,
        LlmModelRandomStateSnapshot actual)
    {
        // First all the divergences are computed, and only then is the decision taken.
        var differences = Differences(expected, actual);
        // An empty list of divergences is precisely equality by the contract.
        if (differences.Count == 0)
            return;
        // A non-empty list gets whole into the failure message.
        Assert.Fail(
            "Состояние случайного потока различается по полям: "
            + string.Join("; ", differences));
    }

    /// <summary>The repeated adapter keys inside one side of the comparison.</summary>
    private static IEnumerable<string> DuplicateKeyDifferences(
        string side,
        IReadOnlyList<LlmModelRandomStateEntry> entries)
        // Grouping by the adapter key: a group longer than one entry is a repetition.
        => entries
            .GroupBy(entry => entry.AdapterKey, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group =>
                $"в {side} состоянии ключ адаптера «{group.Key}» встречается {group.Count()} раз:"
                + " тождество записи неоднозначно");
}
