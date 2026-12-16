// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the agreed scale of the two channels of a trained nearest-neighbour
// memory (card "separate normalisation of the channels: a measured
// geometry and a conditional transfer", file codex-133-p113-channel-balance-disposition
// -2026-11-02.md in the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments; the work item "the two channels of the nearest-neighbour memory
// have an agreed scale", number Q66 in the transfer register of the same folder).
//
// WHAT IS CHECKED HERE IN HUMAN TERMS
// A trained nearest-neighbour memory compares a question with lessons by two
// channels of one vector. The first channel is the words of the question, parsed by a trained
// subword vocabulary (BPE: Byte Pair Encoding, encoding by pairs of bytes).
// The second channel is the request features, that is, short marks about what exactly
// is asked to be done. For the two channels to add up meaningfully, their magnitudes must
// be on an agreed scale.
//
// WHAT WAS BROKEN
// Both channels were divided by ONE common norm of the whole vector. So the share of similarity
// that a channel can win was determined not by meaning but by the number of its
// activations: for a row of eighty words the word channel gathers an energy
// of about 6400, while one request feature gathers exactly 4. The feature channel received
// about one thousandth of the weight, and the nearest neighbour became a lesson whose
// text is simply similar, even if its feature is the direct opposite of what
// is being asked. The card measured this with a number: a feature energy share of 0.001237 with
// the common normalisation against 0.5 with the separate one.
//
// WHAT IT BECAME
// The unit got a NAMED channel scale policy with two versions.
// The former one, joint-l2-v1, stayed the default of all the existing callers: their
// arithmetic did not change by a single bit. The new one, balanced-halves-v1, is available only
// through a separate named training entry, and with it each live channel is first
// brought to its own length, and then the former common normalisation leaves exactly
// half of the energy to each of the two live channels.
//
// THE LIMIT OF THIS FILE
// It is not proven here that equal weights of the channels are better for every consumer:
// the card directly keeps the general replacement on hold and names the price: the share
// of the short channel falls by 9.48%. What is proven is exactly that the scale became
// assignable and is observed by both sides of the memory, while the former scale is kept
// by default.
//
// The numbers of experiment P113 from the card were accepted by the project owner on 22 November 2026 as
// a fact and were not re-measured here: there is no long training, no counters for the sake of the check and
// no comparison of two arms on the full set in this file.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using ExperimentsV2.LogicalFlow;
using Tokenizer;
using VectorSearch;
// The output sink of the run is needed because the measured energy shares and the scores
// of the neighbours are an observation for a human, not a condition of acceptance.
using Xunit.Abstractions;

public sealed class KnnChannelBalanceTests(ITestOutputHelper output)
{
    // The vector width and the number of neighbours are the same as those of the donor of experiment P113.
    private const int Dimensions = 64;

    // One neighbour: what is checked is precisely the choice of the nearest, not the form of the list.
    private const int Neighbours = 1;

    // A long common text: eighty repetitions of one word, as in the load
    // row of the experiment's donor. It is exactly what drowned the feature channel.
    private static readonly string Filler = string.Join(' ', Enumerable.Repeat("module", 80));

    // The feature "review first, then edit" is what the question below asks about.
    //
    // WHY EXACTLY THIS SPELLING. The slot of a feature in the vector is chosen by the remainder
    // of dividing its hash by the channel width, so two features CAN get into
    // one slot, and then the feature channel stops distinguishing them at all. The pair
    // REVIEW_BEFORE_EDIT and EDIT_BEFORE_REVIEW is exactly such a case: it is
    // a permutation of the same words, and with a channel width of 32 both names land
    // in slot 6. The card separates this directly: "Normalisation does not fix a hash
    // collision", that is, a collision of names is a separate defect, not of this work.
    // So the harness takes a pair of names with DIFFERENT slots, and below this is checked
    // by an instrument, not taken on trust.
    private const string ReviewFirst = "ORDER_REVIEW_THEN_EDIT";

    // The opposite feature "edit first, then review", in its own slot.
    private const string EditFirst = "ORDER_EDIT_THEN_REVIEW";

    // Three lessons. The first and the third have ONE AND THE SAME request feature and different
    // texts; the second has the opposite feature, while its text matches the question
    // word for word. Such a set separates the two channels: by the feature the first
    // and the third are right, by the text the second.
    private static (string Id, string Text, string[] Predicates, string Answer)[] Lessons() =>
    [
        ("lesson-review", Filler + " review", [ReviewFirst], "ANSWER_REVIEW_FIRST"),
        ("lesson-edit", Filler + " " + string.Join(' ', Enumerable.Repeat("edit", 12)), [EditFirst], "ANSWER_EDIT_FIRST"),
        ("lesson-deploy", Filler + " " + string.Join(' ', Enumerable.Repeat("deploy", 12)), [ReviewFirst], "ANSWER_REVIEW_WITH_DEPLOY"),
    ];

