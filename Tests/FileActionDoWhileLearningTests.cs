// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using LlmFromScratch.Tests.ExperimentFixes;
using SemanticCompiler;
using SemanticCompiler.Prediction;
using Xunit.Abstractions;

// A PERMANENT TEST of the training label for a loop with a postcondition (row 62 of the transfer
// queue, the work identifier FIX-NKU, the card about the label of the do loop).
//
// WHAT EXACTLY IS PROVEN HERE, in human words. The labeller of lessons decides
// whether a file needs the advice "add a loop". It gives this advice when a method accepts
// a collection and does NOT iterate over it with a loop. The question "is there a loop in the method"
// was asked through three kinds of loop: over a collection, with a counter and with a precondition. C#
// has a fourth kind, a loop with a postcondition, whose condition stands at the end of the body.
// It was not in the enumeration, so a method that iterates over an array with precisely such a loop
// was read as "there is no loop" and received into the memory the advice "add a loop", a knowingly
// false training label that the training then memorised.
//
// WHERE THE EXPECTED VALUES COME FROM. Each expectation is written out here by hand by
// the rules of the labeller and not obtained by a call of the labeller itself: otherwise the test
// would ask the defendant for its own verdict. The derivation for each source
// is written out in the comment next to it in the order of the rules: first the null
// guard, then the absence of a loop, then the extraction of a method, then the residual
// advice.
//
// WHY THERE IS A NEGATIVE CONTROL HERE, and without it everything else is worth
// nothing. The flag "there is a loop in the method" can be "repaired" so that it becomes true
// ALWAYS, and then the advice "add a loop" will disappear altogether, including where it is
// right. Therefore next to the target case stands a method without any loop at all: it
// must still receive the advice "add a loop".
//
// WHAT THIS TEST DOES NOT DO. It does not measure the accuracy of the exam, does not compare the two
// arms of the experiment and does not re-check the number recorded by the owner, "a really needed loop
// is recognised 1/1 → 0/1": this is an accepted fact and not an object of measurement here. It does not
// assert that the memory has learned to distinguish tasks: the vote of the neighbours is checked
// by the former tests of the predictor and not by this one.
public sealed class FileActionDoWhileLearningTests
{
    // The output receiver of the run. It is needed because the readings printed through
    // Console leave the test host in the code page of the Windows console, and
    // Russian letters in the log turn into question marks. Through this receiver
    // the readings get into the results file of the run as they are.
    private readonly ITestOutputHelper _output;

    // xUnit passes the output receiver into the constructor.
    public FileActionDoWhileLearningTests(ITestOutputHelper output) => _output = output;

    // THE TARGET CASE: the method accepts an array and iterates over it with a loop with a postcondition.
    //
    // The derivation by hand by the rules of the labeller. There is no condition with a null check
    // in the body, there are no member accesses through a dot, so the branch of the advice about
    // a null check is not chosen. The parameter is written as `int[]`,
    // so "accepts a collection" is true. There IS a loop in the body, so the advice
    // "add a loop" is not due. There are four different kinds of statements in the body
    // (a variable declaration, a loop with a postcondition, an expression statement, a return),
    // the threshold of extracting a method is more than six, so this branch is not chosen either.
    // The residual advice "add a method" remains.
    private const string PostConditionLoopSource = """
        public sealed class PostConditionWalker
        {
            public int Sum(int[] items, int count)
            {
                var total = 0;
                var index = 0;
                do
                {
                    total += index;
                    index++;
                }
                while (index < count);
                return total;
            }
        }
        """;

    // THE NEGATIVE CONTROL: the method accepts an array and does NOT iterate over it in any way.
    //
    // The derivation by hand. There is no null check and there are no accesses through a dot.
    // "Accepts a collection" is true, there is no loop in the body at all, so it is precisely
    // the advice "add a loop" that is chosen. This is the only source of the file for which
    // the right answer is "add a loop".
    private const string NoLoopSource = """
        public sealed class NoLoopWalker
        {
            public int Sum(int[] items, int count)
            {
                var total = 0;
                return total;
            }
        }
        """;

    // FORMER KIND 1: a loop over a collection. The conclusion is the same as for the target case:
    // there is a loop, so the residual advice is "add a method".
    private const string ForEachLoopSource = """
        public sealed class ForEachWalker
        {
            public int Sum(int[] items, int count)
            {
                var total = 0;
                foreach (var item in items)
                {
                    total += item;
                }

                return total;
            }
        }
        """;

