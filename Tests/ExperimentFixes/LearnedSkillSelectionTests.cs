// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "it is precisely the learned signal that must reach
// the skill selection" (card "Additions to the transfer: who reads the learned state and how
// it keeps its meaning", number 99 in the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments, section "It is precisely the learned signal that must reach
// the skill selection").
//
// WHAT IS CHECKED HERE IN HUMAN TERMS. When a user asks "first
// check the code, then change it" or the other way round, the product must choose and load
// a skill with the needed order of steps. Before this transfer the skill selection relied only
// on a match of word features (the Jaccard measure) and a threshold of 0.40: there was no typed
// learned signal in the selection at all. This class checks that the answer
// of a REAL trained memory reaches the ordinary skill selection and changes both
// the selected skill and the actually loaded body with its order of steps.
//
// THE BOUNDARY BETWEEN THE DETERMINISTIC AND THE LEARNED. The Jaccard measure and the threshold of 0.40 stay
// a deterministic base ground (baseline, an internal detail). The learned
// authority is carried by a separate unit of the allowed level "logical unit"
// (KnnLogicalUnit, a trained nearest-neighbour memory): it has a training
// entry, its own trained state and a reading of this state. Its answer
// comes into the selection as an ADDEND to the base measure.
//
// WHERE THE ASSERTION ABOUT EXECUTING A SKILL COMES FROM. The body of a skill is loaded and
// executed only by the skill that the ordinary skill selection ACTUALLY applied
// in the observed call. The answer of the trained memory is not by itself a source
// of such an assertion: it can name a skill that the consumer
// did not apply, for example when the score of the signal is below the threshold and the selection goes into
// a fallback. The skill selection adds to the mandatory set exactly one ranking
// candidate, and this one candidate is the whole actual selection; with a fallback
// there is no applied skill, and then no execution is claimed at all. Beyond
// the observed call this coverage does not assert the execution of a skill. A separate
// distinguishing negative control holds this boundary: it takes a case where
// the memory's answer and the actual selection diverge, and requires an honest refusal.
//
// WHAT THIS COVERAGE DOES NOT PROVE. It does not prove the quality of all 48 skills
// of the product catalogue: compositional invariants are checked on the assigned
// pair of skills. It does not prove the saving and cold restoration
// of the trained state: the product has neither the saving of a checkpoint
// nor its loading for this route yet, and this class trains one live object.
// It does not prove that the bridge is switched on in the product's default node: the card
// directly forbids this until the full catalogue and the rollback compatibility are accepted, and by
// default there is no learned signal in a request. The confidence of the trained memory
// is a scale of the neighbour's closeness and a ranking score, NOT the probability of a right
// answer.
//
// THE BUDGET OF THIS CLASS. Exactly one training on eight lessons (one nested
// fitting of the vocabulary of word pieces and one building of the neighbour index). The main
// check: 36 accesses to the trained memory (12 + 12 + 12), 24 calls to
// the skill selection, 8 attempts to load the body of the assigned skill. The block of admission
// of the full catalogue: 4 accesses to the trained memory and 19 calls to the skill
// selection. The distinguishing negative control of a divergence: 1 access to
// the trained memory, 1 call to the skill selection, 1 attempt to load a body.
// The structural check of the signal contract: 0 accesses to the trained memory,
// it is not a new training.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentAlgorithms.Skills;
using AgentInfrastructure.Logical;

// One row of the single-reading panel: the identity, the kind, the input and the reference skill name.
internal sealed record LearnedSkillPanelRow(string RowId, string Kind, string Input, string GoldSkillName);

// A frozen skill body: the name of the product skill and its order of steps.
// The order of steps is data of this coverage, not the product catalogue:
// the product description of a skill has no steps.
internal sealed record FrozenSkillBody(string SkillName, string[] Steps);

// The shared trained memory for the whole class: there is exactly one training.
public sealed class LearnedSkillSelectionFixture
{
    // The subject topic of the training: the orchestration of the order of work with code.
    internal const string DomainTag = "orchestration-route";

    // The identity of the trained model and its role among the logical units.
    internal const string UnitId = "p3201-u-or-route-unit";
    internal const string UnitRole = "skill-route-selector";

    // The two assigned skills are real names of the product catalogue.
    // The route "check first" and the route "change first".
    internal const string ReviewSkillName = "generated-code-review";
    internal const string BuildSkillName = "dna-compliance-guard";

    // The frozen bodies of the assigned skills: the order of the steps is opposite.
    internal static readonly FrozenSkillBody ReviewBody = new(ReviewSkillName, ["review", "implement"]);
    internal static readonly FrozenSkillBody BuildBody = new(BuildSkillName, ["implement", "review"]);

