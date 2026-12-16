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
// of fixes based on experiments; the work item "a whole requirement in a claim about concepts and contexts"
// of the transfer registry, the stable name FIX-VA).
//
// A short history of the defect. The translation domain has a translation quality verifier. One of the kinds
// of a training remark names to it the required word together with two roles: "expected 'file's' for
// concept LAUNCH in context THREAD". The parsing of this remark cut the string at the apostrophe and took
// the second piece. The apostrophe INSIDE the requirement itself, the possessive form "file's", worked for
// the cut as the same separator as the quotes of the remark's writer, so the second piece came out as
// the stub "file".
//
// The second, quieter consequence of the same cut. What was left as the third piece after the cut was the remainder
// "s", in which there are no role pointer words "concept" and "context" at all. Therefore such a remark
// stopped looking like a remark about concepts: the roles were not read, no concept rule arose
// at all, and the stub went to be recorded by another branch, the branch of the required word. The verifier learned
// a requirement that was not the one named to it, and not in the memory where it belongs.
//
// Why the truncation is dangerous precisely in this direction. There are MORE texts that contain "file" than texts that contain
// "file's". Therefore a truncated requirement does not refuse too much but, on the contrary, silently LETS THROUGH
// the wrong translation "Launch the file processing thread", which has no possessive form.
//
// What is checked below. A requirement with an inner apostrophe reaches the learned concept rule
// whole, the roles are read from their own pointer words, and after the training the verifier decides
// both rows of the panel correctly: the translation with the possessive form is accepted, the translation without it
// is rejected. The decision is read at the ordinary consumer, at the public check of a translation and at the standard
// export of the state; private methods are not called through reflection here.
//
// What these checks do NOT prove. The quality of training is not measured here at all. The full native
// two-arm experiment assigned by the card (trainings, forty checks, exports and loads, its own
// harness files and a separate runner) is NOT assigned by the work order of this work and is NOT performed here:
// a long training is directly forbidden to the work order. The measured number written in the card was accepted
// by the project owner on 22 November 2026 and is not measured anew here. The parsing of a remark about a translation
// quality marker is another owner (`TryParseRequiredTerm`), its change was accepted and published earlier, and
// it was not touched by this work.
public sealed class VerifierWholeRequirementForConceptClaimTests
{
    // The source Russian instruction of the lesson. It is chosen so that the product parser finds in it
    // no fewer than two DIFFERENT semantic concepts: without two concepts the concept rule does not fire, and
    // all the assertions below would pass in vain.
    private const string LessonSourceText = "Запусти поток обработки файла";

    // The requirement of the lesson: a possessive form with an apostrophe INSIDE the requirement itself.
    private const string WholeRequirement = "file's";

    // The stub that the former cut at the apostrophe left. Here it is what must not be there.
    private const string TruncatedRequirement = "file";

    // A requirement without an apostrophe at all: on it the former cut answered correctly, and the answer must stay.
    private const string PlainRequirement = "thread";

    // The right translation: the possessive form stands as whole words, "passed" is expected.
    private const string CandidateWithPossessive = "Launch the file's processing thread.";

    // The wrong translation: there is no possessive form, but the whole word "file" stands in it. It is precisely this one that
    // the truncated requirement "file" let through as a right translation.
    private const string CandidateWithoutPossessive = "Launch the file processing thread.";

    // A translation lacking the requirement without an apostrophe: the whole word "thread" is not in it, a refusal is expected.
    private const string CandidateWithoutPlainTerm = "Launch the file's processing stream.";