    // The question of the main check: the text is WORD FOR WORD that of the second lesson, the request
    // feature is that of the first and the third. So the task is set by the feature, while the text
    // leads to the lesson with the opposite feature.
    private static string QueryText() => Lessons()[1].Text;

    // THE EXPECTATION, WRITTEN OUT INDEPENDENTLY OF THE UNIT'S CODE.
    //
    // From the formula of equal halves declared by the card: with two live channels
    // each channel gives exactly half of the final similarity. So a lesson whose
    // feature channel matched the request exactly receives from this channel alone
    // no less than 0.5, while a lesson whose feature channel did not match by a single slot
    // cannot receive more than 0.5 in all. So ANY lesson with a matching
    // feature must overtake ANY lesson with a non-matching one, however similar
    // the text may be. Of the two lessons with the matching feature the one whose text is
    // closer wins, and this is the first lesson.
    //
    // With the former scale the feature channel holds about 4/(6400+4) ≈ 0.000625
    // of the energy of a vector of eighty words, so the matching text wins,
    // that is, the lesson with the OPPOSITE feature.
    private const string ExpectedUnderBalancedScale = "ANSWER_REVIEW_FIRST";

    // The former scale chooses the lesson whose feature is the direct opposite of the request.
    private const string ExpectedUnderJointScale = "ANSWER_EDIT_FIRST";

    [Fact]
    public async Task LongTextNoLongerDrownsThePredicateChannel()
    {
        // A PRECONDITION OF THE HARNESS, checked by an instrument and not on trust: the two features
        // of this set must occupy DIFFERENT slots. If they collided in
        // one slot, their feature channels would become one and the same unit
        // vector, the cosine between them would give 1, the feature channel would add
        // the same half to all the lessons, and the choice would again be decided by the length of the text:
        // the check would silently stop checking the repair. A collision of names is
        // a separate defect, excluded from this work by the card.
        var tokenizerForPrecondition = ReferenceTokenizer();
        var reviewChannel = Vector(tokenizerForPrecondition, string.Empty, [ReviewFirst], KnnVectorizationPolicy.BalancedHalvesV1);
        var editChannel = Vector(tokenizerForPrecondition, string.Empty, [EditFirst], KnnVectorizationPolicy.BalancedHalvesV1);
        Assert.Equal(0.0f, Distances.CosineSimilarity(reviewChannel, editChannel), 6);

        // AN ORDINARY CALLER: real training and a real answer, without bypassing
        // the search. First the former scale: it stays the default.
        var legacy = KnnLogicalUnit<string, string>.Train(
            "unit-kcb-joint", "kcb-classifier", "kcb-domain",
            [.. Lessons().Select(ToLesson)], input => input,
            vectorDimensions: Dimensions, k: Neighbours);
        Assert.True(legacy.IsSuccess, legacy.ErrorMessage);

        // The default must name itself by the former policy in the manifest.
        Assert.Contains(
            $"knn-vectorization-policy:{KnnVectorizationPolicy.JointL2PolicyId}",
            legacy.Value!.Manifest.IngredientIds);

        // The same set of lessons on the NAMED scale of equal halves.
        var balanced = KnnLogicalUnit<string, string>.TrainWithVectorizationPolicy(
            "unit-kcb-balanced", "kcb-classifier", "kcb-domain",
            [.. Lessons().Select(ToLesson)], input => input,
            KnnVectorizationPolicy.BalancedHalvesV1,
            vectorDimensions: Dimensions, k: Neighbours);
        Assert.True(balanced.IsSuccess, balanced.ErrorMessage);

        // The named scale must name itself in the manifest precisely as itself: otherwise
        // a trained memory of equal halves cannot be told apart from outside from the former one.
        Assert.Contains(
            $"knn-vectorization-policy:{KnnVectorizationPolicy.BalancedHalvesPolicyId}",
            balanced.Value!.Manifest.IngredientIds);
        Assert.DoesNotContain(
            $"knn-vectorization-policy:{KnnVectorizationPolicy.JointL2PolicyId}",
            balanced.Value.Manifest.IngredientIds);

        // HERE IT IS, THE REPAIR. One and the same question, two scales, different neighbours.
        var underJoint = await Ask(legacy.Value, QueryText(), [ReviewFirst]);
        var underBalanced = await Ask(balanced.Value, QueryText(), [ReviewFirst]);

        // The former scale chooses the lesson with the opposite feature: the length
        // of the text decides, not the meaning of the request.
        Assert.Equal(ExpectedUnderJointScale, underJoint.Answer);

        // The agreed scale chooses the lesson whose request feature is the one that was asked about.
        Assert.Equal(ExpectedUnderBalancedScale, underBalanced.Answer);

        // An independent check of the same pair through the shared cosine: the prediction by
        // the declared formula must match what the real search returned.
        var jointArgmax = NearestByIndependentCosine(KnnVectorizationPolicy.JointL2V1, QueryText(), [ReviewFirst]);
        var balancedArgmax = NearestByIndependentCosine(KnnVectorizationPolicy.BalancedHalvesV1, QueryText(), [ReviewFirst]);
        Assert.Equal(ExpectedUnderJointScale, jointArgmax.Answer);
        Assert.Equal(ExpectedUnderBalancedScale, balancedArgmax.Answer);

        // And the declared bound of 0.5 from the independent expectation above: with equal
        // halves a matching feature gives no less than half, a non-matching one
        // no more than half.
        foreach (var (answer, score) in balancedArgmax.All)
        {
            // The only lesson with a NON-matching feature cannot take more
            // than half; both lessons with the matching feature cannot take less.
            if (answer == "ANSWER_EDIT_FIRST")
                Assert.True(score <= 0.5 + 1e-5, $"несовпавший признак дал {score}");
            else
                Assert.True(score >= 0.5 - 1e-5, $"совпавший признак дал {score}");
        }

        // AN OBSERVATION for a human, not a condition of acceptance: the numbers of the shares and scores themselves.
        output.WriteLine("Прежний масштаб joint-l2-v1: сосед " + underJoint.Answer
            + ", уверенность " + underJoint.Confidence
            + "; независимые оценки " + Describe(jointArgmax.All));
        output.WriteLine("Согласованный масштаб balanced-halves-v1: сосед " + underBalanced.Answer
            + ", уверенность " + underBalanced.Confidence
            + "; независимые оценки " + Describe(balancedArgmax.All));
    }

