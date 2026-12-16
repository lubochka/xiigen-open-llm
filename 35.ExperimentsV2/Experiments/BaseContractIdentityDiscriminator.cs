// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

// The discriminator of the base type contract: a comparison of IDENTITIES instead of recognising by a substring.
//
// The purpose: the transfer of the correction of experiment one hundred and twenty-four (a candidate row in the shared list
// of required changes, docs/plans/replanning-possible-diffs/required-changes.md). The ground
// for the permission is an explicit logical error of the diagnostics.
//
// WHAT EXACTLY IS BROKEN, on two sides at once. The former discriminator recognised the contract by a LITERAL
// substring of the base class name: the required name stood in the code as a constant string and was compared
// as a substring with the text of the contract, while the actual one was compared as a substring with the free text fields
// of the package. A substring has two troubles, and both are silent:
//
// The first is a composite name. A class inherited from `BaseServiceAdapter` contains the substring
// `BaseService`, so the discriminator answers "the contract is satisfied" confidently and WRONGLY: there is no
// such inheritance.
//
// The second is a renaming. If the contract requires `ProjectService`, the literal constant
// `BaseService` will never match, and the discriminator answers "the contract is not satisfied" or "there are
// no losses", again confidently and wrongly, and silently at that: no loud error arises.
//
// WHAT IT HAS BECOME. The required name comes from the runtime contract, the actual one from the list
// of declared base types, and IDENTITIES are compared: an exact match of the name and not an occurrence
// of a substring. When one of the sides is absent, the discriminator honestly answers "cannot be decided
// by identities" and does NOT replace the answer with a guess.
//
// THE TRAINED MEMORY IS A SIGNAL AND NOT AN AUTHORITY. This requirement is mandatory, and here is its reason,
// measured by the experiment: an arm trained on a wrong label reproduced the wrong answer with
// a confidence of 1.0000. So confidence cannot be a threshold of trust, and the trained memory cannot
// be the only authority over the answer. Here it enters the decision only as a signal
// of coverage and confidence: it is recorded in the verdict, is visible to the reader and NEVER overrides
// the comparison of identities. When the identities cannot be compared, the signal does not become an answer either:
// the honest "cannot be decided" becomes the answer.
public static class BaseContractIdentityDiscriminator
{
    /// <summary>The contract is satisfied: the required identity is found among the declared base types.</summary>
    public const string SatisfiedDecision = "BASE_CONTRACT_SATISFIED";

    /// <summary>The contract is not satisfied: the required identity is not among the declared base types.</summary>
    public const string MissingDecision = "BASE_CONTRACT_MISSING";

    /// <summary>It cannot be decided by identities: one of the sides of the comparison is absent.</summary>
    public const string UndecidableDecision = "BASE_CONTRACT_UNDECIDABLE_BY_IDENTITY";

    /// <summary>The required identity is not named by the runtime contract.</summary>
    public const string RequirementMissingErrorCode = "BASE_CONTRACT_REQUIREMENT_NOT_DECLARED";

    /// <summary>The list of declared base types was not observed.</summary>
    public const string ObservationMissingErrorCode = "BASE_CONTRACT_BASE_TYPES_NOT_OBSERVED";

