// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of transfer FIX-KNN-TIE-01: a tied vote of the method predictor
// is resolved by the distance to the nearest neighbour, not by the spelling of the label.
//
// What was wrong. The vote counted only the number of votes, and on equality an ordinal
// comparison of the label's name decided. The production route creates the predictor with five
// neighbours (`12.SemanticCompiler/SemanticCompilerFacade.cs`, line 46) and
// answers starting from four trained pairs (line 370). On a set of "one
// pair per label" the vote comes out TIED, one vote per label, and the label that is first
// in the alphabet wins. Measured by experiment eighty-five on the production setting:
// all four exam queries received `ErrorHandling`, although their nearest
// pairs are different, and the old accuracy of the label fell from four out of four with
// one neighbour to ZERO out of four with five.
//
// Why this is a logical error, not a setting. For all four queries
// the nearest pair matched the query COMPLETELY (a distance of zero by the raw
// readings of the experiment), and the vote still gave the answer to another label. The spelling
// of a label has nothing to do with the query.
//
// The references are taken from existing sources, not invented:
//   - the number of neighbours of the production route and its address are from the existing check
//     `Tests/ExperimentFixes/MethodKnnExpressionBodyLearningTests.cs`, where the same
//     constant `ProductionNeighbours` equals five;
//   - the invariant "twenty-four pairs answer with their own continuation" is from the same
//     check, the method `AtProductionNeighbours_EveryLearnedPairAnswersItsOwnTarget`,
//     together with its training forms;
//   - the four training texts and the four queries with reference labels are word for word
//     from the frozen host of experiment eighty-five
//     (`experiments-v2/RP01-MICRO/P8501/Program.cs`, lines 61–71 and 458–464);
//   - the product's expected answers before the change are from its raw readings
//     (`.../results/attempt-0001/panel-production.json`): with five neighbours
//     `ErrorHandling` on all four queries, with one neighbour `Guard`,
//     `Guard`, `Loop`, `Loop`.
//
// Which checks failed BEFORE the change: the first three. The last two passed before it too
// and must pass after it: this is the "does not break the legitimate" side.
//
// What this acceptance does NOT prove. It does not measure quality on a held-out
// sample: four queries and four training pairs are the panel of the experiment, not
// a held-out set. It does not claim a trained capability: this unit has no
// checkpoint, no ablation, no fresh load and no continued training.
// It does not introduce a vote weight by distance: that is a separate
// unchecked hypothesis, recorded in the register as a proposal of the experiment's card.

namespace LlmFromScratch.Tests.ExperimentFixes;

using SemanticCompiler.Prediction;

public sealed class MethodKnnTieIsResolvedByDistanceTests
{
    // The product number of neighbours: the same address and the same value as in the neighbouring
    // existing check of this predictor.
    private const int ProductionNeighbours = 5;

    // The four training texts of the production panel of experiment eighty-five, word for word.
    // Each file gives exactly one pair "method, next method", so four
    // files give four pairs, one per label.
    private const string TrainGuardAsync =
        "class GA{void A(int x){if(x<0)return;} async System.Threading.Tasks.Task B(int x){if(x<0)return;await System.Threading.Tasks.Task.Delay(1);}}";
    private const string TrainLoop =
        "class LP{void A(){for(int i=0;i<2;i++){}} void B(){for(int i=0;i<3;i++){}}}";
    private const string TrainErrorHandling =
        "class EH{void A(int x){try{}catch{}} void B(int x){try{}catch{}}}";
    private const string TrainSimple =
        "class SP{void A(){int a=1;} void B(){int b=2;}}";

    // The four exam queries of the panel with the reference labels, word for word.
    private static (string Name, string Source, string Gold)[] ExamQueries() =>
    [
        ("guard-0", "class Q{void Q1(int n){if(n<0)return;}}",     "Guard"),
        ("guard-1", "class Q{void Q2(int n){if(n<1)return;}}",     "Guard"),
        ("loop-0",  "class Q{void Q3(){for(int j=0;j<4;j++){}}}",  "Loop"),
        ("loop-1",  "class Q{void Q4(){for(int j=1;j<5;j++){}}}",  "Loop")
    ];

    // The training set of the production panel: four files, each with its own number.
    private static List<PackedMethod> ProductionTraining()
    {
        var methods = new List<PackedMethod>();
        short fileId = 0;
        foreach (var source in new[] { TrainGuardAsync, TrainLoop, TrainErrorHandling, TrainSimple })
        {
            var extracted = MethodExtractor.Extract(source, fileId++);
            Assert.True(extracted.IsSuccess, extracted.ErrorMessage);
            methods.AddRange(extracted.Value!);
        }

        return methods;
    }

    // The query is the first method of its file, as in the experiment host.
    private static PackedMethod Query(string source)
    {
        var extracted = MethodExtractor.Extract(source, fileId: 99);
        Assert.True(extracted.IsSuccess, extracted.ErrorMessage);
        return extracted.Value![0];
    }

