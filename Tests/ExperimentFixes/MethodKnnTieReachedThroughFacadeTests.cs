// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the same transfer FIX-KNN-TIE-01, but through the ORDINARY FACADE and not through
// the predictor directly: "equal votes of neighbours by methods are resolved
// by closeness" (transfer queue row `124-S08`, the twenty-first row of the register
// of fixes from the experiments, the section on the grounds of usefulness number 75).
//
// Why a second file is needed if the acceptance of the predictor is already accepted. The neighbouring file
// `MethodKnnTieIsResolvedByDistanceTests.cs` creates `MethodKnnPredictor` itself and
// sets the number of neighbours for it. It proves the logic of the vote but does NOT prove that
// the production road reaches this logic. The transfer card requires precisely the second:
// "Run native targeted tests and the ordinary facade with the predictor being reached".
// This file closes the second half: the same gap, but observed where an ordinary
// consumer will see it, in the field `PredictedNextMethodType` of the result of an ordinary
// compilation.
//
// How the production road differs from the already accepted check of the predictor:
//   - the number of neighbours is set by the facade itself, there are FIVE of them, and here it is not substituted
//     (`12.SemanticCompiler/SemanticCompilerFacade.cs`, line 46);
//   - the facade answers only with the flag switched on, the C# stack and no fewer than FOUR
//     trained pairs (the same place, line 370);
//   - the facade's query is the LAST extracted method of the source (`extracted.Value[^1]`,
//     line 377), whereas the acceptance of the predictor takes the FIRST;
//   - training goes by the ordinary entry `TrainMethodKnn`, not by a direct `Train`.
//
// A FINDING ABOUT REACHABILITY, discovered by the first run of these checks and kept
// here because it explains the form of their input. The four exam sources
// of the panel of experiment eighty-five, fed into the ordinary facade AS THEY ARE, do not reach
// the prediction of the method at all: ordinary compilation rejects them much earlier
// with the refusal `No predicates extracted`. The reason is read from the live code: the feature
// guard `LogicExtractor.Extract` is called before the prediction
// (`SemanticCompilerFacade.cs`, lines 147–150), while `SemanticTokenizerPipeline`
// returns the features of the tree only when there are no fewer than four of them and otherwise gives
// word tokens, which are not mapped into the feature table
// (`Compression/SemanticTokenizerPipeline.cs`, line 62). So each query
// here is accompanied by a LEADING method that carries a feature. It stands FIRST, while
// the measured panel method stays LAST, that is, it is exactly the one that gets into
// the facade's query. That the carrier does not distort the measurement the check proves itself:
// the feature set of the last method is compared with the feature set of the same method
// extracted from the original panel source of one method.
//
// A SECOND FINDING ABOUT REACHABILITY, discovered by the second run. Even after passing the feature
// guard the query still received an EMPTY answer. The reason is read from the live
// code: the prediction of the method is performed only with the C# stack
// (`SemanticCompilerFacade.cs`, line 370), while the stack detector in the ordinary facade
// is not trained and so decides by voting over a FIXED list of seventeen
// marker words (`Routing/StackDetector.cs`, the marker set and the method `PredictByMarkers`).
// The words `class`, `void`, `int`, `if`, `return`, `for` are NOT in this list, so
// a short panel source is recognised as `Generic`, and the prediction of the method
// is skipped. So the query's class is declared with the word `sealed`: this is one of
// the seventeen C# markers. The marker stands in the CLASS DECLARATION, not in the body of the measured
// method, so it does not change the feature set of the method, and the equality of the sets
// is still proved by the check.
//
// THE LIMIT OF THE FEATURE COMPARISON (added on 10.11.2026 when the slice's evidence was repaired). The equality
// of the feature sets of the bare and the reachable forms (`LastMethodFeatures`) is computed on the RAW
// text of the query: both sets are extracted by a call of `MethodExtractor.Extract` on the source
// as it is. The production facade extracts methods from the NORMALISED text: ordinary
// compilation first runs the source through `RegexPreprocessor.Normalize` when
// the preprocessing flag is on and the stack is determined as C#
// (`12.SemanticCompiler/SemanticCompilerFacade.cs`, lines 132–135), and normalisation
// cuts out XML documentation, block and line comments, string literals and
// extra empty lines (`12.SemanticCompiler/RegexPreprocessor.cs`, lines 16–30).
// For the inputs of this file there is no difference: none of the eight query texts (four
// bare forms and four reachable ones) has comments, string literals or
// empty lines, so the normalised text matches the raw one and the extracted methods
// are the same. But the assertion of the check does NOT PROVE THIS: it does not call normalisation and
// does not compare the method's features before and after it. Had a comment or
// a string literal got into the query, the facade would measure a method extracted from another text than the one
// on which the check computes the features, and the equality of the sets would not notice this.
//
// The references are not invented and not taken from the product's output. The four training texts and
// the four queries with the labels `Guard`, `Guard`, `Loop`, `Loop` are carried over word for word from
// the already accepted acceptance of the predictor, which in turn took them from
// the frozen host of experiment eighty-five. The edit after the first red
// run concerned ONLY the input, not a single expected answer is changed; the grounds and
// the record of the old/new expectation are in the expectation file
// `artifacts/fbe/FIX-R21/attempt-0001/expectation-before-run.md`.
//
// WHAT THIS ACCEPTANCE DOES NOT PROVE. There is no held-out sample here: four queries and
// four trained pairs are the panel of the experiment, not a held-out set. There is no
// checkpoint. There is no ablation. There is no fresh load. There is no continued training from a saved
// state. The quality of training is not measured by any number. A vote weight by
// distance is neither introduced nor checked: that is a separate unchecked hypothesis.
// The composition and the number of neighbours are neither checked nor changed. Exactly one thing is proven: on
// the production road of the ordinary facade a tied vote is resolved by distance, while
// an uneven one is still decided by the number of votes.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using SemanticCompiler;
using SemanticCompiler.Prediction;

