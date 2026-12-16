// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

// What is checked here, in human terms.
//
// The card "Keep the apostrophe when recording the verifier's training requirement" (file 43 in the folder
// of fixes based on experiments; work item Q61 of the transfer registry, the stable name FIX-VA).
//
// A short history of the defect. The translation domain has a quality verifier. It is taught by a training
// remark in which the required word is framed by apostrophe quotes: "expected 'brother's'
// for translated quality marker". The parsing of this remark cut the string at the apostrophe and took the second
// piece. The apostrophe INSIDE the requirement itself, the possessive form "brother's", worked for
// the cut as the same separator as the writer's quotes, so the second piece came out as the stub
// "brother", and the verifier was trained on a requirement that was not the one named to it.
//
// Why the truncation is dangerous precisely in this direction. There are more texts that contain "brother" than
// texts that contain "brother's". Therefore a truncated requirement does not refuse too much but, on the contrary,
// silently LETS THROUGH the wrong translation "your brother book", which has no possessive form.
//
// What is checked below. A requirement with an inner apostrophe reaches the learned memory whole,
// and after that the verifier decides both rows of the panel correctly: the translation with the possessive form
// is accepted, the translation without it is rejected. The expectation is written out in named constants above
// the tests and was not adjusted to the fact.
//
// What these checks do NOT prove. The quality of training is not measured here at all. The full native
// two-arm experiment assigned by the card (four trainings, forty checks, six exports,
// two loads, its own harness files and a separate runner) is NOT assigned by the work order of this work and
// is NOT performed here: a long training is directly forbidden to the work order. The measured number written
// in the card (false refusals went from zero out of five to two out of five) was accepted by the project owner on 22 November 2026
// and is not measured anew here. The parsing of a claim about concepts and contexts is another format and
// another owner; it was not changed by this change, and its residual defect is not pinned here.
public sealed class VerifierWholeRequirementFromQuotesTests
{
    // The source Russian instruction by which the verifier creates a translation quality marker.
    private const string LessonSourceText = "Нежно положи книгу брата";

    // The requirement of the lesson: a possessive form with an apostrophe INSIDE the requirement itself.
    private const string WholeRequirement = "brother's";

    // The stub that the former cut at the apostrophe left. Here it is what must not be there.
    private const string TruncatedRequirement = "brother";

    // The training remark of the writer: exactly the frame that the parsing must recognise whole.
    private const string QualityMarkerIssue = "expected 'brother's' for translated quality marker";

    // The right translation: the possessive form stands, the requirement is fulfilled, "passed" is expected.
    private const string CandidateWithPossessive = "Gently put down your brother's book.";

    // The wrong translation: there is no possessive form, the requirement is not fulfilled, a refusal is expected.
    private const string CandidateWithoutPossessive = "Gently put down your brother book.";

    // The settings of writing the training texts: the values of enumerations are written by names.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Test 1: the precondition of the harness ─────────────────────────────────────────
    //
    // This test asserts nothing about the requirement. It measures that the memory branch by the source
    // marker fired at all: without a non-empty marker the training does not record a single row, and
    // then all the assertions below would pass in vain. The marker itself is NOT guessed here by a constant
    // in the text of the test but is read from the actually learned state.
    [Fact]
    public void FixturePrecondition_OneLessonWritesExactlyOneSourceMarkerEntry()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // Exactly one refusal lesson with a training remark about a translation quality marker.
        verifier.TrainOnExample(LessonRow(QualityMarkerIssue));

        // The learned state is read by the standard export of the unit itself.
        var state = verifier.ExportCheckpoint();

        // The source marker branch had to record exactly one row of the memory.
        var learned = Assert.Single(state.RequiredTermsBySourceMarker);

        // The marker must be non-empty: an empty address of the memory does not hold a requirement.
        Assert.False(
            string.IsNullOrWhiteSpace(learned.Key),
            "примета источника пуста: ветвь памяти по примете не сработала, оснастка не достигнута");

