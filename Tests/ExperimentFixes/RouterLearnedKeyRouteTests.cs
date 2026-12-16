// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TrainableRouter;
using TrainableRouter.Contracts;
using TrainableRouter.Training;

// What is checked here, in human terms.
//
// This is the targeted acceptance of the transfer "the names of languages and technologies are written and looked up the same way"
// (work item R03 of the transfer registry, change code FIX-KR; the card is file 49 "the same
// spelling of a learned routing key" in the folder of fixes from the experiments). The mechanism in the product
// is already accepted and is not changed here by a single character: the reader applies the same two spelling replacements that
// the writer applied, from the writer's own constants and in the same order
// (26.TrainableRouter/Training/BaselineKeywordCandidateGenerator.cs, method ScoreAsync,
// lines 37–39; the writer's constants are in RoutingProfileTrainer.cs, line 17, applied by the writer
// in lines 96–97).
//
// What was missing. The experiment measured all this in its own test bench: it assembled the recogniser and the routing
// flow on its own side and looked at its answer. To the product recipient, the routing flow
// 26.TrainableRouter/Training/TrainableRoutingFlow.cs, not one of these observations got through.
// So nobody showed that on a restored saved memory the product's ordinary route
// brings a request to the right executor, that the guard of the authority role stays alive meanwhile, and what
// happens at the boundary where a learned word stands inside another word.
//
// So the acceptance goes through the actual recipient. The memory is taken from disk ready
// (Tests/Fixtures/ExperimentFixes/v1/RouterLearnedKey01/trained-profiles.json is a copy of the profiles
// field from the saved results of the experiment), training is not launched even once, and all
// the expected values are written here by hand as verbatim constants. Not one expected value is
// taken from the object under check.
//
// Which numbers are confirmed by the run and which are read from the saved evidence.
// Read from the product source: the ordinary route allows a choice only with a confidence of no less than
// 0.40 and a score gap of no less than 0.05 (26.TrainableRouter/Models/RoutingModels.cs: the fields are declared
// in lines 28–29, the values are set in line 32). These two numbers are repeated below as verbatim
// constants, and a separate check compares that the product has not changed them.
// Read from the saved results of the experiment: the arm with the replacements answers all four requests
// correctly with a confidence of 0.44, the arm without the replacements refuses on two user spellings with
// a confidence of 0.20, and the untrained memory gives a confidence of 0.01
// (experiments-v2/RP01-MICRO/KR01/results/A.json and B.json, sections "before" and "after").
// Confirmed by the run of these checks: everything that is asserted below.
//
// The boundary of a substring match must be read, otherwise the acceptance will come out overrated.
// The baseline scorer looks for a learned word by SIMPLE SUBSTRING CONTAINMENT, without word boundaries
// (BaselineKeywordCandidateGenerator.cs, line 59: text.Contains(keyword)). This is its limit and not
// semantic correctness. The baseline scorer is not declared a full trained routing
// here, and it reports its own authority role as a baseline one and not as a trained one; this is
// checked below.
//
// There are two checks of this boundary in the file, and they are built differently; they must not be confused.
//
// The check of a SINGLE match still fixes the observed behaviour as it is: a learned
// word standing inside a foreign one ("dotnet" inside "dotnetty", "manual" inside "manuals") gives one
// match; the confidence of 0.32 is below the ordinary route's threshold of 0.40, so no route is chosen;
// but at the top of the candidate list stands precisely the executor whose learned key is hidden inside the
// foreign word, and its score equals one and not zero. What holds the refusal is the confidence threshold and not
// the score gap, and this is checked separately.
//
// The check of TWO invented words does NOT fix the direction of the decision any more, neither "must choose an
// executor" nor "must refuse". Its former edition required a specific executor, a score of
// 2 and a confidence of 0.44, that is, it obliged the product to repeat a false match as the norm, although
// right next to that it called this an undesirable limit; this inner contradiction is removed. Now it
// asserts only what the product must observe on ANY input: the decision is consistent with
// itself, the authority role stays a baseline one, and with a knowledge edge the evidence is present with one of the two
// reason codes declared by the product.
//
// The actual observed values of both invented inputs, that is, which executor is chosen, what
// score comes out and what confidence, are recorded in the evidence of this work, the file
// "наблюдение-ложных-совпадений.md" ("observation of false matches") in the directory
// artifacts/fbe/R03-ROUTER-FALSE-MATCH-UNPIN/attempt-0001, and are marked there as an OBSERVATION and not as
// a requirement.
public sealed class RouterLearnedKeyRouteTests
{
    // The identifying name of the fixture with the saved learned memory.
    private const string FixtureId = "RouterLearnedKey01";