public sealed class MethodKnnTieReachedThroughFacadeTests
{
    // The four training texts of the production panel of experiment eighty-five, word for word from
    // the already accepted acceptance of the predictor. Each file gives exactly one pair
    // "method, next method", so four files give four pairs.
    private const string TrainGuardAsync =
        "class GA{void A(int x){if(x<0)return;} async System.Threading.Tasks.Task B(int x){if(x<0)return;await System.Threading.Tasks.Task.Delay(1);}}";
    private const string TrainLoop =
        "class LP{void A(){for(int i=0;i<2;i++){}} void B(){for(int i=0;i<3;i++){}}}";
    private const string TrainErrorHandling =
        "class EH{void A(int x){try{}catch{}} void B(int x){try{}catch{}}}";
    private const string TrainSimple =
        "class SP{void A(){int a=1;} void B(){int b=2;}}";

    // The label that goes FIRST in the alphabet among the labels of this panel. Before the transfer
    // a tied vote gave the answer precisely to it; here it serves as a negative
    // landmark: not a single query of the panel must receive it.
    private const string LabelThatWonBeforeTheFix = "ErrorHandling";

    // The four exam queries of the panel. Each has two forms of one and the same
    // measured method: the bare panel form is the reference of the features, and the reachable
    // form with a leading method that carries a feature is what is really fed to the facade.
    private static (string Name, string Bare, string Reachable, string Gold)[] ExamQueries() =>
    [
        ("guard-0",
            "class Q{void Q1(int n){if(n<0)return;}}",
            "sealed class Q{void Carrier(string probe){if (probe == null) { return; }} void Q1(int n){if(n<0)return;}}",
            "Guard"),
        ("guard-1",
            "class Q{void Q2(int n){if(n<1)return;}}",
            "sealed class Q{void Carrier(string probe){if (probe == null) { return; }} void Q2(int n){if(n<1)return;}}",
            "Guard"),
        ("loop-0",
            "class Q{void Q3(){for(int j=0;j<4;j++){}}}",
            "sealed class Q{void Carrier(string probe){if (probe == null) { return; }} void Q3(){for(int j=0;j<4;j++){}}}",
            "Loop"),
        ("loop-1",
            "class Q{void Q4(){for(int j=1;j<5;j++){}}}",
            "sealed class Q{void Carrier(string probe){if (probe == null) { return; }} void Q4(){for(int j=1;j<5;j++){}}}",
            "Loop")
    ];

    // A training panel with a TIED vote: four files give four pairs with four
    // DIFFERENT labels, so each label has exactly one vote with five neighbours.
    private static IReadOnlyList<string> TiedVotePanel() =>
        [TrainGuardAsync, TrainLoop, TrainErrorHandling, TrainSimple];

    // A training panel with an UNEVEN vote, assembled from the same panel: the text about
    // the loop is fed twice, so the loop label receives TWO votes against one for
    // the guard and one for error handling. There is no tie here at all.
    private static IReadOnlyList<string> UntiedMajorityPanel() =>
        [TrainLoop, TrainLoop, TrainGuardAsync, TrainErrorHandling];