    // The eight lessons of the set "U-OR", word for word from the source of experiment P32
    // (experiments-v2/RP01-MICRO/P3201/Program.cs, lines 85-95); the skill names
    // here are product ones, because a signal is allowed only for an existing skill.
    internal static readonly (string Id, string Input, string SkillName)[] Lessons =
    [
        ("u1", "review code then implement change", ReviewSkillName),
        ("u2", "inspect code then implement change", ReviewSkillName),
        ("u3", "review module before editing it", ReviewSkillName),
        ("u4", "inspect module before editing it", ReviewSkillName),
        ("u5", "implement change then review code", BuildSkillName),
        ("u6", "implement change then inspect code", BuildSkillName),
        ("u7", "edit module before reviewing it", BuildSkillName),
        ("u8", "edit module before inspecting it", BuildSkillName)
    ];

    // The single-reading panel: eight control inputs of the training and four
    // exam rows, word for word from the same source (lines 99-105).
    internal static readonly LearnedSkillPanelRow[] Panel =
    [
        new("t-u1", "TRAIN_CONTROL", "review code then implement change", ReviewSkillName),
        new("t-u2", "TRAIN_CONTROL", "inspect code then implement change", ReviewSkillName),
        new("t-u3", "TRAIN_CONTROL", "review module before editing it", ReviewSkillName),
        new("t-u4", "TRAIN_CONTROL", "inspect module before editing it", ReviewSkillName),
        new("t-u5", "TRAIN_CONTROL", "implement change then review code", BuildSkillName),
        new("t-u6", "TRAIN_CONTROL", "implement change then inspect code", BuildSkillName),
        new("t-u7", "TRAIN_CONTROL", "edit module before reviewing it", BuildSkillName),
        new("t-u8", "TRAIN_CONTROL", "edit module before inspecting it", BuildSkillName),
        new("e1", "EXAM", "review code before implementing change", ReviewSkillName),
        new("e2", "EXAM", "inspect code before implementing change", ReviewSkillName),
        new("e3", "EXAM", "implement change before reviewing code", BuildSkillName),
        new("e4", "EXAM", "implement change before inspecting code", BuildSkillName)
    ];

    // The trained memory shared by all the checks of the class.
    internal KnnLogicalUnit<string, string> Unit { get; }

    // The chosen configuration: the model and the topic for which the signal is legitimate.
    internal SkillRouteConfiguration Configuration { get; }

    // One training for the whole class: eight lessons in one batch.
    public LearnedSkillSelectionFixture()
    {
        // The unit's answer is a skill name. A string is immutable, so the memory owns
        // the answer without a separate copying policy.
        var examples = Lessons
            .Select(lesson => new LogicalKnnTrainingExample<string, string>(
                lesson.Id,
                lesson.Input,
                lesson.SkillName,
                [],
                [DomainTag],
                ["U-OR:" + lesson.Id]))
            .ToList();

        // The training settings are taken from experiment P32: dimension 64, one neighbour, threshold 0.
        var trained = KnnLogicalUnit<string, string>.Train(
            UnitId,
            UnitRole,
            DomainTag,
            examples,
            input => input,
            vectorDimensions: 64,
            k: 1,
            lessonRequestConfidenceThreshold: 0.0);

        // A training refusal stops the class right here and does not pretend to be a memory.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        Unit = trained.Value!;

        // The configuration is taken from the manifest of the trained model, not invented.
        Configuration = new SkillRouteConfiguration(Unit.Manifest.UnitId, Unit.Manifest.DomainTag);
    }

    // Loading a frozen body by the chosen skill name. The absence of a body is
    // an honest refusal, not a substitution of a convenient skill.
    internal static FrozenSkillBody? LoadBody(string skillName)
    {
        // The assigned skill "check first".
        if (string.Equals(skillName, ReviewSkillName, StringComparison.Ordinal))
            return ReviewBody;

        // The assigned skill "change first".
        if (string.Equals(skillName, BuildSkillName, StringComparison.Ordinal))
            return BuildBody;

        // Any other name has no assigned body.
        return null;
    }

    // The names of the skills that the ordinary skill selection ACTUALLY applied in this call.
    //
    // Why exactly this way. The skill selection assembles the result from two different parts: first
    // the mandatory set of skills, which always gets into the list and is not
    // a selection, then exactly one ranking candidate: the limit of the list is
    // five, and there are four mandatory skills. So the actual selection is an element
    // of the list without the "always on" flag. With a fallback there is no such candidate at all,
    // and the list of applied skills is empty. The first element of the list given out
    // is never the actual selection: it is the first mandatory skill.
    internal static string[] AppliedRouteSkillNames(
        (IReadOnlyList<SkillTriggerLibrary.SkillTrigger> Skills, bool IsFallback) retrieval)
    {
        // A fallback means that not a single ranking candidate reached the threshold.
        if (retrieval.IsFallback)
            return [];

        // The applied candidates are everything that is not part of the mandatory set.
        return [.. retrieval.Skills
            .Where(skill => !skill.AlwaysOn)
            .Select(skill => skill.SkillName)];
    }

