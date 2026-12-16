// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using ExperimentsV2;

// What is checked here, in human terms.
//
// This is the transfer of the correction of experiment one hundred and twenty-four, the discriminator contract (a candidate row in
// the shared list of required changes, docs/plans/replanning-possible-diffs/required-changes.md).
// The ground for the permission: an explicit logical error of the diagnostics.
//
// What was wrong, on two sides at once. The former discriminator recognised the contract by
// a LITERAL substring of the base class name: the required name stood as a constant string in the code and
// was compared as a substring with the text of the contract, while the actual one was compared as a substring with the free
// text fields of the package. A substring has two silent troubles. A composite name: a class derived from `BaseServiceAdapter`
// contains the substring `BaseService`, and the discriminator answers "the contract is satisfied" confidently and
// WRONGLY. Renaming: if the contract requires `ProjectService`, the constant `BaseService`
// will never match, and the discriminator answers "not satisfied", again confidently and wrongly, and
// again silently.
//
// What it has become. The required name comes from the runtime contract, the actual one from the list
// of declared base types, and IDENTITIES are compared: an exact match of the name. When one of the
// sides is absent, the answer is an honest "cannot be decided by identities", and a guess does not become an answer.
//
// The trained memory is a signal, not an authority. This requirement is mandatory, and its reason is measured:
// an arm trained on a wrong label reproduced the wrong answer with a confidence of 1.0000. Below
// there is a separate case where the memory speaks wrongly with a confidence of 1.0000, while the decision is still
// right, precisely because the memory is not the only authority.
//
// The former rules are reproduced by functions OF THE INPUT, and the dependence on the input is shown by a second
// input. There was no run: direct build and test run commands are forbidden by the permission policy
// of this environment, I did not launch them and do not call them green.
public sealed class BaseContractIdentityDiscriminatorTests
{
    /// <summary>The required identity of the base type in the historical contract.</summary>
    private const string RequiredBaseService = "BaseService";

    /// <summary>The required identity after the contract was renamed.</summary>
    private const string RequiredProjectService = "ProjectService";

    // ── The former rules, reproduced to prove the redness ───────────