    // The ordinary facade of the production road: a constructor without arguments, that is, the flag
    // that switches on the method predictor is true by default, and the number of neighbours
    // stays the facade's (five). A predictor of one's own is deliberately NOT passed here.
    private static SemanticCompilerFacade TrainedOrdinaryFacade(IReadOnlyList<string> panel)
    {
        // The facade is created exactly as a production consumer creates it.
        var facade = new SemanticCompilerFacade();

        // Training goes by the facade's ordinary entry, not by a direct call of the predictor.
        facade.TrainMethodKnn(panel);

        // The ready trained facade is returned to the calling check.
        return facade;
    }

    // The answer of an ordinary compilation to one source: the very field that
    // an ordinary consumer of the compilation result sees.
    private static string? FacadeAnswer(SemanticCompilerFacade facade, string source)
    {
        // An ordinary full compilation is called, not an internal prediction method.
        var compiled = facade.Compile(source);

        // The compilation must complete successfully: otherwise there is simply no answer, and
        // the further comparison of labels would be a comparison with emptiness.
        Assert.True(compiled.IsSuccess, compiled.ErrorMessage);

        // The predicted category of the next method is given out, the observable output.
        return compiled.Value!.PredictedNextMethodType;
    }

    // The trained state of the predictor that lives INSIDE the facade. It is read by reflection in the same
    // way as in the existing check of the enabling flags
    // (`Tests/E13E14FeatureFlagTests.cs`, the auxiliary method of reading a field).
    // Needed so that an empty answer of the facade cannot be confused with a lack of training.
    private static int FacadeTrainedPairs(SemanticCompilerFacade facade)
    {
        // The private field of the facade in which its own predictor lies is found.
        var field = facade.GetType().GetField("_methodKnn", BindingFlags.Instance | BindingFlags.NonPublic);

        // The field must exist: otherwise the harness of the check looks in the wrong place.
        Assert.NotNull(field);

        // The field's value is cast to the type of the method predictor.
        var predictor = Assert.IsType<MethodKnnPredictor>(field.GetValue(facade));

        // The number of trained pairs of this predictor is returned.
        return predictor.TrainingSize;
    }

    // The set of structural features of the LAST method of a source: exactly the method
    // that the ordinary facade takes as the query.
    private static HashSet<string> LastMethodFeatures(string source)
    {
        // The methods of the source are extracted with the same extractor with which the facade takes them.
        var extracted = MethodExtractor.Extract(source);

        // The extraction must succeed, otherwise the query does not reach the predictor.
        Assert.True(extracted.IsSuccess, extracted.ErrorMessage);

        // The feature set of the last method is returned, in declaration order.
        return extracted.Value![^1].KindBag;
    }

    // An independent oracle of "which label the NEAREST pair has": a predictor with ONE
    // neighbour. With one neighbour a tied vote never happens at all, so its answer
    // by construction belongs to the nearest pair. This predictor is NOT passed into
    // the facade and does not take part in the production road: it is only the harness of the check.
    private static string NearestPairLabel(IReadOnlyList<string> panel, string querySource)
    {
        // The methods of the panel are assembled by the same file numbering rule by which
        // the facade's ordinary entry assembles them: the file number equals its position in the list.
        var methods = new List<PackedMethod>();

        // The file number grows together with the position of the source in the panel.
        short fileId = 0;

        // All the texts of the panel are gone through in their original order.
        foreach (var source in panel)
        {
            // From each text its methods are extracted with its own number.
            var extracted = MethodExtractor.Extract(source, fileId++);

            // The extraction must succeed: otherwise the harness of the check is unreliable.
            Assert.True(extracted.IsSuccess, extracted.ErrorMessage);

            // The extracted methods are added to the common list in the same order.
            methods.AddRange(extracted.Value!);
        }

        // An oracle with exactly one neighbour is created.
        var oracle = new MethodKnnPredictor(k: 1);

        // The oracle is trained on the same pairs as the production facade.
        oracle.Train(methods);

        // The query is taken in the same way as the facade takes it: the last method of the source.
        var queryMethods = MethodExtractor.Extract(querySource, fileId: 99);

        // The extraction of the query must succeed for the same reason.
        Assert.True(queryMethods.IsSuccess, queryMethods.ErrorMessage);

        // The label of the nearest trained pair is returned.
        return oracle.Predict(queryMethods.Value![^1]);
    }