    // A trained predictor with the given number of neighbours.
    private static MethodKnnPredictor Trained(int neighbours, List<PackedMethod> methods)
    {
        var predictor = new MethodKnnPredictor(k: neighbours);
        predictor.Train(methods);
        return predictor;
    }

    [Fact]
    public void AtProductionNeighbours_EachExamQueryGetsItsNearestPairLabel()
    {
        // BEFORE THE CHANGE THIS CHECK FAILED on the very first query: the vote was tied, and
        // the product gave `ErrorHandling` to all four queries, because "E"
        // goes first among `ErrorHandling`, `Guard`, `Loop`, `Mixed`.
        var methods = ProductionTraining();
        var predictor = Trained(ProductionNeighbours, methods);

        // The amount of training is exactly the one at which the production route already answers.
        Assert.Equal(4, predictor.TrainingSize);

        foreach (var exam in ExamQueries())
        {
            Assert.Equal(exam.Gold, predictor.Predict(Query(exam.Source)));
        }
    }

    [Fact]
    public void AtProductionNeighbours_TheAnswerEqualsTheOneNeighbourAnswer()
    {
        // A second way of saying the same, and it does not depend on the reference labels:
        // with one neighbour a tied vote never happens at all, and the answer is known
        // to belong to the nearest pair. The change must bring the answer with five
        // neighbours to the answer with one, on a set where the vote is tied.
        var methods = ProductionTraining();
        var atFive = Trained(ProductionNeighbours, methods);
        var atOne = Trained(1, methods);

        foreach (var exam in ExamQueries())
        {
            var query = Query(exam.Source);
            Assert.Equal(atOne.Predict(query), atFive.Predict(query));
        }
    }

    [Fact]
    public void ALabelThatSortsLastStillWinsWhenItIsNearest()
    {
        // The invariant "the spelling of the label does not decide", checked from the other side:
        // here the nearest pair bears the label that is LAST in the alphabet of the four.
        // Before the change the first in the alphabet won, that is, exactly the opposite one.
        var methods = ProductionTraining();
        var query = Query("class Q{void Q5(){int z=9;}}");
        var nearestLabel = Trained(1, methods).Predict(query);

        // First we make sure that the harness really is about the last label:
        // otherwise the check would pass for an accidental reason.
        Assert.Equal("Mixed", nearestLabel);
        Assert.Equal("ErrorHandling", new[] { "ErrorHandling", "Guard", "Loop", "Mixed" }
            .OrderBy(label => label, StringComparer.Ordinal).First());

        Assert.Equal(nearestLabel, Trained(ProductionNeighbours, methods).Predict(query));
    }

    [Fact]
    public void AnUntiedVoteIsNotChanged()
    {
        // The "does not break the legitimate" side. This check passed before the change too:
        // the invariant is taken from an existing permanent check of the platform: on
        // twenty-four pairs with five neighbours each pair answers with its own
        // continuation, because the vote there is NOT tied.
        var methods = new List<PackedMethod>();
        short fileId = 0;
        for (var copy = 1; copy <= 6; copy++)
        {
            foreach (var source in VolumeForms(copy))
            {
                var extracted = MethodExtractor.Extract(source, fileId++);
                Assert.True(extracted.IsSuccess, extracted.ErrorMessage);
                methods.AddRange(extracted.Value!);
            }
        }

        var predictor = Trained(ProductionNeighbours, methods);
        Assert.Equal(24, predictor.TrainingSize);

        var correct = 0;
        for (var index = 0; index < methods.Count - 1; index++)
        {
            if (methods[index].FileId != methods[index + 1].FileId ||
                methods[index + 1].IndexInFile != methods[index].IndexInFile + 1)
            {
                continue;
            }

            var expected = MethodKnnPredictor.CanonicalType(methods[index + 1].KindBag);
            if (predictor.Predict(methods[index]) == expected)
                correct++;
        }

        Assert.Equal(24, correct);
    }

    [Fact]
    public void EmptyTrainedMemoryStillAnswersTheAbsenceCode()
    {
        // An invariant that the change has no right to touch: with an empty trained
        // memory the answer stays the former code of absence. The trained state is not
        // replaced with anything, and the change does not enter this path.
        var predictor = new MethodKnnPredictor(k: ProductionNeighbours);

        Assert.Equal(0, predictor.TrainingSize);
        Assert.Equal("Mixed", predictor.Predict(Query("class Q{void Q6(){int z=9;}}")));
    }

    // The four forms of the training file from the existing check of the platform: a one-liner
    // with a block twin and both block ones, in the asynchronous and the ordinary form.
    private static string[] VolumeForms(int copy) =>
    [
        $"class A{copy}{{async Task<int> M()=>await R();async Task<int> N(){{return await R();}}}}",
        $"class B{copy}{{async Task<int> M(){{return await R();}}async Task<int> N(){{return await R();}}}}",
        $"class C{copy}{{int M()=>Calc();int N(){{return Calc();}}}}",
        $"class D{copy}{{int M(){{return Calc();}}int N(){{return Calc();}}}}"
    ];
}