    [Fact]
    public void BothOneAndZeroChannelsFollowDeclaredPolicy()
    {
        // The arithmetic contract of the card, section 3, is checked directly on the
        // very vector builder that both sides of the memory use.
        // The subword vocabulary is trained IN THE SAME WAY as the unit's training does it:
        // the same texts, the same separator, the same vocabulary size.
        var tokenizer = ReferenceTokenizer();

        // Both channels are live: a long text and one request feature.
        var both = Vector(tokenizer, QueryText(), [ReviewFirst], KnnVectorizationPolicy.BalancedHalvesV1);
        var (bothText, bothPredicate) = ChannelEnergies(both);

        // Declared: half of the energy to each channel, the card's tolerance is 0.000001.
        Assert.Equal(0.5, bothText, 6);
        Assert.Equal(0.5, bothPredicate, 6);
        Assert.Equal(1.0, bothText + bothPredicate, 6);

        // Only text: there are no features. Declared 1 and 0, not half and half:
        // an empty channel is not invented.
        var textOnly = Vector(tokenizer, QueryText(), [], KnnVectorizationPolicy.BalancedHalvesV1);
        var (textOnlyText, textOnlyPredicate) = ChannelEnergies(textOnly);
        Assert.Equal(1.0, textOnlyText, 6);
        Assert.Equal(0.0, textOnlyPredicate, 6);

        // Only a feature: the text is empty. Declared 0 and 1.
        var predicateOnly = Vector(tokenizer, string.Empty, [ReviewFirst], KnnVectorizationPolicy.BalancedHalvesV1);
        var (predicateOnlyText, predicateOnlyPredicate) = ChannelEnergies(predicateOnly);
        Assert.Equal(0.0, predicateOnlyText, 6);
        Assert.Equal(1.0, predicateOnlyPredicate, 6);

        // There is not a single channel: zero remains, no division by zero happens.
        var nothing = Vector(tokenizer, string.Empty, [], KnnVectorizationPolicy.BalancedHalvesV1);
        Assert.All(nothing, value => Assert.Equal(0.0f, value));

        // AND NOW THE FORMER SCALE ON THE SAME INPUT, with an expectation computed
        // independently: the feature energy share equals 4/(text energy + 4), where
        // the text energy is gathered by the trained vocabulary and the described slot
        // rule, and 4 is the only feature with a weight of 2, squared.
        var joint = Vector(tokenizer, QueryText(), [ReviewFirst], KnnVectorizationPolicy.JointL2V1);
        var (jointText, jointPredicate) = ChannelEnergies(joint);
        var rawTextEnergy = IndependentRawTextEnergy(tokenizer, QueryText());
        var expectedJointPredicateShare = 4.0 / (rawTextEnergy + 4.0);

        // The former feature share must match the independent computation.
        Assert.Equal(expectedJointPredicateShare, jointPredicate, 6);

        // And it must be three orders of magnitude smaller than the declared half: this is exactly
        // the defect accepted by the owner as a fact.
        Assert.True(jointPredicate < 0.01, $"прежняя доля признаков {jointPredicate} не похожа на измеренный дефект");
        Assert.Equal(1.0, jointText + jointPredicate, 6);

        output.WriteLine("Наблюдение: энергия текста по независимому расчёту " + rawTextEnergy
            + "; прежняя доля признаков " + jointPredicate
            + " (ожидание независимо " + expectedJointPredicateShare + ")"
            + "; при равных половинах " + bothPredicate);
    }