    // The two executors between which the route chooses: code and documentation.
    private const string CodeExecutorId = "code";
    private const string DocsExecutorId = "docs";

    // The authority role that the baseline scorer must report about itself: a baseline generator
    // of candidates and not a trained unit. The string is written by hand, the product is not asked for it.
    private const string BaselineAuthorityRole = "baseline_candidate_generator";

    // Another role from the same closed vocabulary: a trained knowledge edge unit. It is legitimate by
    // itself, but for THIS flow it is inadmissible, and this is precisely what the guard checks.
    private const string TrainedEdgeAuthorityRole = "trained_edge_unit";

    // The refusal code with which the flow meets a scorer with a foreign authority role.
    private const string AuthorityRoleRefusalCode = "ROUTING_SCORER_AUTHORITY_ROLE_INVALID";

    // The reason of the "knowledge edge" refusal when the confidence is below the threshold.
    private const string ConfidenceBelowThresholdReason = "ROUTING_CONFIDENCE_BELOW_THRESHOLD";

    // The confidence threshold and the smallest score gap of the ordinary route. They are read from the product
    // source and written here by hand; a separate check at the end of the file compares that the product
    // has not changed them, otherwise the meaning of all the numbers below would quietly drift.
    private const double MinimumRoutingConfidence = 0.40;
    private const double MinimumScoreGap = 0.05;

    // The confidence with two matched learned words: the initial 0.20 plus twice 0.12.
    // This is exactly the number that the saved results of the experiment recorded for all four right answers.
    private const double ConfidenceWhenTwoLearnedKeysMatch = 0.44;

    // The confidence with one matched word: 0.20 plus 0.12. Below the threshold of 0.40, that is, one
    // match is not enough to choose a route.
    private const double ConfidenceWhenOneLearnedKeyMatches = 0.32;

    // The confidence when there is no learned memory at all: the profile is not found, and the scorer reports
    // the smallest value. This is exactly the number recorded by the section "before training" in the evidence of the experiment.
    private const double ConfidenceWithoutAnyLearnedMemory = 0.01;

    // The score with two matches and with a complete miss. The score is the number of matched learned words.
    private const double ScoreWhenTwoLearnedKeysMatch = 2;
    private const double ScoreWhenOneLearnedKeyMatches = 1;
    private const double ScoreWhenNothingMatches = 0;

    // The size of the saved learned memory in compact form, in bytes. It is read from the field
    // "profileUtf8Bytes" of both arms of the experiment and written here by hand.
    private const int SavedLearnedMemoryCompactByteCount = 426;

    // The reference to the source of the lesson inside the profiles themselves: it shows which experiment learned them.
    private const string LessonSourceRef = "KN-ROUTER-LEARNED-KEY-01";

    // ── Assertion one: the ordinary route brings the historical requests to their executors ──