    // Decide decides by identities and records the signal of the trained memory alongside without giving it
    // authority over the answer.
    //
    // requiredBaseTypeIdentity is the required name from the runtime contract.
    // observedBaseTypeIdentities are the actual declared base types from the parser.
    // learnedSignal is the signal of the trained memory: its own answer, coverage and confidence.
    public static BaseContractVerdict Decide(
        string? requiredBaseTypeIdentity,
        IReadOnlyList<string>? observedBaseTypeIdentities,
        LearnedCoverageSignal? learnedSignal = null)
    {
        var signal = learnedSignal ?? LearnedCoverageSignal.Absent; // The absence of a signal is also a state.

        if (string.IsNullOrWhiteSpace(requiredBaseTypeIdentity))
            // The contract did not name the required identity: there is nothing to decide by identities with.
            return new BaseContractVerdict(
                false, UndecidableDecision, RequirementMissingErrorCode, signal, false,
                "договор времени работы не назвал требуемый базовый тип: сравнение личностей невозможно");

        if (observedBaseTypeIdentities is null || observedBaseTypeIdentities.Count == 0)
            // There is no list of declared base types: there is nothing to compare with, and a guess does not become an answer.
            return new BaseContractVerdict(
                false, UndecidableDecision, ObservationMissingErrorCode, signal, false,
                "список объявленных базовых типов не наблюдался: по личностям решить нельзя, " +
                "сигнал обученной памяти ответом не становится");

        // A comparison of IDENTITIES: an exact match of the name and not an occurrence of a substring. It is precisely here
        // that both former troubles die: a composite name no longer matches, and a renaming
        // stops being invisible, because the required name is taken from the contract and not from
        // a constant string in the code.
        var satisfied = observedBaseTypeIdentities.Any(observed =>
            string.Equals(Identity(observed), Identity(requiredBaseTypeIdentity), StringComparison.Ordinal));

        return new BaseContractVerdict(
            satisfied,                                   // The answer is decided by identities.
            satisfied ? SatisfiedDecision : MissingDecision, // The named decision.
            string.Empty,                                // There is no refusal code: the decision took place.
            signal,                                      // The signal of the trained memory is recorded alongside.
            true,                                        // The decision is taken by a comparison of identities.
            satisfied
                ? "требуемый базовый тип найден среди объявленных по точному совпадению личности"
                : "требуемого базового типа среди объявленных нет: совпадения личности не найдено");
    }

    // Identity brings the name of a base type to a comparable identity.
    //
    // What the normalization includes and why exactly this. Leading and trailing spaces are removed and the namespace
    // qualification is dropped: the identity of a type is its name and not the path to it. The generic
    // parameters are dropped together with the brackets, because `BaseService<T>` and `BaseService` are
    // one and the same base contract with a different qualification. The letter case is NOT ignored: type names in
    // this language differ by case, and "baseservice" is not the same type.
    private static string Identity(string name)
    {
        var trimmed = (name ?? string.Empty).Trim();          // Leading and trailing spaces do not change the identity.
        var withoutGenerics = trimmed.Split('<')[0];          // The qualification by generic parameters is dropped.
        var lastDot = withoutGenerics.LastIndexOf('.');       // The boundary of the namespace qualification.
        return lastDot >= 0 && lastDot + 1 < withoutGenerics.Length
            ? withoutGenerics[(lastDot + 1)..]                // The name of the type itself remains.
            : withoutGenerics;                                // There was no qualification: the name as it is.
    }
}

/// <summary>
/// The signal of the trained memory: its own answer, coverage and confidence. It enters the verdict
/// as an observation and has NO authority over the decision, exactly because the experiment measured a wrong answer
/// with a confidence of 1.0000.
/// </summary>
public sealed record LearnedCoverageSignal(
    bool MemorySaysSatisfied,  // What the trained memory answers by itself.
    double Coverage,           // The share of coverage that the memory claims.
    double Confidence)         // The confidence of the memory; it is not a threshold of trust.
{
    /// <summary>There is no signal: the memory says nothing, and this is a separate state.</summary>
    public static LearnedCoverageSignal Absent { get; } = new(false, 0.0, 0.0);
}

/// <summary>The verdict of the discriminator of the base type contract.</summary>
public sealed record BaseContractVerdict(
    bool Satisfied,                    // Whether the contract is satisfied by identities.
    string Decision,                   // The named decision: satisfied, not satisfied, cannot be decided.
    string ErrorCode,                  // The reason code when it cannot be decided; otherwise an empty string.
    LearnedCoverageSignal LearnedSignal, // The signal of the trained memory recorded alongside the decision.
    bool DecidedByIdentity,            // Whether it is decided by a comparison of identities and not by something else.
    string Human);                     // The human explanation of the decision.
