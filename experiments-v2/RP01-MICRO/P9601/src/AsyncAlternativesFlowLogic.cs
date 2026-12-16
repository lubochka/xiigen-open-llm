// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The only new logic of the ninety-sixth experiment: the experimental flow
// "two trained alternatives + one resolving choice" (passport P96-PRIMARY-01,
// subcase "sequential against parallel alternatives", denoted in the card
// as P96.1; the check profile "sequence of the actions of the unit and
// the flow", the subject topic is orchestration).
//
// What does NOT lie here. There is no copy of the trainable memory of nearest neighbours here:
// the passport requires the real `Native KnnLogicalUnit`, so the product project
// is attached by a reference, and only the sequence of calls of the product is carried over as a copy
// (the file and the lines of the source are named in the inventory of fingerprints). This file does not touch
// the word-piece vocabulary, the neighbour index and the choice of the neighbour.
//
// What lies here. Three schemes of executing two branches, one deterministic
// resolving choice and the meters. EXACTLY one factor differs between the schemes,
// the way of launching the two branches, while the data, the lessons, the panel, the threshold of confidence,
// the number of neighbours, the width of the vector and the resolving choice itself match.

namespace P9601Experiment;

using System.Diagnostics;
using AgentInfrastructure.Logical;

// The answer of the trained unit: the route, the steps and the mark of the provider of the branch.
// A record of three strings: the values are independent and immutable, there are no nested
// mutable collections. This is the form of the answer that the passport calls
// "otherwise independent immutable values".
public sealed record OrchestrationPlan(string Route, string Steps, string Provider);

// The way of launching the two branches is the only differing factor of the experiment.
public enum FlowScheme
{
    // Arm A: both branches are called one after the other in the same thread of execution.
    Sequential = 0,

    // Arm B the way it is usually written: every branch goes into the thread pool through
    // Task.Run under a concurrency limiter of 2, then both are awaited together.
    ParallelOffloaded = 1,

    // Arm B after the correction: the same contract "we wait for both branches" and the same
    // resolving choice, but without handing the work over to the thread pool when a branch
    // completed synchronously.
    ParallelSyncFastPath = 2
}

// The outcome of one branch: who answered, with what, in which thread and how long it took.
public sealed record BranchOutcome(
    string BranchId,
    string Provider,
    bool Valid,
    string? ErrorCode,
    string? Route,
    string? Steps,
    double Confidence,
    string[] EvidenceIds,
    int Cost,
    int ManagedThreadId,
    double WallMs);

// The outcome of one access of the flow: what the resolving choice chose and what was observed.
public sealed record FlowOutcome(
    string Scheme,
    string Stage,
    string InputId,
    string Input,
    string GoldRoute,
    bool FlowValid,
    string? FlowErrorCode,
    string? ChosenProvider,
    string? ChosenRoute,
    string? ChosenSteps,
    bool ChosenRouteMatchesGold,
    bool BothBranchRoutesEqual,
    bool AllBranchRoutesMatchGold,
    bool StepsEquallyValid,
    int BranchesStarted,
    int BranchesAwaited,
    int LostBranches,
    int MaxObservedConcurrency,
    bool SyncFastPathUsed,
    double WallMs,
    BranchOutcome[] Branches);

// The experimental flow: two independent trained alternatives and one
// deterministic resolving choice over their actual answers.
public sealed class AsyncAlternativesFlow
{
    // The first alternative. The value null means "there is no trained instance":
    // the product memory of nearest neighbours has a private constructor, there is nothing
    // to create an empty unit with, so the cold observation is expressed exactly this way.
    private readonly KnnLogicalUnit<string, OrchestrationPlan>? _branchOneUnit;

    // The second alternative, with the same meaning of the value null.
    private readonly KnnLogicalUnit<string, OrchestrationPlan>? _branchTwoUnit;

    // The concurrency limiter of 2 is created once per flow and not per every
    // access: otherwise the cost of its creation would be measured and not the factor.
    private readonly SemaphoreSlim _concurrencyGate = new(2, 2);

    // How many branches are now inside the body of a branch. It is needed to MEASURE whether
    // the branches overlapped each other and not to take it on trust.
    private int _activeBranches;

    // The largest simultaneous number of branches over the current access of the flow.
    private int _maxObservedConcurrency;

    // How many times the body of a branch was executed in total (including the cold observations).
    public int BranchExecutionCount { get; private set; }

    // How many times the trained memory of nearest neighbours was actually asked.
    public int NativeQueryCount { get; private set; }