        // One lesson must give exactly one requirement, otherwise what is measured is not what was assigned.
        Assert.Single(learned.Values);
    }

    // ── Test 2: the core of the work ──────────────────────────────────────────────────
    //
    // A requirement with an inner apostrophe must reach the memory whole, and both rows of the panel
    // must be decided correctly. The decision is read at the ordinary consumer, the public check
    // of a translation, and the parse of the source instruction is computed by the product itself.
    [Fact]
    public void WholeRequirementWithInnerApostrophe_IsStoredIntactAndDecidesBothCandidates()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // Exactly one refusal lesson with a training remark about a translation quality marker.
        verifier.TrainOnExample(LessonRow(QualityMarkerIssue));

        // The learned requirement is read from the state before any decision about the candidates.
        var learned = Assert.Single(verifier.ExportCheckpoint().RequiredTermsBySourceMarker);
        var storedRequirement = Assert.Single(learned.Values);

        // The first assertion: the WHOLE requirement stands in the memory, character by character and unchanged.
        Assert.Equal(WholeRequirement, storedRequirement, StringComparer.Ordinal);

        // The second assertion of the same fact from the other side: the stub cannot be in the memory.
        Assert.NotEqual(TruncatedRequirement, storedRequirement, StringComparer.Ordinal);

        // The source instruction is parsed by the same product parser with which the training
        // works, so the marker of the decision and of the record is one and the same by construction.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");

        // The right translation: the possessive form stands as whole words, "passed" is expected.
        var accepted = verifier.Verify(CandidateWithPossessive, sourceTokens);

        // The wrong translation: there is no possessive form, a refusal is expected.
        var rejected = verifier.Verify(CandidateWithoutPossessive, sourceTokens);

        // The right translation must be accepted, otherwise the repair would create a false refusal.
        Assert.True(
            accepted.Pass,
            $"правильный перевод «{CandidateWithPossessive}» отвергнут: {string.Join("; ", accepted.Issues)}");

        // The wrong translation must be rejected: this is precisely the human meaning of the repair. With
        // the truncated requirement "brother" this translation passed the check, because the whole word
        // "brother" stands in it, while there is no possessive form.
        Assert.False(
            rejected.Pass,
            $"неверный перевод «{CandidateWithoutPossessive}» принят: требование в памяти — «{storedRequirement}»");
    }

    // ── Test 3: degenerate cases keep the former behaviour ───────────────
    //
    // The parsing accepts the text of a remark from the training data, that is, from the outside, so it has
    // degenerate cases. The card prescribes nothing new for them, which means that the behaviour must
    // stay the former one: if a requirement is not named, the memory does not change.
    //
    // The third row is a finding of this work. The text "expected ' for translated quality marker"
    // at the same time STARTS with the beginning of the frame and ENDS with its end, although there is no requirement inside it
    // at all: both halves of the frame met on one and the same quote. Its length is less than the sum of the lengths
    // of the halves of the frame, so taking the requirement as a substring would get a negative length. It is precisely
    // against this case that a separate check of the length stands BEFORE the comparison of the frame.
    [Theory]
    [InlineData("expected brother for translated quality marker", "кавычек нет вовсе")]
    [InlineData("expected 'brother for translated quality marker", "закрывающей кавычки нет")]
    [InlineData("expected ' for translated quality marker", "НАХОДКА: обе половины рамки сошлись на одной кавычке, требования внутри нет")]
    [InlineData("expected '' for translated quality marker", "требование пустое")]
    [InlineData("expected '   ' for translated quality marker", "требование из одних пробелов")]
    public void DegenerateClaim_NamesNoRequirement_AndLeavesMemoryUntouched(string issue, string meaning)
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // One lesson with a degenerate remark: it is not obliged to teach anything.
        verifier.TrainOnExample(LessonRow(issue));

        // The learned state is read by the standard export of the unit itself.
        var state = verifier.ExportCheckpoint();

        // Not one of the three memories of the verifier is allowed to receive a record.
        Assert.Empty(state.RequiredTermsBySourceMarker);
        Assert.Empty(state.RequiredTermsBySignature);
        Assert.Empty(state.ConceptRules);

        // The human meaning of the panel row is visible in the failure message of the test.
        Assert.True(
            state.RequiredTermsBySourceMarker.Count == 0,
            $"вырожденное замечание «{issue}» ({meaning}) что-то записало в память");
    }

    // ── Test 4: a remark in another frame is parsed by the former branch ──────────
    //
    // The frame of the translation quality marker is not the only form of a remark. A remark about the canonical
    // key of a parse is built by the writer itself, and it must be parsed exactly the same way as before the change:
    // by the former branch of the cut at the apostrophe. The requirement in this row of the panel is deliberately taken WITHOUT an inner
    // apostrophe, so the former branch gives the right answer on it, and no defect
    // is pinned here.
    [Fact]
    public void ClaimInAnotherFrame_IsStillParsedByThePreviousSplitBranch()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // A remark about the canonical key of a parse: the frame of the translation quality marker is different here.
        verifier.TrainOnExample(LessonRow($"expected '{TruncatedRequirement}' for signature SVO|RETURN_OP"));

        // The learned requirement is read from the memory by the source marker.
        var learned = Assert.Single(verifier.ExportCheckpoint().RequiredTermsBySourceMarker);
        var storedRequirement = Assert.Single(learned.Values);

        // The former branch must give the requirement whole: not one character is cut off from the end.
        Assert.Equal(TruncatedRequirement, storedRequirement, StringComparer.Ordinal);
    }

    // ── Test 5: the only degenerate case whose behaviour has changed ─
    //
    // This is not a finding of a defect but an honest record of a boundary. The card prescribes giving out everything
    // that stands inside the frame if it is not blank. For the text "expected ''' for translated quality
    // marker" one apostrophe stands inside the frame: it is not a space, so the new branch gives it out as
    // a requirement, whereas the former cut at the apostrophe answered "the requirement is not named". Such
    // a requirement contains neither a letter nor a digit, so the comparison by whole words never considers it
    // fulfilled, and the marker branch begins to refuse all the candidates of this marker.
    // The work order directly forbids adding a rule of one's own here, "only if there is a letter or a digit": this
    // would be another parsing rule. The case is recorded so that it does not get lost.
    [Fact]
    public void ThreeApostrophesInARow_NowStoreTheApostropheItself_ChangedOnPurposeByTheCard()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // A remark that has exactly one apostrophe inside the frame.
        verifier.TrainOnExample(LessonRow("expected ''' for translated quality marker"));

        // The learned requirement is read from the memory by the source marker.
        var learned = Assert.Single(verifier.ExportCheckpoint().RequiredTermsBySourceMarker);
        var storedRequirement = Assert.Single(learned.Values);

        // The actual new behaviour: the apostrophe itself comes out.
        Assert.Equal("'", storedRequirement, StringComparer.Ordinal);

        // The consequence of this requirement at the consumer: it is not fulfilled by any translation.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var decided = verifier.Verify(CandidateWithPossessive, sourceTokens);

        // The refusal here is not a quality check but a measured consequence of a degenerate remark.
        Assert.False(
            decided.Pass,
            "требование из одного апострофа оказалось выполнимым: следствие вырожденного замечания изменилось");
    }

    // ── The training row ──────────────────────────────────────────────────────────

    // LessonRow assembles one lesson of the verifier: the sign "did not pass" and one named remark.
    // The form of the row is an ordinary training record of the translation domain, without substitutions and without fields of its own.
    private static TranslationLearningExample LessonRow(string issue)
        => new(
            ExampleId: "FIX-VA:verifier-whole-requirement",
            UnitId: TranslationUnitIds.QualityVerifier,
            FlowId: "ru-en-general",
            InputJson: JsonSerializer.Serialize(
                new VerifierInput(LessonSourceText, CandidateWithoutPossessive), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.42, [issue], false, CandidateWithPossessive), JsonOptions),
            RejectedOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.91, [], true, null), JsonOptions),
            RejectedType: "verifier_false_acceptance",
            SemanticSignature: "SVO|RETURN_OP|RU:SUBJECT:MASC",
            SourceId: "simulation:fix-va:whole-requirement",
            HeldOut: false);
}