    // The four requests of the experiment go through the product routing flow on the restored
    // saved memory. Each must reach its own reference executor without a refusal, with the same
    // confidence of 0.44 that the experiment recorded, and with a baseline (not trained) authority role.
    [Theory]
    [InlineData("C# .NET", CodeExecutorId)]
    [InlineData(".NET C#", CodeExecutorId)]
    [InlineData("csharp dotnet", CodeExecutorId)]
    [InlineData("manual guide", DocsExecutorId)]
    public async Task RestoredLearnedMemory_RoutesEveryHistoricalQueryToItsOwnGoldExecutor(
        string query, string goldExecutorId)
    {
        var decision = await RouteThroughProductFlowAsync(SavedLearnedMemory(), query);

        // The confidence is compared FIRST deliberately: if the mechanism ever breaks, the run
        // log will show the observed number itself and not only the refusal flag. The value is a historical one,
        // character for character.
        Assert.Equal(ConfidenceWhenTwoLearnedKeysMatch, decision.Confidence);

        // There is no "knowledge edge" refusal: the route is chosen.
        Assert.False(decision.KnowledgeEdge);
        Assert.Null(decision.KnowledgeEdgeEvidence);

        // It is precisely the reference executor of this request that is chosen.
        Assert.Equal(goldExecutorId, decision.ChosenUnitId);

        // The authority of the choice stayed a baseline one: this scorer does not call itself a trained unit.
        Assert.Equal(BaselineAuthorityRole, decision.AuthorityRole);

        // The score gap is also the one that the experiment recorded: two matches against zero in the neighbour.
        Assert.NotNull(decision.ScoreGap);
        Assert.Equal(goldExecutorId, decision.ScoreGap!.TopUnitId);
        Assert.Equal(ScoreWhenTwoLearnedKeysMatch, decision.ScoreGap.TopScore);
        Assert.Equal(ScoreWhenNothingMatches, decision.ScoreGap.SecondScore!.Value);
        Assert.True(decision.ScoreGap.MeetsMinimumScoreGap);
    }

    // ── Assertion two: the gap being closed ──

    // This is the very gap for the sake of which the transfer was done. The user writes the names of technologies
    // the way they are written in life, "C# .NET" and ".NET C#", while the lesson is recorded in the memory in the service
    // spelling "csharp" and "dotnet". Before the change the reader did not look for the spelling that
    // the writer had recorded, and both of these requests received a refusal. Now both must reach the code executor,
    // and the order of the words in the request does not matter.
    [Fact]
    public async Task UserSpellingOfCSharpAndDotNet_ReachesTheCodeExecutorInEitherWordOrder()
    {
        var memory = SavedLearnedMemory();

        foreach (var userSpelling in new[] { "C# .NET", ".NET C#" })
        {
            var decision = await RouteThroughProductFlowAsync(memory, userSpelling);

            // The confidence is compared first for the same reason: a breakage must name a number.
            Assert.Equal(ConfidenceWhenTwoLearnedKeysMatch, decision.Confidence);
            Assert.True(decision.Confidence >= MinimumRoutingConfidence);

            // The route is chosen, and it is the code executor.
            Assert.False(decision.KnowledgeEdge);
            Assert.Equal(CodeExecutorId, decision.ChosenUnitId);

            // Both learned words are recognised: the score equals two and not one.
            Assert.Equal(ScoreWhenTwoLearnedKeysMatch, decision.ScoreGap!.TopScore);
        }
    }

    // ── Assertion three: the guard of the authority role is alive ──

    // The flow must refuse a scorer that does not call itself a baseline candidate generator.
    // Both entries are checked: the direct scoring of candidates and the ordinary route. There are two forgeries: the role
    // of a trained unit, foreign but legitimate by itself, and an empty role. The forged scorer lives
    // inside this file and does not get into the product.
    [Fact]
    public async Task ScorerThatClaimsAnotherAuthorityRole_IsRefusedByBothEntryPoints()
    {
        foreach (var foreignRole in new[] { TrainedEdgeAuthorityRole, string.Empty })
        {
            var flow = new TrainableRoutingFlow(
                new ScorerWithForeignAuthorityRole(foreignRole),
                new UnusedDecisionLog());

            // The direct scoring of candidates refuses with the named code.
            var scored = await flow.ScoreAsync(Ask("C# .NET"));
            Assert.False(scored.IsSuccess);
            Assert.Equal(AuthorityRoleRefusalCode, scored.ErrorCode);

            // The ordinary route refuses with the same code: the refusal is not lost on the way.
            var routed = await flow.RouteAsync(Ask("C# .NET"));
            Assert.False(routed.IsSuccess);
            Assert.Equal(AuthorityRoleRefusalCode, routed.ErrorCode);
        }
    }