    // How many times the absence of a trained instance was observed.
    public int ColdObservationCount { get; private set; }

    // How many times the resolving choice received both branches and chose one of them.
    public int ArbiterDecisionCount { get; private set; }

    // The flow is assembled around two alternatives; both can be absent.
    public AsyncAlternativesFlow(
        KnnLogicalUnit<string, OrchestrationPlan>? branchOneUnit,
        KnnLogicalUnit<string, OrchestrationPlan>? branchTwoUnit)
    {
        _branchOneUnit = branchOneUnit;
        _branchTwoUnit = branchTwoUnit;
    }

    // One access of the flow over one task of the panel.
    public async Task<FlowOutcome> ExecuteAsync(
        FlowScheme scheme,
        string stage,
        string runId,
        string inputId,
        string input,
        string goldRoute)
    {
        // The concurrency counter is measured within one access.
        _maxObservedConcurrency = 0;
        Volatile.Write(ref _activeBranches, 0);

        // The sign that the fast path of synchronous completion really worked.
        var syncFastPathUsed = false;

        // The clock of one access of the flow.
        var flowClock = Stopwatch.StartNew();

        BranchOutcome first;
        BranchOutcome second;

        if (scheme == FlowScheme.Sequential)
        {
            // Arm A. Both branches one after the other: the second begins after the first.
            first = await RunBranchAsync(_branchOneUnit, "branch-1", "A", runId, inputId, input).ConfigureAwait(false);
            second = await RunBranchAsync(_branchTwoUnit, "branch-2", "B", runId, inputId, input).ConfigureAwait(false);
        }
        else if (scheme == FlowScheme.ParallelOffloaded)
        {
            // Arm B the way it is usually written. Every branch goes into the thread pool under
            // a concurrency limiter of 2, then both are awaited together.
            var firstTask = Task.Run(() => RunGatedBranchAsync(_branchOneUnit, "branch-1", "A", runId, inputId, input));
            var secondTask = Task.Run(() => RunGatedBranchAsync(_branchTwoUnit, "branch-2", "B", runId, inputId, input));

            // The contract "we wait for both branches" is fulfilled literally: none is lost.
            await Task.WhenAll(firstTask, secondTask).ConfigureAwait(false);
            first = firstTask.Result;
            second = secondTask.Result;
        }
        else
        {
            // Arm B after the correction. The branches are launched by the same call but without
            // handing over to the thread pool. The product method of executing a unit
            // completes synchronously (it returns an already ready task), so
            // the actual state of the task is checked here and not an assumption.
            var firstTask = RunBranchAsync(_branchOneUnit, "branch-1", "A", runId, inputId, input);
            var secondTask = RunBranchAsync(_branchTwoUnit, "branch-2", "B", runId, inputId, input);

            if (firstTask.IsCompletedSuccessfully && secondTask.IsCompletedSuccessfully)
            {
                // Both branches are already completed: an extra joint wait is not created.
                syncFastPathUsed = true;
                first = firstTask.Result;
                second = secondTask.Result;
            }
            else
            {
                // If at least one branch is really asynchronous, the contract "we wait for both"
                // is kept by an ordinary joint wait.
                await Task.WhenAll(firstTask, secondTask).ConfigureAwait(false);
                first = firstTask.Result;
                second = secondTask.Result;
            }
        }

        flowClock.Stop();

        // The resolving choice. It is one and the same in all schemes.
        var branches = new[] { first, second };
        var valid = branches.Where(branch => branch.Valid).ToArray();

        // Exactly equally valid steps are the condition of the passport for a choice by the provider.
        var stepsEquallyValid = valid.Length == 2
            && string.Equals(valid[0].Steps, valid[1].Steps, StringComparison.Ordinal);

        // There must be no lost branches: both branches are awaited in every scheme.
        var lostBranches = branches.Length - (valid.Length + branches.Count(branch => !branch.Valid));

        if (valid.Length == 0)
        {
            // Not a single valid alternative: the refusal is named by the first code of a branch
            // and is not considered a right answer. A refusal does not turn into zero accuracy.
            return new FlowOutcome(
                scheme.ToString(), stage, inputId, input, goldRoute,
                false, first.ErrorCode ?? second.ErrorCode, null, null, null,
                false, false, false, stepsEquallyValid,
                branches.Length, branches.Length, lostBranches,
                _maxObservedConcurrency, syncFastPathUsed,
                flowClock.Elapsed.TotalMilliseconds, branches);
        }

        // Among the valid answers the smallest cost is chosen; the cost fields
        // equal zero and are not counted by time, so the tie is resolved
        // by the identifier of the branch, which matches "the lexicographically smaller
        // provider at equally valid steps" (branch-1 is provider A).
        var chosen = valid
            .OrderBy(branch => branch.Cost)
            .ThenBy(branch => branch.BranchId, StringComparer.Ordinal)
            .First();

        ArbiterDecisionCount++;

        return new FlowOutcome(
            scheme.ToString(), stage, inputId, input, goldRoute,
            true, null, chosen.Provider, chosen.Route, chosen.Steps,
            string.Equals(chosen.Route, goldRoute, StringComparison.Ordinal),
            valid.Length == 2 && string.Equals(valid[0].Route, valid[1].Route, StringComparison.Ordinal),
            valid.Length == 2 && valid.All(branch => string.Equals(branch.Route, goldRoute, StringComparison.Ordinal)),
            stepsEquallyValid,
            branches.Length, branches.Length, lostBranches,
            _maxObservedConcurrency, syncFastPathUsed,
            flowClock.Elapsed.TotalMilliseconds, branches);
    }

