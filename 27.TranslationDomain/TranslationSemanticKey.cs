// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

// What this does, in plain terms.
//
// Each learned translation lesson has a working key: a structural address string such as
// "IMPERATIVE_V|ADD_OP|VALIDATE_CHECK". Training stores the lesson under this key, and
// ordinary reads look it up with the same key. The key must depend ONLY on the text's meaning and structure.
//
// The previous defect: in exact-pair mode, the training-batch builder appended a suffix
// containing the training-pair number, such as "<address>|PAIR:<pair number>", and only THEN appended verified
// grammatical tags such as "|RULE:TENSE=PAST". The pair number thus ended up inside
// the working key. Writers stored lessons under a key WITH the number, while readers searched WITHOUT
// it, because ordinary reads have no pair number available. A lesson stored with that number
// could never be found.
//
// Why this is wrong: a lesson's provenance is not the text's meaning. Two semantically identical strings from
// different training pairs received different keys, while the same string without a lesson received a third. Also,
// another pair's number in the key diverted the ordinary direction into a branch without a confidence
// threshold, effectively allowing foreign provenance to cancel the threshold.
//
// The current behavior: the working key is canonical and contains no provenance segments. Lesson
// provenance lives in a separate training-row field. This calculator is the sole place that
// removes provenance segments from keys. It serves two callers: the batch builder,
// which constructs new keys in canonical form immediately, and the loader, which converts keys from an OLD saved
// checkpoint into canonical form during loading.
//
// Deliberate exclusions: this calculator selects no words, holds no dictionaries, and makes no translation
// decisions. It only computes a structural address, as required by the prohibition on determinism in the
// translation subject. It touches no other key segments and preserves their order.
public static class TranslationSemanticKey
{
    // SchemaVersion identifies the working-key format. Version 1 allowed a provenance
    // segment; version 2 uses a canonical key with provenance in a separate field.
    // The loader needs this number to distinguish old saved memory from new memory.
    public const int SchemaVersion = 2;

    // LegacySchemaVersion identifies the previous key format, in which the training-pair number
    // could appear inside the working key.
    public const int LegacySchemaVersion = 1;

    // ProvenanceSegmentPrefix marks the beginning of a provenance segment within a key.
    // Only that segment is removed; everything else stays in place.
    public const string ProvenanceSegmentPrefix = "PAIR:";

    // SegmentSeparator separates the segments of a working key.
    private const char SegmentSeparator = '|';

    // Canonicalize returns the key without provenance segments, preserving all other segments
    // in their original order. A provenance segment is removed whether it precedes or follows
    // grammatical tags: simply truncating "everything after the pair number" would destroy
    // verified tags, because the batch builder appends them after that number.
    public static string Canonicalize(string? semanticKey)
    {
        // An empty key has nothing to canonicalize: return an empty string rather than throw.
        if (string.IsNullOrEmpty(semanticKey))
            return string.Empty;

        // Fast exit: a key without provenance segments is already canonical,
        // so return the same string instance without rebuilding it.
        if (!CarriesProvenance(semanticKey))
            return semanticKey;

        // Split the key at the separator; preserve empty segments because
        // changing their count would change the address.
        var segments = semanticKey.Split(SegmentSeparator);

        // Retain only segments that are not provenance, in their original order.
        var keptSegments = segments.Where(segment => !IsProvenanceSegment(segment));

        // Rejoin the segments with the same separator to obtain the canonical key.
        return string.Join(SegmentSeparator, keptSegments);
    }

    // CarriesProvenance reports whether the key contains at least one provenance segment.
    // The loader uses this to recognize saved memory written with the previous key format.
    public static bool CarriesProvenance(string? semanticKey)
    {
        // An empty key has no provenance.
        if (string.IsNullOrEmpty(semanticKey))
            return false;

        // Check each entire segment, not a substring: "PAIR:" inside another
        // segment must not be treated as provenance.
        return semanticKey.Split(SegmentSeparator).Any(IsProvenanceSegment);
    }

    // ExtractProvenance returns training-pair numbers from a legacy key in their
    // original order. The loader needs this when migrating old memory so provenance
    // is moved to its own field rather than lost.
    public static IReadOnlyList<string> ExtractProvenance(string? semanticKey)
    {
        // An empty key has no provenance: return an empty list.
        if (string.IsNullOrEmpty(semanticKey))
            return [];

        // For each provenance segment, take the text following its prefix.
        return semanticKey
            .Split(SegmentSeparator)
            .Where(IsProvenanceSegment)
            .Select(segment => segment[ProvenanceSegmentPrefix.Length..])
            .ToList();
    }

    // DeriveSchemaVersion derives the key format FROM THE DATA, not its declaration.
    //
    // Why this is needed: a declared format can be wrong. A legacy key containing
    // a provenance segment can easily be labeled canonical. The only reliable
    // value is therefore derived from the key contents: a provenance segment means the legacy
    // format; its absence means canonical. The declared version is checked against this derived value.
    public static int DeriveSchemaVersion(string? semanticKey)
        // A provenance segment within the key indicates the legacy format and nothing else.
        => CarriesProvenance(semanticKey) ? LegacySchemaVersion : SchemaVersion;

    // Compose builds a working key from a canonical address, removing provenance if the input uses
    // the legacy format. This is the single entry point for writers,
    // preventing each writer from constructing keys in its own way.
    public static string Compose(string? structuralAddress)
        // Constructing a canonical key is the same as canonicalization: the formats have no other differences.
        => Canonicalize(structuralAddress);

    // IsProvenanceSegment reports whether ONE key segment is a provenance segment.
    private static bool IsProvenanceSegment(string segment)
        // Use exact ordinal comparison, matching the comparison of keys in memory; case
        // must remain unchanged, or write and read addresses would diverge again.
        => segment.StartsWith(ProvenanceSegmentPrefix, StringComparison.Ordinal);
}