    // ── Assertion four: an empty memory refuses and does not give out a foreign route ──

    // With an empty memory dictionary not one profile is found. The flow must return the refusal "knowledge
    // edge" and not name a single executor. A foreign route "just in case" would be
    // the most dangerous behaviour here, so the absence of a chosen executor is checked directly.
    [Fact]
    public async Task EmptyLearnedMemory_RefusesWithKnowledgeEdgeAndNamesNoExecutor()
    {
        var decision = await RouteThroughProductFlowAsync(
            new Dictionary<string, UnitScoringProfile>(), "C# .NET");

        // The "knowledge edge" refusal is set, and not one executor is chosen.
        Assert.True(decision.KnowledgeEdge);
        Assert.Null(decision.ChosenUnitId);

        // The reason of the refusal is a confidence below the threshold, and it is named explicitly.
        Assert.NotNull(decision.KnowledgeEdgeEvidence);
        Assert.Equal(ConfidenceBelowThresholdReason, decision.KnowledgeEdgeEvidence!.ReasonCode);

        // The confidence equals the smallest one: this is exactly the number recorded by the section "before training" of the experiment's evidence.
        Assert.Equal(ConfidenceWithoutAnyLearnedMemory, decision.Confidence);
        Assert.True(decision.Confidence < MinimumRoutingConfidence);

        // Both candidates came back without a topic and a role: there is no memory of them at all.
        Assert.Equal(2, decision.RankedCandidates.Length);
        Assert.All(decision.RankedCandidates, candidate =>
        {
            Assert.Equal("unknown", candidate.UnitRole);
            Assert.Equal("unknown", candidate.DomainTag);
            Assert.Equal(ScoreWhenNothingMatches, candidate.Score);
        });
    }

    // ── Assertion five: the boundary of a substring match ──

    // The baseline scorer still counts a learned word standing INSIDE another word as
    // a match: "dotnetty" contains "dotnet", "manuals" contains "manual". This is the observed
    // behaviour and not the desired one. Here one match gives a confidence of 0.32, while the threshold of the ordinary
    // route is 0.40, so a route is still not chosen. What holds it is precisely the confidence
    // threshold and not the score gap: the gap is in fact sufficient, and this is checked separately,
    // so as not to consider the protection stronger than it is.
    [Theory]
    [InlineData("dotnetty", CodeExecutorId)]
    [InlineData("manuals", DocsExecutorId)]
    public async Task LearnedKeyInsideAnotherWord_CountsAsAMatchButOneHitStaysBelowTheConfidenceFloor(
        string queryWithoutAnyRealTechnologyName, string executorWhoseKeyIsContained)
    {
        var decision = await RouteThroughProductFlowAsync(
            SavedLearnedMemory(), queryWithoutAnyRealTechnologyName);

        // No route is chosen: the "knowledge edge" refusal.
        Assert.True(decision.KnowledgeEdge);
        Assert.Null(decision.ChosenUnitId);
        Assert.Equal(ConfidenceBelowThresholdReason, decision.KnowledgeEdgeEvidence!.ReasonCode);

        // THE NAMED LIMIT: a substring match did take place after all. At the top of the list stands the
        // executor whose learned word is hidden inside a foreign one, and its score equals one and not
        // zero. This is the limit of the baseline scorer, visible right in the assertion.
        Assert.Equal(executorWhoseKeyIsContained, decision.ScoreGap!.TopUnitId);
        Assert.Equal(ScoreWhenOneLearnedKeyMatches, decision.ScoreGap.TopScore);
        Assert.Equal(ConfidenceWhenOneLearnedKeyMatches, decision.Confidence);

        // What held the refusal is the confidence threshold and not the score gap: the gap fulfils the requirement.
        Assert.True(decision.Confidence < MinimumRoutingConfidence);
        Assert.True(decision.ScoreGap.MeetsMinimumScoreGap);
        Assert.True(decision.ScoreGap.ScoreGap >= MinimumScoreGap);
    }