    [Fact]
    public void ThroughOrdinaryFacade_ThePredictorIsActuallyReached()
    {
        // This case proves REACHABILITY: without it the two next cases
        // could "pass" on an empty answer without checking anything. It also
        // proves that the method that carries a feature does not distort the measurement.
        var facade = TrainedOrdinaryFacade(TiedVotePanel());

        // The facade's amount of training is exactly the one at which the production route already answers:
        // four pairs, which is its answer threshold.
        Assert.Equal(4, FacadeTrainedPairs(facade));

        // The known method categories that the vote is able to return.
        var knownLabels = new[] { "Guard", "Loop", "Simple", "Mixed", "ErrorHandling", "Async" };

        // Each of the four exam queries of the panel is checked.
        foreach (var exam in ExamQueries())
        {
            // The bare panel form contains exactly one method, the measured one.
            Assert.Single(MethodExtractor.Extract(exam.Bare).Value!);

            // The reachable form contains two methods: the feature carrier and the measured one.
            Assert.Equal(2, MethodExtractor.Extract(exam.Reachable).Value!.Count);

            // The main proof of the absence of distortion: the feature set of the last
            // method of the reachable form matches the feature set of the only
            // method of the bare panel form. So the same method with the same
            // features is measured, and the distances to the trained pairs did not change.
            Assert.Equal(LastMethodFeatures(exam.Bare), LastMethodFeatures(exam.Reachable));

            // The facade is asked through an ordinary compilation on the reachable form.
            var answer = FacadeAnswer(facade, exam.Reachable);

            // The answer is not empty: the flag is on, the stack is recognised as C#, the amount of training
            // is enough, that is, the production road really reached the vote.
            Assert.NotNull(answer);

            // The answer belongs to a known set of categories, not to an arbitrary string.
            Assert.Contains(answer, knownLabels);
        }
    }

    [Fact]
    public void ThroughOrdinaryFacade_EachExamQueryGetsItsNearestPairLabel()
    {
        // A POSITIVE CASE and the only one that must turn red when
        // the closeness rule is removed. On this panel the vote is TIED: one vote
        // per label with five neighbours. Before the transfer the first label in the alphabet won,
        // and all four queries received `ErrorHandling`, although their nearest pairs
        // are different. After the transfer, with equal votes the group that has
        // a neighbour closer to the query ranks higher.
        var facade = TrainedOrdinaryFacade(TiedVotePanel());

        // All four exam queries of the panel are checked.
        foreach (var exam in ExamQueries())
        {
            // The answer is read from the production road of the ordinary facade.
            var answer = FacadeAnswer(facade, exam.Reachable);

            // The answer equals the reference label of the nearest pair, not the first in the alphabet.
            Assert.Equal(exam.Gold, answer);

            // The same assertion from the other side: the label that won before the transfer
            // because of the spelling of its name must not go to a single query of the panel.
            Assert.NotEqual(LabelThatWonBeforeTheFix, answer);
        }
    }

    [Fact]
    public void ThroughOrdinaryFacade_AnUntiedMajorityStillOutranksTheNearestNeighbour()
    {
        // A CONTROL (NEGATIVE) CASE: "does not break the legitimate". Closeness
        // is the resolution of a TIE, not a new power over the number of votes. If
        // the transfer made distance more important than votes, the answer here would change from
        // the majority label to the label of the nearest neighbour. This case must
        // stay green both before the transfer and after it, and under a mutation of the product.
        var panel = UntiedMajorityPanel();

        // The first exam query is taken: its nearest pair bears the guard label.
        var query = ExamQueries()[0];

        // An independent oracle with one neighbour names the label of the nearest pair.
        var nearestLabel = NearestPairLabel(panel, query.Reachable);

        // First we make sure that the harness really is about a divergence: the nearest
        // pair bears the guard label, while the loop owns the majority on this panel. Without this
        // check the case could pass for an accidental reason.
        Assert.Equal("Guard", nearestLabel);

        // The same query is given to the ordinary facade on the panel with an uneven vote.
        var answer = FacadeAnswer(TrainedOrdinaryFacade(panel), query.Reachable);

        // The MAJORITY label wins, it has two votes against one.
        Assert.Equal("Loop", answer);

        // And this is NOT the label of the nearest neighbour: the order of the mechanism's rules is preserved,
        // first the number of votes, and only when they are equal the distance.
        Assert.NotEqual(nearestLabel, answer);
    }
}