    // THE SECOND SPELLING OF A LOOP OVER A COLLECTION (row 10 of the transfer queue): the same
    // iteration over a collection, but the element is taken apart right in the loop header:
    // `foreach (var (first, second) in items)`. This spelling has its own separate kind
    // of node, so the former check for the kind "a loop over a collection" did not recognise it.
    //
    // The derivation by hand by the rules of the labeller. There are no conditions with a null check
    // in the body, there are no member accesses through a dot, so the branch of the advice about
    // a null check is not chosen. The parameter is written as `(int, int)[]`, so
    // "accepts a collection" is true. There IS a loop in the body, so the advice "add
    // a loop" is not due. There are four different kinds of statements in the body (a variable
    // declaration, a loop over a collection with deconstruction, an expression statement, a return), the threshold
    // of extracting a method is more than six, so this branch is not chosen either. What remains
    // is the residual advice "add a method".
    private const string DeconstructingForEachLoopSource = """
        public sealed class DeconstructingForEachWalker
        {
            public int Sum((int, int)[] items, int count)
            {
                var total = 0;
                foreach (var (first, second) in items)
                {
                    total += first + second;
                }

                return total;
            }
        }
        """;

    // FORMER KIND 2: a loop with a counter. The conclusion is the same: there is a loop, "add a method".
    private const string ForLoopSource = """
        public sealed class ForWalker
        {
            public int Sum(int[] items, int count)
            {
                var total = 0;
                for (var index = 0; index < count; index++)
                {
                    total += index;
                }

                return total;
            }
        }
        """;

    // FORMER KIND 3: a loop with a precondition. The conclusion is the same: there is a loop, "add a method".
    private const string PreConditionLoopSource = """
        public sealed class PreConditionWalker
        {
            public int Sum(int[] items, int count)
            {
                var total = 0;
                var index = 0;
                while (index < count)
                {
                    total += index;
                    index++;
                }

                return total;
            }
        }
        """;

    // NESTED CASE 1: a loop with a postcondition inside a branching. The condition of the branching
    // compares a number and does not check for null, so it does not count as
    // a guard. There are five different kinds of statements, the threshold is not exceeded. The expectation is
    // "add a method".
    private const string DoWhileInsideBranchSource = """
        public sealed class BranchedDoWhileWalker
        {
            public int Sum(int[] items, int count)
            {
                var total = 0;
                if (count > 0)
                {
                    var index = 0;
                    do
                    {
                        total += index;
                        index++;
                    }
                    while (index < count);
                }

                return total;
            }
        }
        """;

    // NESTED CASE 2: a loop with a postcondition inside a local function. A local
    // function is not a method declaration, so it is not looked through as a separate
    // method; its body is a part of the body of the enclosing method. There are five different kinds
    // of statements. The expectation is "add a method".
    private const string DoWhileInsideLocalFunctionSource = """
        public sealed class LocalFunctionDoWhileWalker
        {
            public int Sum(int[] items, int count)
            {
                return Walk(count);

                static int Walk(int limit)
                {
                    var index = 0;
                    do
                    {
                        index++;
                    }
                    while (index < limit);
                    return index;
                }
            }
        }
        """;

    // NESTED CASE 3: a loop with a postcondition inside an anonymous function. The type
    // of the function is written by its full name through a dot, and this is not a member access, and
    // the branch of the advice about a null check does not count it as one. There are four different kinds
    // of statements. The expectation is "add a method".
    private const string DoWhileInsideLambdaSource = """
        public sealed class LambdaDoWhileWalker
        {
            public int Sum(int[] items, int count)
            {
                System.Func<int, int> step = start =>
                {
                    var index = start;
                    do
                    {
                        index++;
                    }
                    while (index < count);
                    return index;
                };
                return step(0);
            }
        }
        """;

    // PROOF 1. Through an ordinary caller of the labeller: a method with a loop with
    // a postcondition is no longer read as "there is no loop" and does not receive the advice
    // "add a loop".
    [Fact]
    public void PostConditionLoop_CountsAsAnExistingLoop_SoTheAddLoopLessonIsNotTaught()
    {
        // The ordinary public entry of the labeller, the very one that the facade uses.
        var label = ActionLabelGenerator.Label(PostConditionLoopSource);

        // The actual answer goes into the run log before the assertion.
        _output.WriteLine($"цикл с постусловием: метка {label} ({ActionLabelGenerator.Labels[label]})");

        // The expectation is written out by hand next to the source: the residual advice.
        Assert.Equal(ActionLabelGenerator.ADD_METHOD, label);

        // And separately, the main negation: precisely the advice "add a loop" must not be
        // here. This assertion turns red on a return of the old enumeration.
        Assert.NotEqual(ActionLabelGenerator.ADD_LOOP, label);
    }