    // Two invented words that merely CONTAIN the learned keys are the boundary of the baseline
    // scorer and not names of technologies. The scorer looks for a learned word by SIMPLE SUBSTRING CONTAINMENT,
    // without word boundaries (BaselineKeywordCandidateGenerator.cs, line 59), so "dotnetty"
    // contains "dotnet", "csharpy" contains "csharp", "manuals" contains "manual", and "guidelines"
    // contains "guide". The baseline scorer is not able to tell a real name of a technology from a word that
    // merely contains it.
    //
    // So the direction of the product's decision on such words is NOT FIXED here: neither "must
    // choose an executor" nor "must refuse". The former edition required a specific
    // executor, a score of 2 and a confidence of 0.44, that is, it obliged the product to repeat a false
    // match as the norm, although right there it called this an undesirable limit. This inner
    // contradiction is removed.
    //
    // Both inputs stay as TWO separate rows of data: otherwise one of the two false matches
    // would disappear from the observation. What is asserted is only what the product must observe on ANY
    // input: the decision is consistent with itself, the authority role stays a baseline one, and with a knowledge edge
    // the evidence is present with one of the two declared reason codes.
    //
    // The actual observed values, that is, which executor is chosen, what score comes out,
    // what confidence and what authority role, are recorded in the evidence of this work, the file
    // "наблюдение-ложных-совпадений.md" ("observation of false matches") in the directory
    // artifacts/fbe/R03-ROUTER-FALSE-MATCH-UNPIN/attempt-0001, and are marked there as an observation and
    // not as a requirement.
    [Theory]
    [InlineData("dotnetty csharpy")] // An invented word containing both learned keys of the code route.
    [InlineData("manuals guidelines")] // An invented word containing both learned keys of the documentation route.
    public async Task WordsThatMerelyContainTheLearnedKeys_KeepTheDecisionSelfConsistentAndTheAuthorityBaseline(
        string queryWithoutAnyRealTechnologyName) // The second parameter is removed together with the requirement on the direction of the decision.
    {
        var decision = await RouteThroughProductFlowAsync(
            SavedLearnedMemory(), queryWithoutAnyRealTechnologyName);

        // Invariant one: the decision is consistent with itself. An executor is named if and only
        // if there is no knowledge edge. BOTH sides of the equivalence are checked, so
        // the assertion does not become empty with either outcome, neither on a choice nor on a refusal.
        if (decision.KnowledgeEdge)
        {
            // A knowledge edge is set, so no executor must be named at all. "Take the first
            // candidate just in case" is that very dangerous behaviour that is forbidden.
            Assert.Null(decision.ChosenUnitId);

            // Invariant three: with a knowledge edge the evidence is present, and its reason code is one of
            // the two declared by the product in TrainableRoutingFlow.cs, lines 193-196. The second code
            // is written here verbatim, and the product is not asked for it.
            Assert.NotNull(decision.KnowledgeEdgeEvidence);
            Assert.Contains(
                decision.KnowledgeEdgeEvidence!.ReasonCode,
                new[] { ConfidenceBelowThresholdReason, "ROUTING_SCORE_GAP_BELOW_THRESHOLD" });
        }
        else
        {
            // There is no knowledge edge, so an executor must be named by a non-empty string. WHICH
            // executor exactly is not fixed here: this is the removed requirement.
            Assert.NotNull(decision.ChosenUnitId);
            Assert.NotEmpty(decision.ChosenUnitId);
        }

        // Invariant two: the authority role stays a baseline one on any input. The scorer does not call itself
        // a trained unit even when a false match brought it points.
        Assert.Equal(BaselineAuthorityRole, decision.AuthorityRole);
    }

    // ── Assertion six: the product entry of the flow as a logic unit ──

