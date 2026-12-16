// The order of admission in the cascade of the translation memory: the full admission stands BEFORE the limit on the number
// of neighbours and BEFORE the decision to stop at a level.
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS. The translation memory looks for a ready answer at three addresses
// in a row: first at the most detailed one, then at the shortened one, then at the part-of-speech one. At
// each address a cell can hold several learned pairs. Formerly a level first
// cut the number of candidates down to the permitted limit, and only then the caller
// was asked whether a candidate would do. Because of this order a legitimate answer that stood in the cell
// behind unusable ones was thrown out by the cut BEFORE anyone asked whether it would do:
// the caller received "nothing has been learned" where a usable answer was in the memory.
//
// Now the full admission, that is, the source law, the source similarity threshold and the caller's
// usability check, stands before the cut, and the decision "to stop at this level"
// is made by the result of the already full admission.
//
// THE BOUNDARY OF THE ASSERTIONS. This is a change of the ORDER of the usability check and neither new training nor
// a growth in the quality of translation. Not one check here trains a model or measures the quality
// of translation: they all show which of the already learned answers the memory is able to give out.
// The values of the thresholds did not change at any level.
//
// SENSITIVITY. The checks of arms "B" and "D" must fail on the published code, and
// precisely because the cut threw out a usable candidate before the question of usability.
// The checks of arm "A" pass both before the change and after: they fix what must not
// change and prove that the failure of arms "B" and "D" is neither a build breakage nor an empty set.

namespace LlmFromScratch.Tests;

using TranslationDomain;

public sealed class TranslationCascadeAdmissionBeforeCapLearningTests
{
    // A source to which the product's parser gives DIFFERENT detailed and shortened addresses:
    // it is the divergence of the addresses that creates the examination by levels.
    private const string Source = "ValidateToken null ExpiredSession";

    // An unusable target: in English, that is, unfit for the direction English->Russian.
    private const string EnglishTarget = "inspect the expired session";

    // A usable target: in Russian, without Latin letters, not a copy of the source.
    private const string RussianTarget = "проверь истёкшую сессию";

    // Another usable target lying at the shortened address. It is needed in order to tell
    // "stopped at the detailed address" from "fell through to the shortened one".
    private const string OtherRussianTarget = "осмотри завершённый сеанс";

    // The usability check of a target in exactly the form in which the executor of the direction
    // English->Russian sets it: the target is non-empty, it has Cyrillic and has no Latin letters.
    private static bool IsUsableRussianTarget(string _source, string target)
        => !string.IsNullOrWhiteSpace(target)
           && target.Any(ch => ch is >= 'Ѐ' and <= 'ӿ')
           && !target.Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    // ── Arm A: what must stay the former (passes before the change and after) ────────

    // Without a passed check the cut and the order stay exactly the former ones: the level
    // answers with its unusable targets, and the usable entry behind them is still not visible.
    // This is the contract of all the OTHER consumers of the memory that do not pass a check.
    [Fact]
    public void WithoutPredicateTheCapAndOrderStayExactlyAsBefore()
    {
        // The cell of the detailed address: five unusable targets, then a usable sixth one.
        var store = BuildFiveUnusableThenOneUsableStore(out var keys);

        // A call without a usability check: this is exactly how all the other consumers call.
        var found = store.FindNearestCascade(keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 5, Source);

        // The cut left exactly five entries, and all of them are unusable.
        Assert.Equal(5, found.Count);
        Assert.All(found, pair => Assert.False(IsUsableRussianTarget(Source, pair.Target)));

        // The usable sixth entry did not get past the cut: without a check nobody looks for it.
        Assert.DoesNotContain(found, pair => pair.Target == RussianTarget);
    }