    // A branch under the concurrency limiter: it is needed only by arm B.
    private async Task<BranchOutcome> RunGatedBranchAsync(
        KnnLogicalUnit<string, OrchestrationPlan>? unit,
        string branchId,
        string provider,
        string runId,
        string inputId,
        string input)
    {
        await _concurrencyGate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await RunBranchAsync(unit, branchId, provider, runId, inputId, input).ConfigureAwait(false);
        }
        finally
        {
            _concurrencyGate.Release();
        }
    }

    // The body of one branch. The actual overlap of the branches is measured here too.
    private async Task<BranchOutcome> RunBranchAsync(
        KnnLogicalUnit<string, OrchestrationPlan>? unit,
        string branchId,
        string provider,
        string runId,
        string inputId,
        string input)
    {
        // The entry into the body of a branch: the observed number of simultaneous branches is updated.
        var active = Interlocked.Increment(ref _activeBranches);
        ObserveConcurrency(active);

        var branchClock = Stopwatch.StartNew();
        try
        {
            BranchExecutionCount++;

            if (unit is null)
            {
                // A cold observation. A trained instance does not exist:
                // the product memory has a private constructor, and creating a fake
                // that returns the reference is forbidden. There is no access to the neighbour search.
                ColdObservationCount++;
                branchClock.Stop();
                return new BranchOutcome(
                    branchId, provider, false, "NO_TRAINED_UNIT", null, null, 0.0,
                    [], 0, Environment.CurrentManagedThreadId, branchClock.Elapsed.TotalMilliseconds);
            }

            // The envelope of the request to the unit is copied by the fields of the product record.
            // The predicate features are NOT passed into the request at all, so the right
            // answer cannot get into the vector of the request.
            var request = new LogicalUnitRequest<string>(
                runId,
                "p9601-alternative",
                "orchestration-plan-reader",
                "orchestration",
                input,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>());

            // A real access to the trained memory of nearest neighbours.
            NativeQueryCount++;
            var result = await unit.ExecuteAsync(request).ConfigureAwait(false);
            branchClock.Stop();

            if (!result.IsSuccess)
            {
                // A standard refusal of the product is kept as a refusal and not as a zero.
                return new BranchOutcome(
                    branchId, provider, false, result.ErrorCode, null, null, 0.0,
                    [], 0, Environment.CurrentManagedThreadId, branchClock.Elapsed.TotalMilliseconds);
            }

            var answer = result.Value!;
            return new BranchOutcome(
                branchId,
                provider,
                true,
                null,
                answer.Output.Route,
                answer.Output.Steps,
                answer.Confidence,
                answer.EvidenceIds,
                // The cost field equals zero by the passport and is not counted by time.
                0,
                Environment.CurrentManagedThreadId,
                branchClock.Elapsed.TotalMilliseconds);
        }
        finally
        {
            Interlocked.Decrement(ref _activeBranches);
        }
    }

    // Remember the largest observed number of simultaneous branches.
    private void ObserveConcurrency(int active)
    {
        while (true)
        {
            var current = Volatile.Read(ref _maxObservedConcurrency);
            if (active <= current)
                return;
            if (Interlocked.CompareExchange(ref _maxObservedConcurrency, active, current) == current)
                return;
        }
    }
}