    // PROOF 2, the negative control. A method without any loop at all still
    // receives the advice "add a loop". Without this assertion the repair could be
    // faked by making the flag "there is a loop" always true.
    [Fact]
    public void MethodWithoutAnyLoop_StillEarnsTheAddLoopLesson()
    {
        // The same ordinary entry of the labeller, another source.
        var label = ActionLabelGenerator.Label(NoLoopSource);

        // The actual answer goes into the run log before the assertion.
        _output.WriteLine($"цикла нет вовсе: метка {label} ({ActionLabelGenerator.Labels[label]})");

        // The expectation is written out by hand: this is the only case of the file where the advice is right.
        Assert.Equal(ActionLabelGenerator.ADD_LOOP, label);
    }

    // PROOF 3. The other three kinds of loop still count as a loop:
    // the enumeration is widened and not rewritten.
    [Fact]
    public void ThreeOlderLoopKinds_StillCountAsAnExistingLoop()
    {
        // Three sources with the former kinds of loop, in the order of the enumeration in the code.
        var cases = new (string Name, string Source)[]
        {
            ("цикл по коллекции", ForEachLoopSource),
            ("цикл со счётчиком", ForLoopSource),
            ("цикл с предусловием", PreConditionLoopSource)
        };

        // The remarks are accumulated, so that a red run shows all three kinds at once
        // and does not break off at the first one.
        var problems = new List<string>();

        // Each kind is checked by the same ordinary entry of the labeller.
        foreach (var (name, source) in cases)
        {
            // The actual label of this kind of loop.
            var label = ActionLabelGenerator.Label(source);

            // The reading goes into the run log before the assertion.
            _output.WriteLine($"{name}: метка {label} ({ActionLabelGenerator.Labels[label]})");

            // The expectation is written out by hand next to each source.
            if (label != ActionLabelGenerator.ADD_METHOD)
                problems.Add($"{name}: метка {label} ({ActionLabelGenerator.Labels[label]}), ожидалась 3 (ADD_METHOD)");
        }

        // One failure with a listing of all the divergences at once.
        Assert.True(problems.Count == 0, "прежние виды цикла перестали считаться циклом: " + string.Join(" | ", problems));
    }

    // PROOF 4. The boundary "a loop in the method" is kept: a loop with a postcondition
    // counts as a loop of this method inside a branching, inside a local function
    // and inside an anonymous function, exactly the same way as it always worked for a loop
    // with a precondition, because the whole subtree of the method body is looked through.
    [Fact]
    public void NestedPostConditionLoop_KeepsThePreviousBoundaryOfTheMethodBody()
    {
        // Three nested placements of one and the same loop with a postcondition.
        var cases = new (string Name, string Source)[]
        {
            ("внутри ветвления", DoWhileInsideBranchSource),
            ("внутри локальной функции", DoWhileInsideLocalFunctionSource),
            ("внутри безымянной функции", DoWhileInsideLambdaSource)
        };

        // The remarks are accumulated: a red run must show all the placements.
        var problems = new List<string>();

        // Each placement is checked by the same ordinary entry of the labeller.
        foreach (var (name, source) in cases)
        {
            // The actual label of this placement.
            var label = ActionLabelGenerator.Label(source);

            // The reading goes into the run log before the assertion.
            _output.WriteLine($"цикл с постусловием {name}: метка {label} ({ActionLabelGenerator.Labels[label]})");

            // The expectation is written out by hand next to each source.
            if (label != ActionLabelGenerator.ADD_METHOD)
                problems.Add($"{name}: метка {label} ({ActionLabelGenerator.Labels[label]}), ожидалась 3 (ADD_METHOD)");
        }

        // One failure with a listing of all the divergences at once.
        Assert.True(problems.Count == 0, "граница «цикл в методе» изменилась: " + string.Join(" | ", problems));
    }