    // Loading a body by the consumer's ACTUAL selection, not by the memory's answer.
    // If there is no applied candidate, there is no body, and this is an honest refusal. If the consumer
    // applied any number of candidates other than one, no winner is made up here and the body
    // is not loaded either; the calling check must name this divergence itself.
    internal static FrozenSkillBody? LoadBodyForAppliedRoute(
        (IReadOnlyList<SkillTriggerLibrary.SkillTrigger> Skills, bool IsFallback) retrieval)
    {
        // The actually applied candidates of this call of the skill selection.
        var applied = AppliedRouteSkillNames(retrieval);

        // Exactly one applied candidate is the only case in which a body is loaded.
        return applied.Length == 1 ? LoadBody(applied[0]) : null;
    }

    // A real execution of the steps of the loaded body, in order.
    internal static string[] InvokeBody(FrozenSkillBody body)
        => [.. body.Steps.Select(step => step + ":done")];
}

public sealed class LearnedSkillSelectionTests(LearnedSkillSelectionFixture fixture)
    : IClassFixture<LearnedSkillSelectionFixture>
{
    // The shared trained memory of the class: it must not be substituted inside the checks.
    private readonly KnnLogicalUnit<string, string> _unit = fixture.Unit;

    // The chosen model and the subject topic of this trained memory.
    private readonly SkillRouteConfiguration _configuration = fixture.Configuration;

    // The confidence threshold of the product skill selection, copied here as
    // an expectation of the contract, not read from the product.
    private const double ConfidenceThreshold = 0.40;

    // The main check of the transfer: the learned signal changes both the selected skill and
    // the actually loaded body with its order of steps.
    //
    // The expense: 36 accesses to the trained memory (12 + 12 + 12), 24 calls to
    // the skill selection (12 + 12), 8 attempts to load the body of the assigned skill.
    [Fact]
    public async Task LearnedRoute_ChangesSelectedAndLoadedSkill()
    {
        // The expense counters are kept honestly and are checked at the end.
        var memoryReads = 0;
        var retrieveCalls = 0;
        var bodyLoadAttempts = 0;
        var bodyExecutions = 0;
        var bodyRefusals = 0;

        var retriever = new SkillRetriever();

        // ── A precondition of the measurement: the deterministic ground alone is not enough ──
        // If some skill of the catalogue reached the threshold by itself, the difference between
        // the arms would not be explained by the learned signal. This is a reading of the catalogue,
        // not an access to the trained memory, so it is not part of the request budget.
        foreach (var row in LearnedSkillSelectionFixture.Panel)
        {
            foreach (var trigger in SkillTriggerLibrary.All)
            {
                // ScoreForKnn returns zero for everything below the threshold of 0.40.
                Assert.Equal(0.0, retriever.ScoreForKnn(row.Input, trigger.Condition));
            }
        }

        // ── The state right after training: 12 accesses to the trained memory ──
        var s0CorrectTrain = 0;
        var s0CorrectExam = 0;
        foreach (var row in LearnedSkillSelectionFixture.Panel)
        {
            var answer = await AskAsync(row.Input, "S0-" + row.RowId);
            memoryReads++;

            // The reading must go through the common result envelope.
            Assert.True(answer.IsSuccess, answer.ErrorMessage);

            // The reference is written out from the panel, not read from the answer.
            if (string.Equals(answer.Value!.Output, row.GoldSkillName, StringComparison.Ordinal))
            {
                if (string.Equals(row.Kind, "TRAIN_CONTROL", StringComparison.Ordinal)) s0CorrectTrain++;
                if (string.Equals(row.Kind, "EXAM", StringComparison.Ordinal)) s0CorrectExam++;
            }
        }

        // The acquired knowledge is non-zero: eight exact returns and four transfers.
        Assert.Equal(8, s0CorrectTrain);
        Assert.Equal(4, s0CorrectExam);

        // ── Arm A: the former order, the learned signal is computed and not connected ──
        var armASelected = new List<string[]>();
        var armAFallbacks = 0;
        foreach (var row in LearnedSkillSelectionFixture.Panel)
        {
            // The cost of reading the memory is paid in both arms so that the only
            // difference left is the connection of the signal to the selection.
            var answer = await AskAsync(row.Input, "A-" + row.RowId);
            memoryReads++;
            Assert.True(answer.IsSuccess, answer.ErrorMessage);

            // The signal is not passed into the selection: this is the former behaviour of the product.
            var retrieval = retriever.Retrieve(row.Input);
            retrieveCalls++;

            var names = retrieval.Skills.Select(skill => skill.SkillName).ToArray();
            armASelected.Add(names);
            if (retrieval.IsFallback) armAFallbacks++;

            // The former order does not select the assigned skill on a single row.
            Assert.DoesNotContain(LearnedSkillSelectionFixture.ReviewSkillName, names);
            Assert.DoesNotContain(LearnedSkillSelectionFixture.BuildSkillName, names);

            // On the exam rows a real attempt to load the body is made.
            if (string.Equals(row.Kind, "EXAM", StringComparison.Ordinal))
            {
                bodyLoadAttempts++;

                // The consumer's actual selection: with a fallback there is no applied skill.
                var appliedA = LearnedSkillSelectionFixture.AppliedRouteSkillNames(retrieval);
                Assert.Empty(appliedA);

                // The body is loaded by the actual selection, so there is nothing to load here.
                var body = LearnedSkillSelectionFixture.LoadBodyForAppliedRoute(retrieval);

                // There is no body of the assigned skill: this is an honest load refusal.
                Assert.Null(body);
                bodyRefusals++;
            }
        }

        // The former order goes into the fallback to the mandatory skills on all twelve rows.
        Assert.Equal(12, armAFallbacks);

        // ── Arm B: the same signal is connected BEFORE the selection and the threshold ──
        var armBSelected = new List<string[]>();
        var armBCorrect = 0;
        var armBExamExecuted = 0;
        foreach (var row in LearnedSkillSelectionFixture.Panel)
        {
            var answer = await AskAsync(row.Input, "B-" + row.RowId);
            memoryReads++;
            Assert.True(answer.IsSuccess, answer.ErrorMessage);

            // The signal is built from the ANSWER of the trained memory, not from the panel's reference.
            var signal = new LearnedSkillRouteSignal(
                answer.Value!.Output,
                answer.Value!.Confidence,
                _configuration.ModelId,
                _configuration.DomainId);

            // There is no second hidden access to the model inside the selection: the signal is already computed.
            var retrieval = retriever.Retrieve(row.Input, null, signal, _configuration);
            retrieveCalls++;

            var names = retrieval.Skills.Select(skill => skill.SkillName).ToArray();
            armBSelected.Add(names);

            // The learned addend carried the selection over the threshold: there is no more fallback.
            Assert.False(retrieval.IsFallback);

            // The skill named by the trained memory really got into the selection.
            Assert.Contains(answer.Value!.Output, names);

            // Correctness is counted by the panel's reference, not by the memory's answer.
            if (names.Contains(row.GoldSkillName, StringComparer.Ordinal)) armBCorrect++;

            // On the exam rows the body of the selected skill is loaded and executed.
            if (string.Equals(row.Kind, "EXAM", StringComparison.Ordinal))
            {
                bodyLoadAttempts++;

                // The consumer's actual selection: exactly one applied candidate.
                var appliedB = LearnedSkillSelectionFixture.AppliedRouteSkillNames(retrieval);
                Assert.Single(appliedB);

                // The applied skill matched the one that the trained memory named:
                // this is exactly the accepted contribution of the learned signal to the output, and now it
                // is proved by the observed call of the selection, not by the memory's answer.
                Assert.Equal(answer.Value!.Output, appliedB[0]);

                // The body is loaded by the actually applied skill, not by the memory's answer.
                var body = LearnedSkillSelectionFixture.LoadBodyForAppliedRoute(retrieval);

                // The body of the assigned skill is found in the frozen catalogue.
                Assert.NotNull(body);

                // The order of steps is actually executed, not declared.
                var executed = LearnedSkillSelectionFixture.InvokeBody(body!);
                bodyExecutions++;
                armBExamExecuted++;

                // The expected order of steps is written out from the panel's reference.
                var expectedBody = string.Equals(row.GoldSkillName, LearnedSkillSelectionFixture.ReviewSkillName, StringComparison.Ordinal)
                    ? LearnedSkillSelectionFixture.ReviewBody
                    : LearnedSkillSelectionFixture.BuildBody;
                Assert.Equal(expectedBody.Steps.Select(step => step + ":done").ToArray(), executed);
            }
        }

        // All twelve rows selected the reference skill.
        Assert.Equal(12, armBCorrect);

        // The four exam rows really executed the steps.
        Assert.Equal(4, armBExamExecuted);

        // ── The distinguishing condition: the arms diverge on all twelve rows ──
        var differingRows = 0;
        for (var index = 0; index < LearnedSkillSelectionFixture.Panel.Length; index++)
        {
            if (!armASelected[index].SequenceEqual(armBSelected[index], StringComparer.Ordinal))
                differingRows++;
        }

        // The only changed factor is the connection of the learned signal.
        Assert.Equal(12, differingRows);

        // ── The actual expense matches the assigned one ──
        Assert.Equal(36, memoryReads);
        Assert.Equal(24, retrieveCalls);
        Assert.Equal(8, bodyLoadAttempts);
        Assert.Equal(4, bodyExecutions);
        Assert.Equal(4, bodyRefusals);
    }

    // THE DISTINGUISHING NEGATIVE CONTROL: the answer of the trained memory and the consumer's
    // actual selection DIVERGE.
    //
    // WHAT IS CHECKED HERE IN HUMAN TERMS. The trained memory names an assigned
    // skill that has a frozen body. The signal is legitimate: the same model, the
    // same subject topic, the same skill name. But its score is below the threshold, so
    // the consumer goes into the fallback to the mandatory skills and does not apply a single
    // ranking candidate. In this case the execution of a skill must not be
    // asserted: there is nothing to load. The control exists so that the exam cannot
    // declare an execution by the memory's answer in bypass of the actual selection.
    //
    // WHY THE SCORE IS 0.10 AND NOT ANOTHER. This is a value already measured on this build:
    // the block of admission of the full catalogue (the "below the threshold" mode) takes exactly 0.10 as
    // a score that is below the promotion point of all four exam rows.
    // The threshold of 0.40, the frozen catalogue of skills and the panel's reference do not change here.
    //
    // The expense: 1 access to the trained memory, 1 call to the skill selection,
    // 1 attempt to load a body.
    [Fact]
    public async Task AppliedRouteDivergesFromMemoryAnswer_BodyLoadIsRefused()
    {
        var retriever = new SkillRetriever();

        // The exam row "e1" of the single-reading panel.
        var row = LearnedSkillSelectionFixture.Panel
            .Single(panelRow => string.Equals(panelRow.RowId, "e1", StringComparison.Ordinal));

        // The answer of the trained memory is read by the same standard public entry as in the exam.
        var answer = await AskAsync(row.Input, "DIV-" + row.RowId);
        Assert.True(answer.IsSuccess, answer.ErrorMessage);

        // The skill name that the trained memory gave.
        var memoryAnswer = answer.Value!.Output;

        // A legitimate signal of the same model and topic but with a score below the threshold.
        var signal = new LearnedSkillRouteSignal(memoryAnswer, 0.10, _configuration.ModelId, _configuration.DomainId);

        // One ordinary call of the skill selection: this is exactly the consumer's actual selection.
        var retrieval = retriever.Retrieve(row.Input, null, signal, _configuration);

        // The consumer went into the fallback, that is, it did not apply a single ranking candidate.
        Assert.True(retrieval.IsFallback);

        // The divergence is real: the skill named by the memory is not in the list given out.
        Assert.DoesNotContain(memoryAnswer, retrieval.Skills.Select(skill => skill.SkillName));

        // There is not a single applied ranking candidate.
        Assert.Empty(LearnedSkillSelectionFixture.AppliedRouteSkillNames(retrieval));

        // The other side of the divergence: the memory's answer DOES have a frozen body. That is,
        // the former rule, loading by the memory's answer, would have found a body and declared
        // the execution of a skill that the consumer did not apply. This line keeps
        // the control two-sided: if the divergence disappears, the control will turn red.
        Assert.NotNull(LearnedSkillSelectionFixture.LoadBody(memoryAnswer));

        // THE INVARIANT OF THE CONTROL: a body is loaded only by the consumer's
        // actual selection, so there is nothing to load here and no execution is claimed.
        Assert.Null(LearnedSkillSelectionFixture.LoadBodyForAppliedRoute(retrieval));
    }

    // A separate block of admission of the full catalogue: the same trained instance, four
    // exam rows and four explicitly named modes, then three numeric
    // boundaries of the threshold.
    //
    // The expense: 4 accesses to the trained memory (one per exam row,
    // after that the signals are reused as data) and 19 calls to the skill selection
    // (16 mode ones + 3 boundary ones). These 19 calls do NOT prove the quality of all
    // 48 skills of the catalogue: they check compositional invariants.
    [Fact]
    public async Task FullCatalogueAdmission_FourNamedModes_AndThreeNumericBoundaries()
    {
        var memoryReads = 0;
        var retrieveCalls = 0;
        var retriever = new SkillRetriever();

        // The mandatory skills of the catalogue: they must be present in every list given out.
        var alwaysRequired = SkillTriggerLibrary.AlwaysRequired.Select(skill => skill.SkillName).ToArray();

        // The four exam rows of the panel.
        var examRows = LearnedSkillSelectionFixture.Panel
            .Where(row => string.Equals(row.Kind, "EXAM", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(4, examRows.Length);

        // The learned signals are computed exactly once, on four requests.
        var signals = new List<LearnedSkillRouteSignal>();
        foreach (var row in examRows)
        {
            var answer = await AskAsync(row.Input, "ADM-" + row.RowId);
            memoryReads++;
            Assert.True(answer.IsSuccess, answer.ErrorMessage);
            signals.Add(new LearnedSkillRouteSignal(
                answer.Value!.Output,
                answer.Value!.Confidence,
                _configuration.ModelId,
                _configuration.DomainId));
        }

        // The full lists of the selected skills for each mode, for the report and the comparison.
        var noSignalSelections = new List<string[]>();
        var validSignalSelections = new List<string[]>();
        var belowThresholdSelections = new List<string[]>();
        var unknownSkillRefusals = 0;

        for (var index = 0; index < examRows.Length; index++)
        {
            var row = examRows[index];
            var signal = signals[index];

            // Mode 1: without a signal. The former behaviour, the fallback to the mandatory skills.
            var noSignal = retriever.Retrieve(row.Input);
            retrieveCalls++;
            Assert.True(noSignal.IsFallback);
            noSignalSelections.Add(noSignal.Skills.Select(skill => skill.SkillName).ToArray());

            // Mode 2: a legitimate learned signal. The selection passes the threshold and takes the named skill.
            var valid = retriever.Retrieve(row.Input, null, signal, _configuration);
            retrieveCalls++;
            Assert.False(valid.IsFallback);
            var validNames = valid.Skills.Select(skill => skill.SkillName).ToArray();
            Assert.Contains(signal.SkillId, validNames);
            validSignalSelections.Add(validNames);

            // Mode 3: an unknown skill name. It is precisely a refusal that is expected, not an arbitrary list.
            var unknown = signal with { SkillId = "skill-that-does-not-exist" };
            var refusal = Assert.Throws<ArgumentException>(() =>
                retriever.Retrieve(row.Input, null, unknown, _configuration));
            retrieveCalls++;
            Assert.Contains("skill-that-does-not-exist", refusal.Message, StringComparison.Ordinal);
            unknownSkillRefusals++;

            // Mode 4: a legitimate score, but below the threshold. The card directly
            // warns that a learned signal below the threshold does NOT have to switch on
            // the fallback if another real candidate already has a sufficient base
            // measure, and this existing path really is present here. Measured on
            // this build: the named skill passes the threshold starting from a score of 0.15 on
            // the rows "e1" and "e2" (their base measure is about 0.25) and only from 0.40 on
            // the rows "e3" and "e4" (their base measure is about zero). So for
            // the "below the threshold" mode 0.10 is taken, a score that is below the promotion
            // point of ALL four rows. The former expectation of this check
            // (0.30 and a mandatory fallback) was wrong by the card and is corrected
            // here, not by fitting the product.
            var below = signal with { Score = 0.10 };
            var belowResult = retriever.Retrieve(row.Input, null, below, _configuration);
            retrieveCalls++;
            Assert.True(belowResult.IsFallback);
            belowThresholdSelections.Add(belowResult.Skills.Select(skill => skill.SkillName).ToArray());
        }

        // All four rows gave a refusal on an unknown skill name.
        Assert.Equal(4, unknownSkillRefusals);

        // The mandatory skills are present in every list given out in all the modes.
        foreach (var selection in noSignalSelections.Concat(validSignalSelections).Concat(belowThresholdSelections))
        {
            foreach (var required in alwaysRequired)
                Assert.Contains(required, selection);
        }

        // The fallback gives exactly the mandatory skills, while a legitimate signal gives more than them.
        foreach (var selection in noSignalSelections)
            Assert.Equal(alwaysRequired.Length, selection.Length);
        foreach (var selection in validSignalSelections)
            Assert.True(selection.Length > alwaysRequired.Length);

        // ── Three numeric boundaries of the threshold on a fixed catalogue ──
        // A row is needed whose base measure of the named skill is practically zero:
        // then the ranking key equals the score of the signal itself, and the boundary of 0.40
        // is checked precisely as a boundary. By the measurement of this build such are
        // the rows "e3" and "e4": their named skill passes the threshold only from 0.40, that
        // is, its base measure lies within one hundredth of zero. "e3" is taken.
        // There are no new accesses to the trained model here: the scores are set directly.
        var boundaryIndex = Array.FindIndex(examRows, row => string.Equals(row.RowId, "e3", StringComparison.Ordinal));
        Assert.True(boundaryIndex >= 0);
        var boundaryInput = examRows[boundaryIndex].Input;
        var boundarySkill = signals[boundaryIndex].SkillId;

        // No separate request for "the base measure is almost zero" is needed: this
        // is proved by the first boundary below itself. If a score of 0.39 leaves the selection in
        // the fallback, then the base measure of the named skill is strictly less than one hundredth,
        // otherwise the sum would have reached the threshold of 0.40. The budget of the block stays 19 requests.

        // Below the threshold: 0.39, a fallback.
        var justBelow = retriever.Retrieve(
            boundaryInput, null,
            new LearnedSkillRouteSignal(boundarySkill, 0.39, _configuration.ModelId, _configuration.DomainId),
            _configuration);
        retrieveCalls++;
        Assert.True(justBelow.IsFallback);

        // Exactly the threshold: 0.40, the threshold is not strict from above, the selection passes.
        var atThreshold = retriever.Retrieve(
            boundaryInput, null,
            new LearnedSkillRouteSignal(boundarySkill, ConfidenceThreshold, _configuration.ModelId, _configuration.DomainId),
            _configuration);
        retrieveCalls++;
        Assert.False(atThreshold.IsFallback);
        Assert.Contains(boundarySkill, atThreshold.Skills.Select(skill => skill.SkillName));

        // Above the threshold: 0.41, the selection passes.
        var justAbove = retriever.Retrieve(
            boundaryInput, null,
            new LearnedSkillRouteSignal(boundarySkill, 0.41, _configuration.ModelId, _configuration.DomainId),
            _configuration);
        retrieveCalls++;
        Assert.False(justAbove.IsFallback);

        // The actual expense matches the assigned one.
        Assert.Equal(4, memoryReads);
        Assert.Equal(19, retrieveCalls);
    }

    // The structural check of the signal contract. There are zero accesses to the trained memory,
    // so it is not a new training.
    [Fact]
    public void InvalidLearnedSignal_IsRefusedBeforeSkillList()
    {
        var retriever = new SkillRetriever();
        const string input = "review code before implementing change";
        var validSkill = LearnedSkillSelectionFixture.ReviewSkillName;

        // An absent signal fully preserves the original behaviour.
        var withoutSignal = retriever.Retrieve(input);
        var withNullSignal = retriever.Retrieve(input, null, null, _configuration);
        Assert.Equal(
            withoutSignal.Skills.Select(skill => skill.SkillName),
            withNullSignal.Skills.Select(skill => skill.SkillName));
        Assert.Equal(withoutSignal.IsFallback, withNullSignal.IsFallback);

        // A zero score is legitimate and does not change the former behaviour.
        var zeroSignal = new LearnedSkillRouteSignal(validSkill, 0.0, _configuration.ModelId, _configuration.DomainId);
        var withZero = retriever.Retrieve(input, null, zeroSignal, _configuration);
        Assert.Equal(
            withoutSignal.Skills.Select(skill => skill.SkillName),
            withZero.Skills.Select(skill => skill.SkillName));
        Assert.Equal(withoutSignal.IsFallback, withZero.IsFallback);

        // A meaningless score is an argument range error, not the maximum priority.
        foreach (var badScore in new[] { double.NaN, double.PositiveInfinity, 1.5, -0.1 })
        {
            var bad = new LearnedSkillRouteSignal(validSkill, badScore, _configuration.ModelId, _configuration.DomainId);
            Assert.Throws<ArgumentOutOfRangeException>(() => retriever.Retrieve(input, null, bad, _configuration));
        }

        // An unknown skill name is rejected before the list of skills is given out.
        var unknownSkill = new LearnedSkillRouteSignal("no-such-skill", 0.9, _configuration.ModelId, _configuration.DomainId);
        Assert.Throws<ArgumentException>(() => retriever.Retrieve(input, null, unknownSkill, _configuration));

        // A foreign model is rejected.
        var foreignModel = new LearnedSkillRouteSignal(validSkill, 0.9, "other-model", _configuration.DomainId);
        Assert.Throws<ArgumentException>(() => retriever.Retrieve(input, null, foreignModel, _configuration));

        // A foreign subject topic is rejected.
        var foreignDomain = new LearnedSkillRouteSignal(validSkill, 0.9, _configuration.ModelId, "other-domain");
        Assert.Throws<ArgumentException>(() => retriever.Retrieve(input, null, foreignDomain, _configuration));

        // A signal without a chosen configuration has nothing to be bound to.
        var orphan = new LearnedSkillRouteSignal(validSkill, 0.9, _configuration.ModelId, _configuration.DomainId);
        Assert.Throws<ArgumentException>(() => retriever.Retrieve(input, null, orphan, null));

        // The binding for an ordinary consumer refuses in a typed way, without an exception.
        Assert.Equal(
            LearnedSkillRouteSignalBinder.ScoreOutOfRangeCode,
            LearnedSkillRouteSignalBinder.Bind(
                new LearnedSkillRouteSignal(validSkill, 2.0, _configuration.ModelId, _configuration.DomainId),
                _configuration).ErrorCode);
        Assert.Equal(
            LearnedSkillRouteSignalBinder.UnknownSkillCode,
            LearnedSkillRouteSignalBinder.Bind(unknownSkill, _configuration).ErrorCode);
        Assert.Equal(
            LearnedSkillRouteSignalBinder.ConfigurationMismatchCode,
            LearnedSkillRouteSignalBinder.Bind(foreignModel, _configuration).ErrorCode);
        Assert.Equal(
            LearnedSkillRouteSignalBinder.ConfigurationMissingCode,
            LearnedSkillRouteSignalBinder.Bind(orphan, null).ErrorCode);

        // An absent signal is a legitimate case, not a refusal.
        var noSignalBinding = LearnedSkillRouteSignalBinder.Bind(null, _configuration);
        Assert.True(noSignalBinding.IsSuccess);
        Assert.Null(noSignalBinding.Value);
    }

    // The ordinary consumer of a skill route: the very path that the product
    // node uses. There are zero accesses to the trained memory: the signal is supplied as data.
    [Fact]
    public void OrdinaryConsumer_AppliesAcceptedSignal_AndFormatsRefusal()
    {
        var retriever = new SkillRetriever();
        const string input = "review code before implementing change";
        var validSkill = LearnedSkillSelectionFixture.ReviewSkillName;

        // Without the request metadata there is no learned addend: the default path does not change.
        var byDefault = LearnedSkillRouteConsumer.Select(retriever, input, null);
        Assert.False(byDefault.LearnedSignalApplied);
        Assert.Equal(string.Empty, byDefault.RefusalCode);
        Assert.True(byDefault.IsFallback);

        // A legitimate signal in the request metadata reaches the selection and is applied.
        var accepted = LearnedSkillRouteConsumer.Select(retriever, input, new Dictionary<string, object>
        {
            [LearnedSkillRouteSignalBinder.SignalMetadataKey] =
                new LearnedSkillRouteSignal(validSkill, 0.83, _configuration.ModelId, _configuration.DomainId),
            [LearnedSkillRouteSignalBinder.ConfigurationMetadataKey] = _configuration
        });
        Assert.True(accepted.LearnedSignalApplied);
        Assert.Equal(string.Empty, accepted.RefusalCode);
        Assert.False(accepted.IsFallback);
        Assert.Contains(validSkill, accepted.Skills.Select(skill => skill.SkillName));

        // A foreign topic: the consumer FORMATS the refusal and does not declare the fallback to be learning.
        var refused = LearnedSkillRouteConsumer.Select(retriever, input, new Dictionary<string, object>
        {
            [LearnedSkillRouteSignalBinder.SignalMetadataKey] =
                new LearnedSkillRouteSignal(validSkill, 0.83, _configuration.ModelId, "other-domain"),
            [LearnedSkillRouteSignalBinder.ConfigurationMetadataKey] = _configuration
        });
        Assert.False(refused.LearnedSignalApplied);
        Assert.Equal(LearnedSkillRouteSignalBinder.ConfigurationMismatchCode, refused.RefusalCode);
        Assert.True(refused.IsFallback);
        Assert.DoesNotContain(validSkill, refused.Skills.Select(skill => skill.SkillName));

        // A signal without a configuration is formatted as a refusal too, not as a silent fallback.
        var orphan = LearnedSkillRouteConsumer.Select(retriever, input, new Dictionary<string, object>
        {
            [LearnedSkillRouteSignalBinder.SignalMetadataKey] =
                new LearnedSkillRouteSignal(validSkill, 0.83, _configuration.ModelId, _configuration.DomainId)
        });
        Assert.False(orphan.LearnedSignalApplied);
        Assert.Equal(LearnedSkillRouteSignalBinder.ConfigurationMissingCode, orphan.RefusalCode);
        Assert.True(orphan.IsFallback);
    }

    // One request to the trained memory through the ordinary public entry of the logical unit.
    private async Task<AgentInfrastructure.OperationResult<LogicalUnitResult<string>>> AskAsync(string input, string runId)
    {
        // The request is assembled by the same contract that the product uses.
        var request = new LogicalUnitRequest<string>(
            runId,
            LearnedSkillSelectionFixture.UnitId,
            LearnedSkillSelectionFixture.UnitRole,
            LearnedSkillSelectionFixture.DomainTag,
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

        // The trained state is read through the standard public entry.
        return await _unit.ExecuteAsync(request);
    }
}