    // The routing flow is also an ordinary logic unit of the product: it is called through
    // ExecuteAsync. It is checked that on the same restored state this entry publishes
    // the chosen executor, the absence of a knowledge edge and the baseline authority role in its
    // metrics. This proves that what reaches the recipient is not only a direct call of the route.
    [Fact]
    public async Task LogicalFlowEntryPoint_PublishesTheChosenExecutorAndItsBaselineAuthority()
    {
        var flow = FlowOverLearnedMemory(SavedLearnedMemory());
        var executed = await flow.ExecuteAsync(new LogicalFlowRequest<RoutingRequest>(
            "run-fix-kr-01",
            TrainableRoutingFlow.FlowId,
            "scenario-fix-kr-01",
            Ask("C# .NET"),
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));

        // The call passed without a refusal.
        Assert.True(executed.IsSuccess, executed.ErrorMessage);

        // The verdict says that the request is routed and not rejected to the knowledge edge.
        Assert.Equal("ROUTED", executed.Value!.OverallVerdict);

        // In the metrics the chosen executor is named, the knowledge edge is cleared and the baseline role is recorded.
        // The word "False" is written here verbatim and not obtained by a call to the product.
        Assert.Equal(CodeExecutorId, executed.Value.Metrics["chosen_unit_id"]);
        Assert.Equal("False", executed.Value.Metrics["knowledge_edge"]);
        Assert.Equal(
            BaselineAuthorityRole,
            executed.Value.Metrics[RoutingAuthorityVocabulary.MetadataKey]);
    }

    // ── Assertion seven: the fixture carries precisely the saved memory of the experiment ──

    // If the memory in the fixture is silently substituted, all the numbers above will drift, while the checks will stay
    // green. So the content of the memory is compared with verbatim constants: two profiles, their
    // roles, topics, learned words, the lower bound of the confidence and the reference to the source of the lesson. The size
    // of the compact record is compared with the size that the experiment itself recorded.
    [Fact]
    public void FixtureMemoryIsExactlyTheSavedExperimentMemory()
    {
        var memory = SavedLearnedMemory();

        // Exactly two profiles: code and documentation.
        Assert.Equal(2, memory.Count);

        // The code profile: the role of an executor, the topic of programming, two learned words.
        var code = memory[CodeExecutorId];
        Assert.Equal("executor", code.UnitRole);
        Assert.Equal("programming", code.DomainTag);
        Assert.Equal(new[] { "csharp", "dotnet" }, code.Keywords);
        Assert.Equal(new[] { "text" }, code.AllowedInputs);
        Assert.Equal(0.2, code.ConfidenceFloor);
        Assert.Equal(0.0, code.BaseScore);
        Assert.Equal(LessonSourceRef, code.MetadataSourceRef);

        // The documentation profile: the same role, its own topic, its own two learned words.
        var docs = memory[DocsExecutorId];
        Assert.Equal("executor", docs.UnitRole);
        Assert.Equal("documentation", docs.DomainTag);
        Assert.Equal(new[] { "guide", "manual" }, docs.Keywords);
        Assert.Equal(new[] { "text" }, docs.AllowedInputs);
        Assert.Equal(0.2, docs.ConfidenceFloor);
        Assert.Equal(0.0, docs.BaseScore);
        Assert.Equal(LessonSourceRef, docs.MetadataSourceRef);

        // The compact record of the memory weighs exactly as much as the experiment recorded.
        Assert.Equal(
            SavedLearnedMemoryCompactByteCount,
            JsonSerializer.SerializeToUtf8Bytes(memory).Length);
    }

    // ── Assertion eight: the product has not shifted the two numbers on which all the others stand ──

    // The confidence threshold and the smallest score gap are read from the product source and repeated in
    // this file by hand. If the product changes them, the meaning of the numbers above will change silently: for example,
    // a refusal with a confidence of 0.32 will become a choice of a route. So the comparison stands as a separate
    // assertion, and the expected values here are verbatim constants and not a reading from the product.
    [Fact]
    public void ProductDefaultThresholdsStillMatchTheNumbersThisAcceptanceReliesOn()
    {
        // The confidence threshold of the ordinary route.
        Assert.Equal(MinimumRoutingConfidence, RoutingFlowThresholds.Default.MinimumRoutingConfidence);

        // The smallest score gap between the first and the second candidate.
        Assert.Equal(MinimumScoreGap, RoutingFlowThresholds.Default.MinimumScoreGap);
    }

