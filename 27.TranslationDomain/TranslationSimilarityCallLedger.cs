// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

// Use the operation-result envelope from core: the translation domain references 00.Core, and
// same-named envelopes from other assemblies must not be mixed.
using AgentInfrastructure;

// This file contains a ledger of actual token-similarity calls and the categories
// that distinguish those calls. Why it exists: cost used to be an expected count
// added by the consumer in advance, and a repeated actual call for the same pair was
// not counted. The ledger counts only calls that actually occurred.
//
// Responsibility boundaries that must be preserved:
//  - the ledger computes no similarity and affects no result value; it only counts;
//  - the ledger is optional: when it is not supplied, no counters are touched and there
//    is no counting overhead at all;
//  - the ledger is passed explicitly rather than kept in hidden shared state, so two
//    independent measurements cannot count each other's calls.

// TranslationSimilarityCallCategory names the purpose of one actual similarity call.
// Categories are separate because the same similarity operation can support different decisions,
// and combining them into one count loses the meaning of the cost.
public enum TranslationSimilarityCallCategory
{
    // ADMISSION is a call deciding whether to admit a pair for training (the nearest repeat in history).
    ADMISSION = 0,

    // GRID is a call filling a comparison grid, where a table rather than one decision is computed.
    GRID = 1,

    // ORACLE is a verification call used to manually check the expected count.
    ORACLE = 2,

    // EDGE is a call for a boundary case, such as an empty string or a single token.
    EDGE = 3
}

// TranslationSimilarityCallLedger records actual token-similarity calls.
// It answers two distinct questions previously conflated in one count:
// how many times similarity was actually called, and how many distinct pairs were compared.
// A repeated call for the same pair increases the call count but NOT the distinct-pair count.
//
// This ledger is designed for one execution thread: it is created for one measurement,
// passed into that measurement's calls, and read afterward.
public sealed class TranslationSimilarityCallLedger
{
    // _callsByCategory stores the actual call count separately for each purpose category.
    private readonly Dictionary<TranslationSimilarityCallCategory, int> _callsByCategory = new();

    // _distinctPairKeys stores keys of already compared pairs to distinguish a new pair from a repeat.
    // Keys use exact ordinal comparison; the similarity owner handles token normalization.
    private readonly HashSet<string> _distinctPairKeys = new(StringComparer.Ordinal);

    // TotalCalls is the total number of actual similarity calls recorded by this ledger.
    public int TotalCalls { get; private set; }

    // DistinctPairCount is the number of distinct compared pairs; repeated calls do not change it.
    public int DistinctPairCount => _distinctPairKeys.Count;

    // UnknownCategoryErrorCode is the rejection code for a category the ledger does not recognize.
    // A separate code lets the reader distinguish "no such category" from any other
    // reason without mistaking it for a measured result.
    public const string UnknownCategoryErrorCode = "SIMILARITY_CALL_CATEGORY_UNKNOWN";

    // CallsFor returns the actual call count for one purpose category.
    //
    // Why return an operation-result envelope instead of a number? Zero already means
    // "there were no calls in this NAMED category." In this language, any number can be cast
    // to an enum value, so the reader can request a category that does not
    // exist. Previously, this produced a confident zero, silently turning an unknown
    // into a definite answer. This is the same error avoided by the search receipt
    // when it distinguishes "not measured" from measured zero. The same fix applies here: an unnamed
    // category receives a rejection, while a named category succeeds with its count, including an honest zero.
    public OperationResult<int> CallsFor(TranslationSimilarityCallCategory category)
    {
        // An unnamed enum value asks about an unknown category, not a measurement,
        // and must not receive a number as its answer.
        if (!Enum.IsDefined(category))
            return OperationResult<int>.Fail(
                "Ведомость не знает такой категории назначения вызова, поэтому числа у неё нет.",
                UnknownCategoryErrorCode);

        // A named category returns its count; zero here is an honest measured zero.
        return OperationResult<int>.Ok(CountFor(category));
    }

    // CountFor privately reads a counter without an envelope. The call-recording hot path uses it,
    // so recording cost is unchanged: one dictionary lookup with no additional
    // allocation. Category-name validation is unnecessary here: only values supplied
    // by the similarity owner reach this method.
    private int CountFor(TranslationSimilarityCallCategory category)
        // Read the category counter; return zero if this category has not been called.
        => _callsByCategory.TryGetValue(category, out var calls) ? calls : 0;

    // Record accounts for one actual similarity call that has occurred.
    // Only the similarity owner can call it: the consumer must not populate the ledger,
    // or the old defect would return: an expected count instead of actual calls.
    internal void Record(
        TranslationSimilarityCallCategory category,
        IReadOnlySet<string> firstTokenSet,
        IReadOnlySet<string> secondTokenSet)
    {
        // The total counter increases for every actual call, including repeats of the same pair.
        TotalCalls++;

        // The category counter increases by the same one call. Reading uses the private path without an envelope,
        // so the recording hot path retains exactly its previous cost.
        _callsByCategory[category] = CountFor(category) + 1;

        // The pair key combines the two side keys in a stable order because
        // similarity is symmetric: comparing A with B and B with A is the same pair.
        _distinctPairKeys.Add(BuildPairKey(firstTokenSet, secondTokenSet));
    }

    // BuildPairKey constructs a stable key for a pair of token sets without runtime hashing.
    // Runtime string hashes may differ between processes, so the key is built from
    // the tokens themselves: identical sets always produce identical keys in every run.
    private static string BuildPairKey(IReadOnlySet<string> firstTokenSet, IReadOnlySet<string> secondTokenSet)
    {
        // One side's key consists of its tokens in strict order, joined by the token separator.
        var firstSideKey = BuildSideKey(firstTokenSet);

        // The second side's key uses the same rule.
        var secondSideKey = BuildSideKey(secondTokenSet);

        // Order the sides relative to each other so argument order does not create
        // a second "new" pair for the same comparison.
        return string.CompareOrdinal(firstSideKey, secondSideKey) <= 0
            ? firstSideKey + "\u001e" + secondSideKey
            : secondSideKey + "\u001e" + firstSideKey;
    }

    // BuildSideKey constructs a stable key for one token set.
    private static string BuildSideKey(IReadOnlySet<string> tokenSet)
        // An empty set is a legal comparison side, so its key is empty but defined.
        => tokenSet is null
            ? string.Empty
            // Sort tokens using exact ordinal ordering and join them with the token separator.
            : string.Join("\u001f", tokenSet.OrderBy(token => token, StringComparer.Ordinal));
}