    // The settings of writing the training texts: the values of enumerations are written by names.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Test 1: the precondition of the harness ─────────────────────────────────────────
    //
    // This test asserts nothing about the requirement. It measures that the harness is achieved at all:
    // the source instruction has two different named concepts, the source is not the concept that
    // the training skips by a special condition, and, separately, that the DECLARATION order of the enumeration
    // would put these two roles the other way round. The latter is needed by test 7: without it that test would not distinguish
    // reading the roles by the pointer words from reading them by the declaration order.
    [Fact]
    public void FixturePrecondition_SourceNamesTwoConceptsAndDeclarationOrderWouldReverseTheRoles()
    {
        // The source instruction is parsed by the same product parser with which the training works.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");

        // The concepts named in the instruction: without "unknown", each once.
        var named = NamedConcepts(sourceTokens);

        // There cannot be fewer than two different concepts: on one concept the rule does not fire.
        Assert.True(
            named.Count >= 2,
            $"в указании «{LessonSourceText}» найдено понятий: {named.Count}; оснастка не достигнута");

        // The roles are taken from the same helper by which all the tests below use them.
        var (src, ctx) = RolesFromSource(sourceTokens);

        // The source must not be a code concept: the training does not write such a pair into a rule.
        Assert.NotEqual(SemanticConcept.CODE_IDENTIFIER, src);

        // Both roles must stand in the tokens of the instruction, otherwise the learned rule will not fire.
        Assert.Contains(src, sourceTokens.Tokens.Select(token => token.Concept));
        Assert.Contains(ctx, sourceTokens.Tokens.Select(token => token.Concept));

        // The declaration order of the enumeration would put these roles the other way round: the number of the source is greater.
        Assert.True(
            (int)src > (int)ctx,
            $"порядок объявления не переворачивает роли ({src}={(int)src}, {ctx}={(int)ctx}): " +
            "проверка чтения ролей по словам-указателям стала бы необязательной");
    }

    // ── Test 2: the core of the work ──────────────────────────────────────────────────
    //
    // A requirement with an inner apostrophe must reach the concept rule whole, and both rows
    // of the panel must be decided correctly. The decision is read at the ordinary consumer, at the public
    // check of a translation; the learned state is read at the standard export of the unit itself.
    [Fact]
    public void RequirementWithInnerApostrophe_ReachesTheConceptRuleWhole_AndDecidesBothCandidates()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction and the roles are computed by the product itself, they are not guessed here by constants.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var (src, ctx) = RolesFromSource(sourceTokens);

        // Exactly one refusal lesson with a remark about a concept and a context.
        verifier.TrainOnExample(LessonRow(ConceptClaim(WholeRequirement, src, ctx), sourceTokens));

        // The learned rule is read from the state before any decision about the candidates.
        var rule = Assert.Single(verifier.ExportCheckpoint().ConceptRules);

        // The first assertion: the WHOLE requirement stands in the rule, character by character and unchanged.
        Assert.Equal(WholeRequirement, rule.Required, StringComparer.Ordinal);

        // The second assertion of the same fact from the other side: the stub cannot be in the rule.
        Assert.NotEqual(TruncatedRequirement, rule.Required, StringComparer.Ordinal);

        // The right translation: the possessive form stands as whole words, "passed" is expected.
        var accepted = verifier.Verify(CandidateWithPossessive, sourceTokens);

        // The wrong translation: there is no possessive form, a refusal is expected.
        var rejected = verifier.Verify(CandidateWithoutPossessive, sourceTokens);

        // The right translation must be accepted, otherwise the repair would create a false refusal.
        Assert.True(
            accepted.Pass,
            $"правильный перевод «{CandidateWithPossessive}» отвергнут: {string.Join("; ", accepted.Issues)}");