    [Fact]
    public async Task WriterAndReaderUseSamePolicy()
    {
        // One policy for both sides of the memory. If writing went by equal
        // halves and reading by the former common norm, a question that repeats a lesson
        // word for word together with its features would stop matching
        // itself: its score would fall to about 0.72 instead of one.
        var balanced = KnnLogicalUnit<string, string>.TrainWithVectorizationPolicy(
            "unit-kcb-same-policy", "kcb-classifier", "kcb-domain",
            [.. Lessons().Select(ToLesson)], input => input,
            KnnVectorizationPolicy.BalancedHalvesV1,
            vectorDimensions: Dimensions, k: Neighbours);
        Assert.True(balanced.IsSuccess, balanced.ErrorMessage);

        // Each lesson must answer itself, and with an almost exact match.
        foreach (var lesson in Lessons())
        {
            var self = await Ask(balanced.Value!, lesson.Text, lesson.Predicates);
            Assert.Equal(lesson.Answer, self.Answer);
            Assert.True(self.Confidence >= 0.999, $"{lesson.Id}: уверенность {self.Confidence}");
        }

        // A named entry without a policy contradicts itself and must refuse
        // with a named code, not quietly return to the former scale.
        var unnamed = KnnLogicalUnit<string, string>.TrainWithVectorizationPolicy(
            "unit-kcb-no-policy", "kcb-classifier", "kcb-domain",
            [.. Lessons().Select(ToLesson)], input => input,
            null!, vectorDimensions: Dimensions, k: Neighbours);
        Assert.False(unnamed.IsSuccess);
        Assert.Equal("VECTORIZATION_POLICY_REQUIRED", unnamed.ErrorCode);
    }

    [Fact]
    public async Task EachChannelStillMovesTheResult()
    {
        // NEGATIVE CONTROL. "Agree the scale" must not mean
        // "zero out one channel" or "make the channels always equal". Each channel
        // must INFLUENCE the result separately: when only its number changes,
        // the result must change while the other channel is held unchanged.
        var balanced = KnnLogicalUnit<string, string>.TrainWithVectorizationPolicy(
            "unit-kcb-channels", "kcb-classifier", "kcb-domain",
            [.. Lessons().Select(ToLesson)], input => input,
            KnnVectorizationPolicy.BalancedHalvesV1,
            vectorDimensions: Dimensions, k: Neighbours);
        Assert.True(balanced.IsSuccess, balanced.ErrorMessage);

        // The base question: the text of the second lesson, the feature of the first and the third.
        var basis = await Ask(balanced.Value!, QueryText(), [ReviewFirst]);
        Assert.Equal("ANSWER_REVIEW_FIRST", basis.Answer);

        // ONLY THE FEATURE CHANNEL CHANGES: the text is the same word for word.
        var predicateChanged = await Ask(balanced.Value!, QueryText(), [EditFirst]);
        Assert.Equal("ANSWER_EDIT_FIRST", predicateChanged.Answer);
        Assert.NotEqual(basis.Answer, predicateChanged.Answer);

        // ONLY THE WORD CHANNEL CHANGES: the request feature is the same.
        var textChanged = await Ask(balanced.Value!, Lessons()[2].Text, [ReviewFirst]);
        Assert.Equal("ANSWER_REVIEW_WITH_DEPLOY", textChanged.Answer);
        Assert.NotEqual(basis.Answer, textChanged.Answer);

        // No channel is zeroed out and the channels are not always equal: three different results on
        // three questions, each time from a change of exactly one channel.
        Assert.Equal(3, new[] { basis.Answer, predicateChanged.Answer, textChanged.Answer }
            .Distinct(StringComparer.Ordinal).Count());

        output.WriteLine("Отрицательный контроль: опора " + basis.Answer
            + " (" + basis.Confidence + "); сменили только признак -> " + predicateChanged.Answer
            + " (" + predicateChanged.Confidence + "); сменили только текст -> " + textChanged.Answer
            + " (" + textChanged.Confidence + ")");
    }