    // PROOF 5. Through the ordinary writer of lessons of the real facade: the corrected label
    // lands in the memory, and it lands exactly at the target lesson.
    //
    // WHY IT IS PRECISELY HERE THAT THE FLAG'S PART IN THE TRAINING IS VISIBLE. The flag "there is a loop
    // in the method" is not stored separately: it affects only the LABEL of a lesson, the answer
    // that the memory memorises. The feature vector is built in another way and from
    // its own frozen list of syntax kinds, in which there is no loop with
    // a postcondition at all. Therefore this test reads the trained table and
    // looks at the labels and not at the features.
    [Fact]
    public void OrdinaryLessonWriter_StoresTheCorrectedLabelOnlyForThePostConditionLesson()
    {
        // Five lessons in the order of the training: the target one, the negative control and the three
        // former kinds of loop. Five is no fewer than four, that is, the facade's writer of lessons
        // will accept this set; it silently discards a smaller set.
        var trainingSources = new[]
        {
            PostConditionLoopSource,
            NoLoopSource,
            ForEachLoopSource,
            ForLoopSource,
            PreConditionLoopSource
        };

        // The expected labels are written out by hand by the rules of the labeller, one per
        // lesson in the same order: only the negative control has "add a loop".
        var expectedLabels = new[]
        {
            ActionLabelGenerator.ADD_METHOD,
            ActionLabelGenerator.ADD_LOOP,
            ActionLabelGenerator.ADD_METHOD,
            ActionLabelGenerator.ADD_METHOD,
            ActionLabelGenerator.ADD_METHOD
        };

        // The settings of the facade are fixed: the recogniser of the action on a file is switched on,
        // and the optional neighbours are switched off, so that they do not interfere with the run.
        var facade = new SemanticCompilerFacade(options: new SemanticCompilerOptions
        {
            UseFileActionKnn = true,
            UseRegexPreprocessor = false,
            UseMethodKnn = false,
            UseStructuralKnn = false
        });

        // Before the training the memory must be empty: there is nothing to read.
        Assert.Empty(FileActionPreparationFixture.TrainedRows(facade));

        // Exactly one real training run through the ordinary writer of lessons.
        facade.TrainFileActionKnn(trainingSources);

        // The trained table is read whole: the pairs "the features and the label" in order.
        var rows = FileActionPreparationFixture.TrainedRows(facade);

        // The labels read in the order of the training: this is precisely what the memory learns.
        var readLabels = rows.Select(row => row.Label).ToArray();

        // The readings go into the run log before the assertions.
        _output.WriteLine($"уроков в памяти: {rows.Count}");
        _output.WriteLine($"метки в памяти по порядку обучения: {string.Join(", ", readLabels)}");
        _output.WriteLine($"ожидались по порядку: {string.Join(", ", expectedLabels)}");

        // The remarks are accumulated, so that a red run shows all the lessons at once.
        var problems = new List<string>();

        // There must be as many lessons in the memory as were submitted.
        if (rows.Count != trainingSources.Length)
            problems.Add($"уроков в памяти {rows.Count}, ожидалось {trainingSources.Length}");

        // Each label is compared with its own expectation one by one and in order.
        for (var index = 0; index < Math.Min(rows.Count, expectedLabels.Length); index++)
            if (readLabels[index] != expectedLabels[index])
                problems.Add(
                    $"урок {index}: метка {readLabels[index]} ({ActionLabelGenerator.Labels[readLabels[index]]}), " +
                    $"ожидалась {expectedLabels[index]} ({ActionLabelGenerator.Labels[expectedLabels[index]]})");

        // Exactly one lesson out of five must carry the advice "add a loop": otherwise the flag
        // has become always true or always false, and both fakes are visible here.
        var addLoopLessons = readLabels.Count(label => label == ActionLabelGenerator.ADD_LOOP);

        // The reading goes into the run log together with the others.
        _output.WriteLine($"уроков с советом «добавить цикл»: {addLoopLessons} (ожидался 1)");

        // This assertion is precisely the guard against faking the flag in either direction.
        if (addLoopLessons != 1)
            problems.Add($"уроков с советом «добавить цикл» {addLoopLessons}, ожидался ровно 1");

        // One failure with a listing of all the remarks at once.
        Assert.True(problems.Count == 0, "обученные метки разошлись с выписанными ожиданиями: " + string.Join(" | ", problems));
    }