    // ── The common part: assembling the recipient and reading the saved memory ──

    // One request to the route. The fields repeat what the experiment's host submitted: the request itself, an empty
    // task segment, an unnamed direction, an unnamed topic and two candidates.
    private static RoutingRequest Ask(string query)
        => new(
            "request-fix-kr",
            query,
            string.Empty,
            null,
            null,
            [CodeExecutorId, DocsExecutorId],
            new Dictionary<string, string>());

    // The product routing flow assembled on the baseline scorer with the passed memory.
    // The thresholds are not substituted: those that the product applies by default are taken.
    private static TrainableRoutingFlow FlowOverLearnedMemory(
        IReadOnlyDictionary<string, UnitScoringProfile> memory)
        => new(new BaselineKeywordCandidateGenerator(memory), new UnusedDecisionLog());

    // The product's ordinary route from the request to the decision. A refusal of the output here would be a setup
    // defect and not an answer, so the success of the call is checked before the decision is examined.
    private static async Task<RoutingDecision> RouteThroughProductFlowAsync(
        IReadOnlyDictionary<string, UnitScoringProfile> memory, string query)
    {
        var routed = await FlowOverLearnedMemory(memory).RouteAsync(Ask(query));
        Assert.True(routed.IsSuccess, routed.ErrorMessage);
        return routed.Value!;
    }

    // The saved learned memory is read from disk as it is. Training is not launched even
    // once: this is a copy of the profiles field from the sealed results of the experiment and not a new lesson.
    private static IReadOnlyDictionary<string, UnitScoringProfile> SavedLearnedMemory()
    {
        var path = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", FixtureId,
            "trained-profiles.json");
        if (!File.Exists(path))
            throw new FileNotFoundException("ROUTER_LEARNED_KEY_FIXTURE_NOT_FOUND:" + path, path);

        return JsonSerializer.Deserialize<Dictionary<string, UnitScoringProfile>>(
                   File.ReadAllBytes(path))
               ?? throw new InvalidOperationException("ROUTER_LEARNED_KEY_FIXTURE_UNREADABLE:" + path);
    }

    // The climb from the build folder to the repository root: the path of the fixture does not depend on the launch location.
    private static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("ROUTER_LEARNED_KEY_REPOSITORY_ROOT_NOT_FOUND");
    }

    // A forged scorer for the guard of the authority role: it returns one valid candidate but
    // names a foreign role about itself. It does nothing more and does not get into the product.
    private sealed class ScorerWithForeignAuthorityRole(string foreignAuthorityRole) : IUnitScorer
    {
        public Task<OperationResult<UnitScoringResult[]>> ScoreAsync(
            RoutingRequest request, CancellationToken ct = default)
            => Task.FromResult(OperationResult<UnitScoringResult[]>.Ok(
                [
                    new UnitScoringResult(CodeExecutorId, "executor", "programming", 2, 0.44)
                    {
                        AuthorityRole = foreignAuthorityRole
                    }
                ]));
    }

    // The decision journal is not used in this acceptance: recording a decision lies outside its boundary. Any
    // call is a setup defect, and it must be loud and not quietly green.
    private sealed class UnusedDecisionLog : IRoutingDecisionLog
    {
        public Task<OperationResult<bool>> AppendAsync(
            RoutingDecisionRecord decision, CancellationToken ct = default)
            => throw new InvalidOperationException(
                "ROUTER_LEARNED_KEY_DECISION_LOG_IS_OUTSIDE_THIS_ACCEPTANCE");

        public Task<OperationResult<IReadOnlyList<RoutingDecisionRecord>>> ListAsync(
            CancellationToken ct = default)
            => throw new InvalidOperationException(
                "ROUTER_LEARNED_KEY_DECISION_LOG_IS_OUTSIDE_THIS_ACCEPTANCE");
    }
}