    // A lesson in the form that the unit's training accepts.
    private static LogicalKnnTrainingExample<string, string> ToLesson(
        (string Id, string Text, string[] Predicates, string Answer) row)
        => new(row.Id, row.Text, row.Answer, row.Predicates, ["kcb-domain"], [row.Id]);

    // Addressing the trained unit by the ORDINARY path: the same request and the same
    // feature carrier that the product uses.
    private static async Task<(string Answer, double Confidence)> Ask(
        KnnLogicalUnit<string, string> unit, string text, string[] predicates)
    {
        var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-kcb", "unit-kcb", "kcb-classifier", "kcb-domain", text,
            new LogicalExecutionFlags(),
            predicates.Length == 0
                ? new Dictionary<string, object>()
                : new Dictionary<string, object> { ["predicate_ids"] = predicates }));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return (result.Value!.Output, result.Value.Confidence);
    }

    // A subword vocabulary trained exactly as the unit trains it: the texts of the
    // lessons joined by the environment's line break and the same vocabulary size of 320.
    private static BpeTokenizer ReferenceTokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Join(Environment.NewLine, Lessons().Select(row => row.Text)), vocabSize: 320);
        return tokenizer;
    }

    // Building the vector with the same participant that both sides
    // of the memory use. The features are already brought to upper case and trimmed, so
    // the normalisation of the features here is identical to the product one.
    private static float[] Vector(BpeTokenizer tokenizer, string text, string[] predicates, KnnVectorizationPolicy policy)
        => KnnLogicalUnit<string, string>.Vectorize(
            tokenizer, text, new HashSet<string>(predicates, StringComparer.Ordinal), Dimensions, policy);

    // The energy of each channel: the sum of the squares of its own coordinates.
    private static (double Text, double Predicate) ChannelEnergies(float[] vector)
    {
        var half = Math.Max(1, vector.Length / 2);
        var text = 0.0;
        var predicate = 0.0;
        for (var index = 0; index < half; index++)
            text += (double)vector[index] * vector[index];
        for (var index = half; index < vector.Length; index++)
            predicate += (double)vector[index] * vector[index];
        return (text, predicate);
    }

    // An INDEPENDENT computation of the word channel's energy BEFORE any normalisation: the tokens
    // of the trained vocabulary are laid out by the described slot rule, each with
    // weight 1, then the sum of the squares of the slots is taken. The unit's code takes no
    // part here.
    private static double IndependentRawTextEnergy(BpeTokenizer tokenizer, string text)
    {
        var width = Math.Max(1, Dimensions / 2);
        var slots = new double[width];
        foreach (var token in tokenizer.Encode(text))
            slots[Math.Abs(token) % width] += 1.0;
        return slots.Sum(slot => slot * slot);
    }

    // An INDEPENDENT prediction of the nearest neighbour: the project's shared cosine computes
    // the score of each lesson, and the largest wins. The unit's search takes no part
    // here, so there is something to compare its answer with.
    private static (string Answer, (string Answer, double Score)[] All) NearestByIndependentCosine(
        KnnVectorizationPolicy policy, string queryText, string[] queryPredicates)
    {
        var tokenizer = ReferenceTokenizer();
        var query = Vector(tokenizer, queryText, queryPredicates, policy);
        var scored = Lessons()
            .Select(row => (row.Answer, Score: (double)Distances.CosineSimilarity(
                query, Vector(tokenizer, row.Text, row.Predicates, policy))))
            .ToArray();
        return (scored.OrderByDescending(pair => pair.Score).First().Answer, scored);
    }

    // A human-readable observation line over all the lessons.
    private static string Describe((string Answer, double Score)[] scored)
        => string.Join("; ", scored.Select(pair => pair.Answer + " " + pair.Score));
}