    // PROOF 6. The composition of the feature vector is not affected by the change, and this is
    // checkable: there is no loop with a postcondition in the list of syntax kinds at all.
    //
    // WHAT THIS MEANS IN HUMAN TERMS. The feature vector counts the shares of the kinds
    // of syntax by a frozen list of thirty positions. A loop with a postcondition
    // is not in this list: neither before the change nor after it. Therefore for a file where
    // the only loop is one with a postcondition, the coordinate of a loop with a precondition equals
    // zero, and for a file with a real loop with a precondition it is greater than zero. This means that
    // the change of the label could not add anything to the vector and could not move a single
    // coordinate: it changes only the answer of a lesson.
    [Fact]
    public void FeatureVectorComposition_IsUntouched_BecauseThePostConditionLoopIsNotAFeature()
    {
        // The vectors of three sources: the target, the former loop with a precondition, the control.
        var postCondition = ActionLabelGenerator.FeatureVector(PostConditionLoopSource);
        var preCondition = ActionLabelGenerator.FeatureVector(PreConditionLoopSource);
        var noLoop = ActionLabelGenerator.FeatureVector(NoLoopSource);

        // The length of the vector is a part of the frozen contract: thirty positions.
        Assert.Equal(30, postCondition.Length);
        Assert.Equal(30, preCondition.Length);
        Assert.Equal(30, noLoop.Length);

        // The coordinate of a loop with a precondition is looked for by a measurement and not written in
        // as a number: the position is taken that is not equal to zero for the file with a loop with
        // a precondition and is equal to zero for the file without any loop at all. This way the test itself
        // makes sure that it looks at the needed coordinate, and on a future change
        // of the list order it will turn red loudly and not stay silent at a foreign position.
        var candidates = new List<int>();

        // Going through all the positions of the vector in the order of the list.
        for (var index = 0; index < preCondition.Length; index++)
            if (preCondition[index] > 0f && noLoop[index] == 0f)
                candidates.Add(index);

        // The readings go into the run log before the assertions.
        _output.WriteLine($"позиции, появившиеся только из-за цикла с предусловием: {string.Join(", ", candidates)}");

        // Such a position must exist: otherwise the measurement of the coordinate did not take place.
        Assert.NotEmpty(candidates);

        // The same position for the file with a loop with a postcondition must be zero:
        // the vector knows nothing about such a loop, neither before the change nor after it.
        foreach (var index in candidates)
        {
            // The actual value of the coordinate goes into the run log.
            _output.WriteLine($"позиция {index} у файла с циклом с постусловием: {postCondition[index]}");

            // Zero means: the change of the label did not get into the vector.
            Assert.Equal(0f, postCondition[index]);
        }
    }

    // PROOF 7 (row 10 of the transfer queue, the second spelling of a loop over
    // a collection). Through an ordinary caller of the labeller: a method that iterates over
    // a collection with a loop that takes the element apart is no longer read as "there is no
    // loop" and does not receive the advice "add a loop".
    //
    // WHY THIS TEST IS NEEDED SEPARATELY FROM PROOF 3. There three former kinds
    // of loop are listed, and each of them was recognised before the changes too. Here is a spelling
    // that was not recognised: it has its own separate kind of node, and the former enumeration
    // missed it, because of which a knowingly false label "add
    // a loop" landed in the memory for a file that already iterates over the collection.
    //
    // WHAT WILL MAKE IT TURN RED. If the added kind of node is removed from the enumeration of the kinds
    // of loop, the flag "there is a loop in the method" will again become false for this source,
    // the labeller will return the advice "add a loop", and both assertions below will fail.
    // The negative control against faking the flag in the other direction already stands next to it:
    // a method without any loop at all must still receive the advice "add a loop"
    // (PROOF 2).
    [Fact]
    public void DeconstructingForEachLoop_CountsAsAnExistingLoop_SoTheAddLoopLessonIsNotTaught()
    {
        // The ordinary public entry of the labeller, the very one that the facade uses.
        var label = ActionLabelGenerator.Label(DeconstructingForEachLoopSource);

        // The actual answer goes into the run log before the assertion.
        _output.WriteLine($"цикл по коллекции с разбором элемента: метка {label} ({ActionLabelGenerator.Labels[label]})");

        // The expectation is written out by hand next to the source: the residual advice.
        Assert.Equal(ActionLabelGenerator.ADD_METHOD, label);

        // And separately, the main negation: precisely the advice "add a loop" must not be
        // here. This assertion turns red on a return of the former enumeration.
        Assert.NotEqual(ActionLabelGenerator.ADD_LOOP, label);
    }
}
