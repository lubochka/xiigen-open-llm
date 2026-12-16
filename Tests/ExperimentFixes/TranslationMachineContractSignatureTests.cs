// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using TranslationDomain;

// What is checked here, in human terms.
//
// What was wrong. The optimistic locking change added to the measurement of quality a third
// argument, the number of the state version that the caller was going to measure. The argument was optional
// and stood last, so it looked safe. But the measurement of quality is a MEMBER of the contract
// of a learning machine, and in C# a method with an extra argument does NOT implement an interface member: it is the signature
// itself that must match and not only the name. The translation machine stopped satisfying the contract, and the
// translation domain stopped compiling.
//
// Why the breakage reached the branch. The translation domain has no build signal from the experiments: the projects of the experiments
// do not build it, while direct commands for building and running the tests are forbidden by the permission policy. So
// the divergence of the signature from the contract could not be seen by a single permitted command.
//
// What it became. The member of the contract returned to the declared signature: the evaluation set and the cancellation token.
// The check of the version lives in a separately named method `EvaluateAtVersionAsync` and not in an overload by
// the number of arguments: optional arguments together with overloads give an ambiguity of the call.
//
// How this check catches precisely this class of breakage. The first check ASSIGNS the machine to a variable
// of the contract type and calls all five members through it. Such an assignment does not compile if the
// implementation diverged from the contract by even one argument, one type or the order of the arguments.
// So a divergence falls on the build of the TEST PROJECT, which refers to the translation domain, and
// does not stay unnoticed until a foreign project. Before this repair the file would not have compiled at all.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of the project,
// and I did not bypass the ban with an intermediary shell.
public sealed class TranslationMachineContractSignatureTests
{
    // A cancelled cancellation token: all five members check the cancellation as their FIRST action, so they can be
    // called through the contract without changing a single quantity of the state and without training anything.
    private static CancellationToken AlreadyCancelled => new(canceled: true);

    // A non-empty evaluation set of the ordinary form: one held-out row with a question and the right answer.
    private static LearningEvaluationSet<TranslationDomain> HeldOutSet()
        => new(
            "eval-translation-contract",
            TranslationMachine.DomainTag,
            [new LearningEvaluationItem("item-1", "cat", "кот")]);

    // ── Check 1: the machine satisfies the contract, and each member is called through it ──

    [Fact]
    public async Task TheMachineIsAssignableToTheContract_AndEveryMemberIsCallableThroughIt()
    {
        // Here is the trap itself: an assignment to a variable of the contract type. If even one member
        // diverges in the name, the number of arguments, their order, the type of an argument or the return type, this line
        // will not compile, and the divergence will be visible on the build of the tests.
        ILearningMachine<TranslationDomain> contract = new TranslationMachine();

        // The first member: training a batch. The batch argument is not used, because the cancellation is checked
        // before it; this is visible by the first line of the method body.
        var trained = await contract.TrainBatchAsync(null!, AlreadyCancelled);
        Assert.False(trained.IsSuccess);
        Assert.Equal("CANCELLED", trained.ErrorCode);

        // The second member: the measurement of quality. Exactly two arguments, the evaluation set and the cancellation token.
        var measured = await contract.EvaluateAsync(HeldOutSet(), AlreadyCancelled);
        Assert.False(measured.IsSuccess);
        Assert.Equal("CANCELLED", measured.ErrorCode);

        // The third member: the export of the state.
        var exported = await contract.ExportAsync(AlreadyCancelled);
        Assert.False(exported.IsSuccess);
        Assert.Equal("CANCELLED", exported.ErrorCode);

        // The fourth member: the load of the state. The export argument is not used before the check
        // of the cancellation either, so an empty reference is safe here and loads nothing.
        var imported = await contract.ImportAsync(null!, AlreadyCancelled);
        Assert.False(imported.IsSuccess);
        Assert.Equal("CANCELLED", imported.ErrorCode);

        // The fifth member: getting the orchestrator.
        var orchestrator = await contract.GetOrchestratorAsync(AlreadyCancelled);
        Assert.False(orchestrator.IsSuccess);
        Assert.Equal("CANCELLED", orchestrator.ErrorCode);
    }

    // ── Check 2: the named version has moved ahead, the measurement does not begin ──

    [Fact]
    public async Task NamedVersionEvaluation_RefusesWhenTheNamedVersionIsNotThePublishedOne()
    {
        // An ordinary untrained machine and its current published version.
        var machine = new TranslationMachine();
        // A version that does not exist is named: one more than the published one.
        var versionThatIsNotPublished = machine.CurrentStateVersion + 1;

        // A measurement with a named foreign version does not begin at all.
        var refused = await machine.EvaluateAtVersionAsync(HeldOutSet(), versionThatIsNotPublished);

        // The refusal comes as an ordinary envelope with a named code, not as an exception.
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationMachine.MeasuredVersionChangedErrorCode, refused.ErrorCode);
        // No unfit measurement is given out.
        Assert.Null(refused.Value);
        // The state did not shift: a refusal before the measurement publishes nothing.
        Assert.Equal(versionThatIsNotPublished - 1, machine.CurrentStateVersion);
    }

    // ── Check 3: the positive control, green before and after the repair ──

    [Fact]
    public async Task NamedVersionEvaluation_WithThePublishedVersion_AgreesWithThePlainContractCall()
    {
        // One and the same untrained machine answers two calls in a row.
        var machine = new TranslationMachine();
        // Exactly the version that is published now is named.
        var publishedVersion = machine.CurrentStateVersion;

        // A call with the current version named passes the check of the version and measures.
        var named = await machine.EvaluateAtVersionAsync(HeldOutSet(), publishedVersion);
        // A call of the contract member without a named version is the former path of the former callers.
        var plain = await machine.EvaluateAsync(HeldOutSet());

        // Both are successful: naming the current version forbids nothing.
        Assert.True(named.IsSuccess, named.ErrorMessage);
        Assert.True(plain.IsSuccess, plain.ErrorMessage);
        // Both give one and the same answer: the delegation does not change the behaviour of the former callers.
        Assert.Equal(plain.Value!.RowsEvaluated, named.Value!.RowsEvaluated);
        Assert.Equal(plain.Value!.Accuracy, named.Value!.Accuracy);
        Assert.Equal(plain.Value!.PassesGate, named.Value!.PassesGate);
        Assert.Equal(plain.Value!.GateNote, named.Value!.GateNote);
        // The state version did not shift: a measurement without a trained part publishes nothing.
        Assert.Equal(publishedVersion, machine.CurrentStateVersion);
    }
}