    // A check that admits everything changes nothing: so the admission itself moves neither the order,
    // nor the number of neighbours, nor the thresholds of the levels, it only discards what is unusable.
    [Fact]
    public void PredicateThatAcceptsEverythingChangesNothing()
    {
        // One and the same memory for two calls.
        var store = BuildFiveUnusableThenOneUsableStore(out var keys);

        // Without a check and with a check that admits everything.
        var withoutPredicate = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 5, Source);
        var withAcceptAll = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 5, Source, candidatePredicate: (_, _) => true);

        // Both the number of entries and the entries themselves match, in the same order.
        Assert.Equal(withoutPredicate.Count, withAcceptAll.Count);
        for (var i = 0; i < withoutPredicate.Count; i++)
        {
            Assert.Equal(withoutPredicate[i].Source, withAcceptAll[i].Source);
            Assert.Equal(withoutPredicate[i].Target, withAcceptAll[i].Target);
        }
    }

    // THE SUPPORT FOR THE SENSITIVITY: there IS a usable entry in the memory, and it is reachable by an ordinary reading
    // if the limit on the number of neighbours is raised so that the cut does not reach it. This
    // check passes both on the published code and after the change. So a failure of the checks
    // below on the published code means precisely "the cut threw out a usable candidate" and
    // neither "there was no candidate in the memory" nor "the build is broken".
    [Fact]
    public void TheNeighbourCapWasTheCauseProvenByRaisingTheLimit()
    {
        // The same cell: five unusable targets, then a usable sixth one.
        var store = BuildFiveUnusableThenOneUsableStore(out var keys);

        // A limit of six: the cut does not reach the usable entry either before the change or after.
        var withRoomForSix = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 6, Source,
            candidatePredicate: IsUsableRussianTarget);

        // The usable entry is found, and there is exactly one.
        Assert.Equal(RussianTarget, Assert.Single(withRoomForSix).Target);
    }

    // ── Arm B: what the change does (fails on the published code) ────────────────

    // A legitimate sixth entry standing behind five unusable ones in one cell is now
    // reachable: the usability is asked about before the cut, so the first k are taken already from the
    // usable entries.
    //
    // A HISTORICAL BOUNDARY. The first transfer deliberately left this entry unreachable and
    // fixed this by the check "the sixth entry is not rescued"; that check is rewritten together with
    // this change, and its former meaning is preserved here as a record of a boundary that has been passed.
    [Fact]
    public void SixthUsableEntryBehindFiveUnusableOnesIsNowReached()
    {
        // The cell of the detailed address: five unusable targets, then a usable sixth one.
        var store = BuildFiveUnusableThenOneUsableStore(out var keys);

        // The more general addresses are empty: there is nobody else to pick the entry up, the level itself answers.
        var found = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 5, Source,
            candidatePredicate: IsUsableRussianTarget);

        // An answer came, and it is precisely the usable sixth entry.
        Assert.Equal(RussianTarget, Assert.Single(found).Target);
    }

    // A limit of one neighbour has also stopped hiding the usable entry: the admission stands before
    // the cut, so the only place goes to the usable candidate and not to the first one.
    [Fact]
    public void AdmissionBeforeTheCapMakesOneNeighbourSlotEnough()
    {
        // The cell: first an unusable target, then a usable one.
        var store = new TranslationKnnStore();
        var keys = KeysOf(Source);
        store.AddPair(keys.Full, Source, EnglishTarget);
        store.AddPair(keys.Full, Source, RussianTarget);

        // The limit is one neighbour.
        var found = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 1, Source,
            candidatePredicate: IsUsableRussianTarget);

        // The only place is taken by the usable candidate.
        Assert.Equal(RussianTarget, Assert.Single(found).Target);
    }

    // ── Arm C: the decision to stop at a level ─────────────────────────────────────

    // The decision "to stop at this level" is made AFTER the full admission. So
    // a detailed address that has a usable entry keeps the answer to itself and does not
    // fall through to the shortened one with another answer.
    //
    // This check is a discriminating one: before the change the detailed level was emptied by the admission already after
    // the cut and returned the answer of the SHORTENED address.
    [Fact]
    public void TierStopIsDecidedAfterFullAdmissionSoTheDetailedAddressKeepsItsAnswer()
    {
        // The detailed address: five unusable targets and a usable sixth one.
        var store = BuildFiveUnusableThenOneUsableStore(out var keys);

        // The shortened address: ANOTHER usable answer of the same source.
        store.AddPair(keys.Prefix, Source, OtherRussianTarget);

        // Both addresses have a usable answer, only the level differs.
        var found = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source,
            candidatePredicate: IsUsableRussianTarget);

        // The detailed address answered, the one at which there really is a usable entry.
        Assert.Equal(RussianTarget, Assert.Single(found).Target);

        // And this is not the answer of the shortened address: there was no fall to the level below.
        Assert.DoesNotContain(found, pair => pair.Target == OtherRussianTarget);
    }

    // A level at which there are NO usable entries AT ALL still falls through to the next one
    // and does not end the search. This is the preserved behaviour of the first transfer.
    [Fact]
    public void TierWithoutAnyAdmissibleEntryStillFallsThroughToTheNextAddress()
    {
        // The detailed address: only an unusable target. The shortened one: a usable answer.
        var store = new TranslationKnnStore();
        var keys = KeysOf(Source);
        store.AddPair(keys.Full, Source, EnglishTarget);
        store.AddPair(keys.Prefix, Source, OtherRussianTarget);

        // A search at all three addresses.
        var found = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source,
            candidatePredicate: IsUsableRussianTarget);

        // The shortened address answered.
        Assert.Equal(OtherRussianTarget, Assert.Single(found).Target);
    }

    // When there are no usable entries at any address, the memory still REFUSES and does not
    // give out an unusable answer. The preserved negative control.
    [Fact]
    public void AllAddressesInadmissibleStillRefuses()
    {
        // All three addresses carry only targets unusable for the direction.
        var store = new TranslationKnnStore();
        var keys = KeysOf(Source);
        store.AddPair(keys.Full, Source, EnglishTarget);
        store.AddPair(keys.Prefix, Source, Source);
        store.AddPair(keys.Structure, Source, EnglishTarget);

        // A search at all three addresses.
        var found = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source,
            candidatePredicate: IsUsableRussianTarget);

        // A refusal and not a foreign answer.
        Assert.Empty(found);
    }

    // ── Arm D: the executor's source floor agrees with the same order ─

    // The executor unit's floor of source similarity formerly stayed AFTER
    // the cascade, and because of this the same illness came back on another condition: a level came
    // non-empty, the floor rejected all the entries on it, while going down to a more general level was
    // already impossible. Now the floor is asked about together with the rest of the admission, before the cut.
    //
    // It fails on the published code: there the executor received five entries with a share of common
    // words of 0.40, rejected them with its threshold of 0.60 and reported "nothing has been learned", although an entry
    // with a share of 0.80 lay in the same cell.
    [Fact]
    public void ExecutorSourceFloorIsAskedBeforeTheCapSoTheLawfulCandidateIsReached()
    {
        // The memory: five targets usable by language with a distant source and one with a close one.
        var store = BuildDistantThenNearSourceStore();

        // The executor of the ordinary direction English->Russian.
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);

        // A request without known semantic concepts: the branch with the threshold of 0.60 works.
        var answer = executor.Execute(QueryWithoutKnownConcepts(), "general");

        // An answer came, and it is the translation of the entry whose source passed the threshold of the direction.
        Assert.Equal(NearSourceTarget, answer.Text);
        Assert.Equal("executor-en_ru-ordinary-source-knn", answer.AdapterId);
    }

    // The value of the threshold did not change: when there is ONLY a distant entry in the memory, the executor
    // still refuses to take it. It passes both before the change and after.
    [Fact]
    public void ExecutorSourceFloorValueUnchangedSoADistantOnlyCandidateIsStillRefused()
    {
        // The memory: one target usable by language with a distant source, the share of common words is 0.40.
        var store = new TranslationKnnStore();
        store.AddPair(QueryFullKey, "alpha beta omega", "далёкий выученный ответ");

        // The same executor and the same request.
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);
        var answer = executor.Execute(QueryWithoutKnownConcepts(), "general");

        // The threshold of 0.60 rejected the share of 0.40: there is no answer from the memory, the fallback path works.
        Assert.NotEqual("далёкий выученный ответ", answer.Text);
        Assert.Equal("executor-en_ru-fallback", answer.AdapterId);
    }

    // The legitimate semantic branch keeps its floor of zero: with a known semantic concept
    // the threshold is not asked about at all, and a distant entry stays available. It passes both before the
    // change and after, which proves that the zero was not replaced with the threshold of the direction.
    [Fact]
    public void LawfulZeroSourceFloorOfTheSemanticBranchIsUnchanged()
    {
        // The memory: one target usable by language with a distant source.
        var store = new TranslationKnnStore();
        store.AddPair(QueryFullKey, "alpha beta omega", "далёкий выученный ответ");

        // The same executor, but the parse has a known semantic concept.
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);
        var answer = executor.Execute(QueryWithOneKnownConcept(), "general");

        // The floor of zero is preserved: the distant entry answers through the semantic branch.
        Assert.Equal("далёкий выученный ответ", answer.Text);
        Assert.Equal("executor-en_ru-knn", answer.AdapterId);
    }

    // ── Building the memory and the requests ─────────────────────────────────────────────

    // The three addresses of one text, computed by the product's real parser.
    private static (string Full, string Prefix, string Structure) KeysOf(string text)
    {
        // The source is English, as the product passes it.
        var tokens = new TranslationSemanticTokenizer().Tokenize(text, "en");

        // The detailed, the shortened and the part-of-speech addresses.
        return (tokens.Signature, tokens.PrefixSignature, tokens.StructureSignature);
    }

    // The cell of the detailed address: five unusable targets, then a usable sixth one. It is exactly that
    // arrangement on which the cut threw out a legitimate answer before the question of usability.
    private static TranslationKnnStore BuildFiveUnusableThenOneUsableStore(
        out (string Full, string Prefix, string Structure) keys)
    {
        // The addresses are computed by the product's real parser.
        keys = KeysOf(Source);

        // The detailed and the shortened addresses must differ, otherwise there will be no examination by
        // levels and the check will lose its meaning.
        Assert.NotEqual(keys.Full, keys.Prefix);

        // A real product store.
        var store = new TranslationKnnStore();

        // Five targets unusable for the direction, all in English, in the order of addition.
        for (var i = 1; i <= 5; i++)
            store.AddPair(keys.Full, Source, $"{EnglishTarget} {i}");

        // The usable sixth entry: it is the one that was unreachable.
        store.AddPair(keys.Full, Source, RussianTarget);

        // The ready memory.
        return store;
    }

    // The executor's request: five significant words. The share of common words with "alpha beta omega" is 0.40,
    // with "alpha beta gamma delta" it is 0.80.
    private const string QuerySource = "alpha beta gamma delta epsilon";

    // The detailed address of the request in the form in which the executor looks for it: the canonical key.
    private static readonly string QueryFullKey = TranslationSemanticKey.Canonicalize("SVO|UNKNOWN");

    // The translation of the entry with a close source is the legitimate answer of this cell.
    private const string NearSourceTarget = "близкий выученный ответ";

    // The executor's memory: five entries with a distant source and a target usable by language, then
    // an entry with a close source. All six lie in ONE cell of the detailed address.
    //
    // The share of common significant words of the first five is 0.40: this is above the admission threshold of the cascade itself
    // (0.35), so the cascade let them through, and below the threshold of the ordinary direction (0.60),
    // so the executor rejected them all. The sixth entry with a share of 0.80 passes both thresholds.
    private static TranslationKnnStore BuildDistantThenNearSourceStore()
    {
        // A real product store.
        var store = new TranslationKnnStore();

        // Five distant sources: each has exactly two significant words in common with the request.
        var distantSources = new[]
        {
            "alpha beta omega", "alpha beta sigma", "alpha beta kappa",
            "alpha beta lambda", "alpha beta zeta"
        };

        // The targets are in Russian, that is, usable by language: only the threshold can reject them.
        for (var i = 0; i < distantSources.Length; i++)
            store.AddPair(QueryFullKey, distantSources[i], $"далёкий выученный ответ {i + 1}");

        // The sixth entry: a close source, the share of common words is 0.80.
        store.AddPair(QueryFullKey, "alpha beta gamma delta", NearSourceTarget);

        // The ready memory.
        return store;
    }

    // A parse WITHOUT known semantic concepts: it is precisely such a one that falls under the threshold of the ordinary
    // direction English->Russian.
    private static SemanticTokenSequence QueryWithoutKnownConcepts()
        => BuildQuerySequence(SemanticConcept.UNKNOWN);

    // The same parse but with one known semantic concept: the legitimate
    // semantic branch with the floor of zero is chosen.
    private static SemanticTokenSequence QueryWithOneKnownConcept()
        => BuildQuerySequence(SemanticConcept.DATA_ENTITY);

    // A parse of the request with a given concept of the first word. The shortened and the part-of-speech addresses
    // are deliberately unique: the answer must come or not come by the DETAILED address and not
    // through a wider step of the cascade.
    private static SemanticTokenSequence BuildQuerySequence(SemanticConcept firstWordConcept)
    {
        // The words of the request become tokens without a special role.
        var words = QuerySource.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var tokens = words
            .Select((word, index) => new SemanticToken(
                Word: word,
                Lemma: word,
                Pos: TranslationPos.NOUN,
                Role: "DIRECT_OBJ",
                // The concept is assigned only to the first word: this way the branch is chosen by exactly one
                // difference between the two requests.
                Concept: index == 0 ? firstWordConcept : SemanticConcept.UNKNOWN))
            .ToArray();

        // The ready parse of the request.
        return new SemanticTokenSequence(
            Pattern: SentencePattern.SVO,
            Tokens: tokens,
            PosBigrams: [],
            Signature: "SVO|UNKNOWN",
            PrefixSignature: "SVO|PREFIX-NOT-STORED",
            StructureSignature: "SVO|STRUCTURE-NOT-STORED",
            RuleTags: []);
    }
}