        // The wrong translation must be rejected: this is precisely the human meaning of the repair. With
        // the truncated requirement "file" this translation passed the check, because the whole word
        // "file" stands in it, while there is no possessive form.
        Assert.False(
            rejected.Pass,
            $"неверный перевод «{CandidateWithoutPossessive}» принят: требование в правиле — «{rule.Required}»");
    }

    // ── Test 3: a requirement without an apostrophe answers as before ─────────────────
    //
    // The repair must not change the answer on an ordinary requirement: on it the former cut at the apostrophe
    // worked correctly. Both the record itself and the decision of the ordinary consumer are checked.
    [Fact]
    public void PlainRequirementWithoutApostrophe_StillReachesTheConceptRuleWhole()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction and the roles are computed by the product itself.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var (src, ctx) = RolesFromSource(sourceTokens);

        // One refusal lesson with a requirement that has no apostrophe inside.
        verifier.TrainOnExample(LessonRow(ConceptClaim(PlainRequirement, src, ctx), sourceTokens));

        // The learned rule is read by the standard export of the unit itself.
        var rule = Assert.Single(verifier.ExportCheckpoint().ConceptRules);

        // The requirement must stand in the rule whole: not one character is cut off.
        Assert.Equal(PlainRequirement, rule.Required, StringComparer.Ordinal);

        // A translation with the required word must be accepted.
        Assert.True(
            verifier.Verify(CandidateWithPossessive, sourceTokens).Pass,
            $"перевод «{CandidateWithPossessive}» с требуемым словом «{PlainRequirement}» отвергнут");

        // A translation without the required word must be rejected.
        Assert.False(
            verifier.Verify(CandidateWithoutPlainTerm, sourceTokens).Pass,
            $"перевод «{CandidateWithoutPlainTerm}» без требуемого слова «{PlainRequirement}» принят");
    }

    // ── Test 4: a remark in another frame is parsed by the former branch ──────────
    //
    // A remark about the canonical key of a parse is not a remark about concepts, although the names of concepts
    // do stand inside the key itself ("SVO|VALIDATE_CHECK|DATA_ENTITY"). It must be parsed exactly the same way
    // as before the change: by the former branch of the cut at the apostrophe, without any concept rule. The requirement in
    // this row of the panel is deliberately taken WITHOUT an inner apostrophe, so the former branch gives
    // the right answer on it, and no defect is pinned here.
    [Fact]
    public void CanonicalKeyClaimWhoseKeyNamesConcepts_IsStillParsedByThePreviousSplitBranch()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction is computed by the product itself.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");

        // A remark about the canonical key of a parse: the frame here is different, the roles are not named.
        verifier.TrainOnExample(LessonRow(
            $"expected '{PlainRequirement}' for signature SVO|VALIDATE_CHECK|DATA_ENTITY",
            sourceTokens));

        // The learned state is read by the standard export of the unit itself.
        var state = verifier.ExportCheckpoint();

        // The main fact of this row of the panel: not a single concept rule arose. If the new
        // frame had intercepted such a remark, a record would stand here.
        Assert.Empty(state.ConceptRules);

        // Everything that the remark recorded by the former branch is collected from both of its memories.
        var storedTerms = state.RequiredTermsBySignature
            .Concat(state.RequiredTermsBySourceMarker)
            .SelectMany(entry => entry.Values)
            .ToList();

        // The record must exist: otherwise "there are no concept rules" would prove nothing.
        Assert.NotEmpty(storedTerms);

        // And each record must carry the requirement whole, as before the change.
        Assert.All(
            storedTerms,
            term => Assert.Equal(PlainRequirement, term, StringComparer.Ordinal));
    }

    // ── Test 5: an empty place inside the frame does not name a requirement ─────────────
    //
    // The frame was found, but there is nothing inside it. For this case the card prescribes nothing
    // new, which means that the behaviour must stay the former one: the requirement is not named, not one of
    // the three memories of the verifier receives a record.
    [Fact]
    public void EmptyFramedTerm_NamesNoRequirement_AndLeavesEveryMemoryUntouched()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction and the roles are computed by the product itself.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var (src, ctx) = RolesFromSource(sourceTokens);

        // A remark in which the place of the requirement inside the frame is empty.
        var issue = ConceptClaim(string.Empty, src, ctx);

        // One lesson with a degenerate remark: it is not obliged to teach anything.
        verifier.TrainOnExample(LessonRow(issue, sourceTokens));

        // The learned state is read by the standard export of the unit itself.
        var state = verifier.ExportCheckpoint();

        // Not one of the three memories of the verifier is allowed to receive a record.
        Assert.Empty(state.ConceptRules);
        Assert.Empty(state.RequiredTermsBySignature);
        Assert.Empty(state.RequiredTermsBySourceMarker);

        // The human meaning of the panel row is visible in the failure message of the test.
        Assert.True(
            state.ConceptRules.Count == 0,
            $"вырожденное замечание «{issue}» (внутри рамки пусто) создало правило понятий");
    }

    // ── Test 6: the two halves of the frame met on one quote ──────────────────
    //
    // The text "expected ' for concept LAUNCH in context THREAD" at the same time STARTS with the beginning of the frame
    // and contains its end, although there is no requirement inside it at all: the requirement has no closing
    // quote, and both halves of the frame met on one and the same quote. Taking the requirement as a substring
    // would get a negative length on it and crash. It is precisely against this case that a separate comparison
    // of the PLACE of the frame's end stands: it must stand after the beginning of the frame and not on its quote. The right
    // answer here is the former one: the requirement is not named, not one of the three memories receives a record.
    [Fact]
    public void BothHalvesOfTheFrameMeetingOnOneQuote_NameNoRequirement_AndLeaveEveryMemoryUntouched()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction and the roles are computed by the product itself.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var (src, ctx) = RolesFromSource(sourceTokens);

        // A remark without the closing quote of the requirement: one quote serves both halves of the frame.
        var issue = $"expected ' for concept {src} in context {ctx}";

        // One lesson with a degenerate remark: it is not obliged to teach anything and must not crash.
        verifier.TrainOnExample(LessonRow(issue, sourceTokens));

        // The learned state is read by the standard export of the unit itself.
        var state = verifier.ExportCheckpoint();

        // Not one of the three memories of the verifier is allowed to receive a record.
        Assert.Empty(state.ConceptRules);
        Assert.Empty(state.RequiredTermsBySignature);
        Assert.Empty(state.RequiredTermsBySourceMarker);

        // The human meaning of the panel row is visible in the failure message of the test.
        Assert.True(
            state.ConceptRules.Count == 0,
            $"вырожденное замечание «{issue}» (обе половины рамки на одной кавычке) создало правило");
    }

    // ── Test 7: only spaces inside the frame, a boundary recorded honestly ───────
    //
    // This is not a finding of a defect but an honest record of a boundary. The work order prescribes: a blank place inside
    // the frame carries no requirement, and such a remark goes by the former branch of the cut at the apostrophe.
    // The former branch answers on it the same way as before the change: its own condition of an answer checks
    // the requirement for being EMPTY and not for being blank, so it does name and record a requirement made up
    // of spaces only. The refusal comes further on, at the consumer: the comparison by whole words never
    // considers such a requirement fulfilled (it has neither a letter nor a digit), and the verifier
    // rejects ANY translation of this rule. The behaviour of this row of the panel has not changed with the change:
    // it was the same before it too. The executor did not add a rule of its own, "only if there is a letter or a digit":
    // this would be another parsing rule, and the work order forbids it directly.
    [Fact]
    public void WhitespaceOnlyFramedTerm_KeepsThePreviousBranchAnswer_AndIsSatisfiedByNoCandidate()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction and the roles are computed by the product itself.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var (src, ctx) = RolesFromSource(sourceTokens);

        // A remark in which only spaces stand in the place of the requirement inside the frame.
        verifier.TrainOnExample(LessonRow(ConceptClaim("   ", src, ctx), sourceTokens));

        // The actual behaviour of the former branch: the blank requirement is recorded as it is.
        var rule = Assert.Single(verifier.ExportCheckpoint().ConceptRules);
        Assert.Equal("   ", rule.Required, StringComparer.Ordinal);

        // The consequence of this requirement at the consumer: not one translation fulfils it.
        Assert.False(
            verifier.Verify(CandidateWithPossessive, sourceTokens).Pass,
            "требование из одних пробелов оказалось выполнимым: следствие вырожденного замечания изменилось");
        Assert.False(
            verifier.Verify(CandidateWithoutPossessive, sourceTokens).Pass,
            "требование из одних пробелов оказалось выполнимым: следствие вырожденного замечания изменилось");
    }

    // ── Test 8: the roles are read from their own pointer words ──────────────────────
    //
    // The roles must be read from the pointer words "concept" and "context" of the remark's text and not from
    // the declaration order of the enumeration. Test 1 has already measured that the declaration order would put
    // these two roles the other way round, so the reversed pair is a separate assertion here. The requirement
    // is deliberately taken with an inner apostrophe: it is precisely on it that the former cut lost the rest of the string
    // together with the pointer words, and the roles were not read at all.
    [Fact]
    public void RolesAreReadFromTheirAnchors_NotFromTheDeclarationOrder_EvenWithAnInnerApostrophe()
    {
        // An ordinary product unit of the verifier, without substitutions.
        var verifier = new QualityVerifierUnit();

        // The source instruction and the roles are computed by the product itself.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(LessonSourceText, "ru");
        var (src, ctx) = RolesFromSource(sourceTokens);

        // One refusal lesson: a requirement with an inner apostrophe, the roles are named by their own pointers.
        verifier.TrainOnExample(LessonRow(ConceptClaim(WholeRequirement, src, ctx), sourceTokens));

        // The learned rule is read by the standard export of the unit itself.
        var rule = Assert.Single(verifier.ExportCheckpoint().ConceptRules);

        // The source is the concept that is named after the pointer "concept".
        Assert.Equal(src, rule.SourceConcept);

        // The context is the concept that is named after the pointer "context".
        Assert.Equal(ctx, rule.ContextConcept);

        // The same assertion from the other side: the reversed pair cannot be in the rule.
        Assert.False(
            rule.SourceConcept == ctx && rule.ContextConcept == src,
            $"роли перевёрнуты: в правиле источник «{rule.SourceConcept}», обстоятельство " +
            $"«{rule.ContextConcept}», а замечание называло источником «{src}»");
    }

    // ── The harness ────────────────────────────────────────────────────────────────

    // ConceptClaim assembles the text of a remark about a concept and a context exactly in the frame in which
    // the verifier itself builds it in its public check of a translation.
    private static string ConceptClaim(string required, SemanticConcept src, SemanticConcept ctx)
        => $"expected '{required}' for concept {src} in context {ctx}";

    // NamedConcepts returns the concepts named in the instruction: without "unknown", each once.
    private static List<SemanticConcept> NamedConcepts(SemanticTokenSequence sourceTokens)
        => sourceTokens.Tokens
            .Select(token => token.Concept)
            .Where(concept => concept != SemanticConcept.UNKNOWN)
            .Distinct()
            .ToList();

    // RolesFromSource chooses the two roles from the concepts FOUND in the instruction and not from constants in
    // the text of the test. The concept with the greater declaration number becomes the source, the one with
    // the smaller number becomes the context: this way the declaration order of the enumeration would put these roles the other way round, and
    // reading by the pointer words becomes checkable.
    private static (SemanticConcept Src, SemanticConcept Ctx) RolesFromSource(
        SemanticTokenSequence sourceTokens)
    {
        // The concepts are ordered by the declaration number, so that the choice is unambiguous.
        var ordered = NamedConcepts(sourceTokens)
            .OrderBy(concept => (int)concept)
            .ToList();

        // The source is the last one by declaration, the context is the first.
        return (ordered[^1], ordered[0]);
    }

    // LessonRow assembles one lesson of the verifier: the sign "did not pass" and one named remark.
    // The form of the row is an ordinary training record of the translation domain. The structural signature of the lesson is taken from
    // the same product parser by which the test reads the source instruction, so the address
    // of the record and the address of the search match by construction and not by guessing.
    private static TranslationLearningExample LessonRow(
        string issue,
        SemanticTokenSequence sourceTokens)
        => new(
            ExampleId: "FIX-VA:verifier-whole-requirement-concept-claim",
            UnitId: TranslationUnitIds.QualityVerifier,
            FlowId: "ru-en-general",
            InputJson: JsonSerializer.Serialize(
                new VerifierInput(LessonSourceText, CandidateWithoutPossessive), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.42, [issue], false, CandidateWithPossessive), JsonOptions),
            RejectedOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.91, [], true, null), JsonOptions),
            RejectedType: "verifier_false_acceptance",
            SemanticSignature: sourceTokens.Signature,
            SourceId: "simulation:fix-va:whole-requirement-concept-claim",
            HeldOut: false);
}