    /// <summary>
    /// The FORMER rule of recognising the actual side: the occurrence of the required name as a substring in
    /// the text. A real function of the input: the answer is computed from the supplied text and the supplied
    /// substring. Reproduced here only for comparison.
    /// </summary>
    private static bool PriorSubstringRecognition(string text, string requiredLiteral)
        => text.Contains(requiredLiteral, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The FORMER rule of the required side: the literal constant `BaseService` was compared
    /// as a substring with the text of the contract, so a renamed contract never matched.
    /// A real function of the input: the answer is computed from the supplied text of the contract.
    /// Reproduced here only for comparison.
    /// </summary>
    private static bool PriorHardcodedRequirementMatches(string contractText)
        => contractText.Contains("BaseService", StringComparison.OrdinalIgnoreCase);

    // ── Case 1: a composite name of the base type ───────────────────────────────────

    [Fact]
    public void CompositeBaseTypeName_FooledThePriorSubstringRule_AndIsRefusedByIdentity()
    {
        // The class is inherited from ANOTHER type, whose name merely contains the required name.
        var observed = new[] { "BaseServiceAdapter" };

        // The former rule answers WRONGLY on the same input: the substring occurs, so "yes".
        Assert.True(PriorSubstringRecognition(observed[0], RequiredBaseService));

        // The current rule answers rightly: there is no match of IDENTITY.
        var verdict = BaseContractIdentityDiscriminator.Decide(RequiredBaseService, observed);
        Assert.False(verdict.Satisfied);
        Assert.Equal(BaseContractIdentityDiscriminator.MissingDecision, verdict.Decision);
        Assert.True(verdict.DecidedByIdentity);

        // The dependence of the former rule on the input: on a name without the required substring its answer is different.
        Assert.False(PriorSubstringRecognition("ProjectService", RequiredBaseService));
    }

    // ── Case 2: a renamed contract ──────────────────────────────────────

    [Fact]
    public void RenamedContract_FooledThePriorHardcodedRequirement_AndIsAnsweredByIdentity()
    {
        // The runtime contract requires a different name, and the class is inherited precisely from it.
        var observed = new[] { "ProjectService" };

        // The former rule answers WRONGLY on the same input: the literal constant is not here,
        // so the requirement was considered non-existent and the losses zero.
        Assert.False(PriorHardcodedRequirementMatches("inherits ProjectService"));
        // The dependence on the input: on the former contract name its answer is different.
        Assert.True(PriorHardcodedRequirementMatches("inherits BaseService"));

        // The current rule answers rightly: the required name is taken from the contract, the identities matched.
        var verdict = BaseContractIdentityDiscriminator.Decide(RequiredProjectService, observed);
        Assert.True(verdict.Satisfied);
        Assert.Equal(BaseContractIdentityDiscriminator.SatisfiedDecision, verdict.Decision);
        Assert.True(verdict.DecidedByIdentity);
    }

    // ── Case 3: the memory answers wrongly with full confidence ─────────────────

    [Fact]
    public void LearnedMemoryWrongWithFullConfidence_DoesNotDecide_AndTheAnswerStaysCorrect()
    {
        // The memory is confident and wrong: it says "the contract is satisfied" with a confidence of 1.0000, although
        // a different type is inherited. This is exactly the case measured by the experiment.
        var wrongMemory = new LearnedCoverageSignal(MemorySaysSatisfied: true, Coverage: 1.0, Confidence: 1.0);
        var observed = new[] { "BaseServiceAdapter" };

        var verdict = BaseContractIdentityDiscriminator.Decide(RequiredBaseService, observed, wrongMemory);

        // The decision is right despite the full confidence of the memory: the identities decided.
        Assert.False(verdict.Satisfied);
        Assert.True(verdict.DecidedByIdentity);
        // The signal of the memory is recorded alongside in full: it is visible to the reader but did not become the answer.
        Assert.True(verdict.LearnedSignal.MemorySaysSatisfied);
        Assert.Equal(1.0, verdict.LearnedSignal.Confidence);
        // The answer of the memory and the answer of the decision are directly opposite, and this is recorded.
        Assert.NotEqual(verdict.LearnedSignal.MemorySaysSatisfied, verdict.Satisfied);

        // The reverse half of the same rule: the memory confidently denies while the identities match,
        // and the decision is still made by identities.
        var denyingMemory = new LearnedCoverageSignal(false, 1.0, 1.0);
        var satisfied = BaseContractIdentityDiscriminator.Decide(
            RequiredBaseService, new[] { "BaseService" }, denyingMemory);
        Assert.True(satisfied.Satisfied);
        Assert.NotEqual(satisfied.LearnedSignal.MemorySaysSatisfied, satisfied.Satisfied);
    }

    // ── Case 4: it cannot be decided by identities, so an honest refusal and not a guess ──────

    [Fact]
    public void WithoutObservedBaseTypes_TheAnswerIsAnHonestRefusal_NotTheMemoryGuess()
    {
        // The list of declared base types was not observed, while the memory confidently says "satisfied".
        var confidentMemory = new LearnedCoverageSignal(true, 1.0, 1.0);

        var verdict = BaseContractIdentityDiscriminator.Decide(RequiredBaseService, null, confidentMemory);

        // The answer is an honest "cannot be decided", and the guess of the memory did not become the answer.
        Assert.Equal(BaseContractIdentityDiscriminator.UndecidableDecision, verdict.Decision);
        Assert.Equal(BaseContractIdentityDiscriminator.ObservationMissingErrorCode, verdict.ErrorCode);
        Assert.False(verdict.DecidedByIdentity);
        Assert.False(verdict.Satisfied);
        // But the signal is preserved: the reader sees that the memory spoke and with what confidence.
        Assert.True(verdict.LearnedSignal.MemorySaysSatisfied);

        // And when the contract did not name the required name, there is also an honest refusal with its own code.
        var noRequirement = BaseContractIdentityDiscriminator.Decide("   ", new[] { "BaseService" });
        Assert.Equal(BaseContractIdentityDiscriminator.UndecidableDecision, noRequirement.Decision);
        Assert.Equal(BaseContractIdentityDiscriminator.RequirementMissingErrorCode, noRequirement.ErrorCode);
    }

    // ── Case 5: the normalization of identity is named and checked ──────────────────────

    [Fact]
    public void IdentityNormalization_IgnoresNamespaceAndGenerics_ButNotCase()
    {
        // A namespace qualification does not change the identity: the type name is the same.
        Assert.True(BaseContractIdentityDiscriminator
            .Decide(RequiredBaseService, new[] { "AgentInfrastructure.BaseService" }).Satisfied);

        // A qualification by generic parameters does not either: `BaseService<T>` is the same base contract.
        Assert.True(BaseContractIdentityDiscriminator
            .Decide(RequiredBaseService, new[] { "BaseService<TDomain>" }).Satisfied);

        // But the letter case DOES change the identity: type names in this language differ by case, and
        // "baseservice" is not the same type.
        Assert.False(BaseContractIdentityDiscriminator
            .Decide(RequiredBaseService, new[] { "baseservice" }).Satisfied);

        // The former substring rule would have answered "yes" here on all three inputs, including
        // the last: it compared without regard to case and without the boundaries of the name.
        Assert.True(PriorSubstringRecognition("baseservice", RequiredBaseService));
    }

    // ── Case 6: the positive control of an ordinary match ──────────────────

    [Fact]
    public void PlainMatchingBaseType_IsSatisfiedByIdentity_AndThePriorRuleAgreedHere()
    {
        var observed = new[] { "SomeOther", "BaseService" };

        // The positive control: on an honest input the former and the current rule agree, and
        // the edit does not break this case.
        Assert.True(PriorSubstringRecognition(observed[1], RequiredBaseService));

        var verdict = BaseContractIdentityDiscriminator.Decide(RequiredBaseService, observed);
        Assert.True(verdict.Satisfied);
        Assert.True(verdict.DecidedByIdentity);
        Assert.Equal(string.Empty, verdict.ErrorCode);
    }
}
