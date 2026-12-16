// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using SemanticCompiler;
using SemanticCompiler.Prediction;

// FIX-KS transfer, plan 35-method-knn-target-scope.md, from METHOD-KNN-TARGET-SCOPE-01.
//
// The predictor guesses the category of the method that follows a query. That category
// used to be derived from every nested node of the target method, so a local function
// or lambda that is merely declared inside it — never called — decided the answer. Two
// of the four training targets are built exactly that way: one hides a guard in an
// uncalled local function, the other hides a try/catch in an uncalled lambda. Both
// methods really just return a number.
//
// The transfer trains the target side from the method's OUTER body instead. The first
// test below measures the effect the way the experiment did, by running both rules over
// the same verbatim material: the old rule answers two of four, the new rule four of
// four. That comparison lives inside the test, so it cannot pass by agreeing with the
// new implementation alone.
//
// Sources are taken verbatim from the experiment's inputs; k = 1 is the mode the
// experiment confirmed, which is why the facade now accepts a predictor.
public sealed class MethodKnnTargetScopeLearningTests
{
    // Four files, two methods each: a "before" method, then the target to be learned.
    private static readonly string[] TrainingSources =
    [
        "class LessonOne { void BeforeFor(){for(int i=0;i<2;i++){}} "
            + "int Target(){int Inner(int x){if(x<0)return 0;return x;}return 7;} }",
        "class LessonTwo { void BeforeWhile(){while(false){}} "
            + "int Target(){System.Func<int,int> f=x=>{try{return x;}catch{return 0;}};return 8;} }",
        "class LessonThree { void BeforeIf(){if(true)return;} int Target(int x){if(x<0)return 0;return x;} }",
        "class LessonFour { void BeforeTry(){try{}catch{}} int Target(){try{return 1;}catch{return 0;}} }"
    ];

    private static readonly string[] QuerySources =
    [
        "class QueryOne { void Query(){for(int q=0;q<3;q++){}} }",
        "class QueryTwo { void Query(){while(false){}} }",
        "class QueryThree { void Query(){if(true)return;} }",
        "class QueryFour { void Query(){try{}catch{}} }"
    ];

    // The same four questions as a real consumer sees them: a C# marker so the
    // facade reads the file as C#, otherwise the answer would come back empty for
    // a reason that has nothing to do with the learned memory.
    private static readonly string[] ConsumerQuerySources =
    [
        "using System; public sealed class QueryOne { public void Query(){for(int q=0;q<3;q++){}} }",
        "using System; public sealed class QueryTwo { public void Query(){while(false){}} }",
        "using System; public sealed class QueryThree { public void Query(){if(true)return;} }",
        "using System; public sealed class QueryFour { public void Query(){try{}catch{}} }"
    ];

    // What the targets really do. The first two are plain returns; the uncalled helper
    // inside them must not colour the answer. The last two are genuine controls: their
    // guard and handler are in the outer body and must survive the change.
    private static readonly string[] Expected = ["Mixed", "Mixed", "Guard", "ErrorHandling"];

    [Fact]
    public void TargetScope_ExcludesUncalledHelpers_AndRaisesCorrectAnswersFromTwoToFour()
    {
        var legacy = new MethodKnnPredictor(k: 1);
        legacy.Train(ExtractLegacy());
        Assert.Equal(4, legacy.TrainingSize);
        var legacyAnswers = QuerySources.Select(source => legacy.Predict(QueryMethod(source))).ToArray();

        var scoped = new MethodKnnPredictor(k: 1);
        var trained = scoped.TrainWithTargetScope(ScopedMaterial());
        Assert.True(trained.IsSuccess);
        Assert.Equal(4, trained.Value);
        var scopedAnswers = QuerySources.Select(source => scoped.Predict(QueryMethod(source))).ToArray();

        // The old rule is wrong exactly where the uncalled helper lives: the loop query
        // inherits the hidden guard, the while query inherits the hidden handler.
        Assert.Equal("Guard", legacyAnswers[0]);
        Assert.Equal("ErrorHandling", legacyAnswers[1]);

        // The new rule answers all four, controls included.
        Assert.Equal(Expected, scopedAnswers);

        var legacyCorrect = legacyAnswers.Where((answer, i) => answer == Expected[i]).Count();
        var scopedCorrect = scopedAnswers.Where((answer, i) => answer == Expected[i]).Count();
        Assert.Equal(2, legacyCorrect);
        Assert.Equal(4, scopedCorrect);
    }

    [Fact]
    public void TargetScope_LeavesTheQuerySideAndPairCountUntouched()
    {
        // Only the target side changes. The methods themselves, their order and their
        // own feature bags must be identical to what the ordinary extractor produces.
        var legacyMethods = ExtractLegacy();
        var material = ScopedMaterial();

        Assert.Equal(legacyMethods.Count, material.Methods.Count);
        for (var index = 0; index < legacyMethods.Count; index++)
        {
            Assert.Equal(legacyMethods[index].PackedString, material.Methods[index].PackedString);
            Assert.Equal(legacyMethods[index].FileId, material.Methods[index].FileId);
            Assert.Equal(legacyMethods[index].IndexInFile, material.Methods[index].IndexInFile);
            Assert.Equal(legacyMethods[index].KindBag, material.Methods[index].KindBag);
        }
    }

    [Fact]
    public void RejectedMaterial_KeepsThePreviouslyLearnedTable()
    {
        // Same protection the admission fix gives the legacy path: a material that does
        // not validate must not replace memory that is still answering.
        var predictor = new MethodKnnPredictor(k: 1);
        Assert.True(predictor.TrainWithTargetScope(ScopedMaterial()).IsSuccess);
        var answersBefore = QuerySources.Select(source => predictor.Predict(QueryMethod(source))).ToArray();

        var good = ScopedMaterial();

        var wrongVersion = new MethodScopeMaterial(
            good.Methods, good.TargetScopes, "some-future-projection/v9");
        AssertRejected(predictor, wrongVersion, "UNSUPPORTED_TARGET_SCOPE_VERSION", answersBefore);

        var duplicated = new MethodScopeMaterial(
            [.. good.Methods, good.Methods[0]], good.TargetScopes);
        AssertRejected(predictor, duplicated, "DUPLICATE_METHOD_KEY", answersBefore);

        var missingScope = new MethodScopeMaterial(
            good.Methods,
            good.TargetScopes.Where(pair => pair.Key != (good.Methods[1].FileId, good.Methods[1].IndexInFile))
                .ToDictionary(pair => pair.Key, pair => pair.Value));
        AssertRejected(predictor, missingScope, "TARGET_SCOPE_MISSING_FOR_METHOD", answersBefore);
    }

    [Fact]
    public void EmptyTargetScope_IsAcceptedButMissingOneIsNot()
    {
        // A method with no body legitimately projects to nothing. An empty set and a
        // missing entry are different things and must stay different.
        var predictor = new MethodKnnPredictor(k: 1);
        var good = ScopedMaterial();
        var emptied = good.TargetScopes.ToDictionary(
            pair => pair.Key,
            pair => pair.Key == (good.Methods[1].FileId, good.Methods[1].IndexInFile)
                ? new HashSet<string>(StringComparer.Ordinal)
                : pair.Value);

        var trained = predictor.TrainWithTargetScope(new MethodScopeMaterial(good.Methods, emptied));
        Assert.True(trained.IsSuccess);
        Assert.Equal(4, trained.Value);

        // An empty target set is the "Simple" category, not a failure.
        Assert.Equal("Simple", predictor.Predict(QueryMethod(QuerySources[0])));
    }

    [Fact]
    public void FacadeIngress_AppliesAdmissionAndDoesNotWipeMemoryOnRefusal()
    {
        // Repair R1 of the 27.10 transfer audit, finding F1.
        //
        // The earlier version of this test finished by training again and checking
        // that the second training succeeded. That would have passed even if the
        // refusal had wiped the table first: the repair fit would simply have put
        // the four pairs back. The memory is now read immediately after the
        // refusal, before anything can restore it.
        var predictor = new MethodKnnPredictor(k: 1);
        var facade = new SemanticCompilerFacade(
            options: new SemanticCompilerOptions { UseMethodKnn = true },
            methodKnnPredictor: predictor);

        var trained = facade.TrainMethodKnnWithTargetScope(TrainingSources);
        Assert.True(trained.IsSuccess);
        Assert.Equal(4, trained.Value);

        // The correct categories come from the fixture above, not from asking the
        // predictor what it happens to think now.
        var answersBefore = QuerySources.Select(source => predictor.Predict(QueryMethod(source))).ToArray();
        Assert.Equal(Expected, answersBefore);
        var pairsBefore = LearnedPairs(predictor);
        Assert.Equal(4, pairsBefore.Count);

        // Four single-method files give zero adjacent pairs, so the batch is refused.
        var refused = facade.TrainMethodKnnWithTargetScope(
        [
            "class NewA { int OnlyA(){return 10;} }",
            "class NewB { int OnlyB(){return 20;} }",
            "class NewC { int OnlyC(){return 30;} }",
            "class NewD { int OnlyD(){return 40;} }"
        ]);
        Assert.False(refused.IsSuccess);
        Assert.Equal("INSUFFICIENT_ADJACENT_METHOD_PAIRS", refused.ErrorCode);

        // No repair fit. A guard that cleared the table and only then returned the
        // refusal is caught right here, by the pairs and by the answers themselves.
        Assert.Equal(pairsBefore, LearnedPairs(predictor));
        Assert.Equal(answersBefore, QuerySources.Select(source => predictor.Predict(QueryMethod(source))).ToArray());

        // And through the real consumer, not only the predictor in isolation. The
        // queries carry a C# marker on purpose: a bare class/int/void file can be
        // read as another stack, which would silently turn the answer into null.
        for (var index = 0; index < ConsumerQuerySources.Length; index++)
        {
            var compiled = facade.Compile(ConsumerQuerySources[index]);
            Assert.True(compiled.IsSuccess);
            Assert.Equal(StackLabel.CSharp, compiled.Value!.Stack);
            Assert.Equal(Expected[index], compiled.Value!.PredictedNextMethodType);
        }
    }

    [Fact]
    public void OwnOuterBody_TrainsThePairsLabel_AndReportsTrainAllocation()
    {
        // One file this card already describes: a loop, then the method's own arrow
        // body, then a local function the method does not run, then a lambda that
        // is the whole arrow. The trained pair is what the consumer keeps.
        const string source =
            "class Lesson {"
            + "void Before(){for(int i=0;i<2;i++){}}"
            + "async System.Threading.Tasks.Task<int> Own()=>await R();"
            + "int Nested(){int Local(){try{return 1;}catch{return 0;}}return 8;}"
            + "System.Func<System.Threading.Tasks.Task> OnlyLambda()=>async()=>await R();"
            + "}";

        var extracted = MethodExtractor.ExtractWithTargetScope(source);
        Assert.True(extracted.IsSuccess);
        var material = extracted.Value!;

        // The braced predecessor keeps the loop. That block case is unchanged.
        Assert.Contains("For", material.TargetScopes[(0, 0)]);

        // A declaration with no body still projects to an empty set.
        var missing = MethodExtractor.ExtractWithTargetScope("interface I { void Missing(); }");
        Assert.True(missing.IsSuccess);
        Assert.Empty(missing.Value!.TargetScopes[(0, 0)]);

        // First calls pay for the runtime. The numbers below are the next call only.
        new MethodKnnPredictor(k: 1).TrainWithTargetScope(material);
        new MethodKnnPredictor(k: 1).Train(material.Methods);

        var legacy = new MethodKnnPredictor(k: 1);
        var legacyBefore = GC.GetAllocatedBytesForCurrentThread();
        legacy.Train(material.Methods);
        var legacyBytes = GC.GetAllocatedBytesForCurrentThread() - legacyBefore;

        var scoped = new MethodKnnPredictor(k: 1);
        var scopedBefore = GC.GetAllocatedBytesForCurrentThread();
        var trained = scoped.TrainWithTargetScope(material);
        var scopedBytes = GC.GetAllocatedBytesForCurrentThread() - scopedBefore;

        Assert.True(trained.IsSuccess);
        Assert.Equal(3, trained.Value);

        var pairs = LearnedPairs(scoped);

        // The arrow method's own body: the root await and the call, read back
        // from the pair the consumer stored, not from a second parse.
        Assert.Contains("Await", pairs[0].Next.KindBag);
        Assert.Contains("Call", pairs[0].Next.KindBag);
        Assert.DoesNotContain("Try", pairs[0].Next.KindBag);
        Assert.NotSame(material.Methods[1].KindBag, pairs[0].Next.KindBag);

        // The kinds are the projection's kinds, but the set holding them belongs to the
        // predictor. The pair must not be the material's own set: that is the ownership
        // this card asks for in section 3, and the equality above is what keeps the
        // check from degrading into "any set at all will do".
        Assert.Equal(material.TargetScopes[(0, 1)], pairs[0].Next.KindBag);
        Assert.NotSame(material.TargetScopes[(0, 1)], pairs[0].Next.KindBag);

        // The local function's handler stays out. The outer return stays.
        Assert.Contains("Ret", pairs[1].Next.KindBag);
        Assert.Contains("NumericLiteral", pairs[1].Next.KindBag);
        Assert.DoesNotContain("Try", pairs[1].Next.KindBag);
        Assert.DoesNotContain("Catch", pairs[1].Next.KindBag);
        Assert.Contains("Try", material.Methods[2].KindBag);
        Assert.NotSame(material.Methods[2].KindBag, pairs[1].Next.KindBag);
        Assert.Equal(material.TargetScopes[(0, 2)], pairs[1].Next.KindBag);
        Assert.NotSame(material.TargetScopes[(0, 2)], pairs[1].Next.KindBag);

        // The arrow that is only a lambda contributes no inner await and no call.
        Assert.Empty(pairs[2].Next.KindBag);
        Assert.Equal(material.TargetScopes[(0, 3)], pairs[2].Next.KindBag);
        Assert.NotSame(material.TargetScopes[(0, 3)], pairs[2].Next.KindBag);

        // The current side of the first pair is still the loop's own bag.
        Assert.Contains("For", pairs[0].Current.KindBag);
        Assert.NotSame(pairs[0].Current.KindBag, pairs[0].Next.KindBag);

        Console.WriteLine($"LEGACY_TRAIN_BYTES={legacyBytes}");
        Console.WriteLine($"SCOPED_TRAIN_BYTES={scopedBytes}");
    }

    [Fact]
    public void TrainedLabel_IsOwnedByThePredictor_AndSurvivesALaterEditOfTheMaterial()
    {
        // Section 3 of the card: the target set of every accepted next method is copied
        // as the pair is built, so a later edit of the projection map cannot change what
        // was learned. Section 6 asks for exactly this check: edit the caller's own copy
        // of a projection and read the stored label back.
        //
        // The smallest material that makes one pair: a loop, then a real guard.
        const string source =
            "class Owned { void Before(){for(int i=0;i<2;i++){}} "
            + "int After(int x){if(x<0)return 0;return x;} }";

        var extracted = MethodExtractor.ExtractWithTargetScope(source);
        Assert.True(extracted.IsSuccess);
        var material = extracted.Value!;

        var predictor = new MethodKnnPredictor(k: 1);
        var trained = predictor.TrainWithTargetScope(material);
        Assert.True(trained.IsSuccess);
        Assert.Equal(1, trained.Value);

        // What the lesson is, taken as a snapshot of its own before anything is edited.
        var expected = new HashSet<string>(material.TargetScopes[(0, 1)], StringComparer.Ordinal);
        Assert.Equal(expected, LearnedPairs(predictor)[0].Next.KindBag);
        Assert.Equal("Guard", predictor.Predict(QueryMethod(QuerySources[0])));

        // Now the owner of the material edits that set, the way a caller reusing its own
        // projection between batches would: the guard's "if" is dropped and a handler
        // kind is added. If the pair held this very set, the answer would turn into
        // ErrorHandling, because the handler kind is read first by the category rule.
        var callerScope = material.TargetScopes[(0, 1)];
        Assert.True(callerScope.Remove("If"));
        callerScope.Add("Try");

        // The learned label did not move, and neither did the answer it produces.
        var learnedAfter = LearnedPairs(predictor)[0].Next.KindBag;
        Assert.Equal(expected, learnedAfter);
        Assert.Contains("If", learnedAfter);
        Assert.DoesNotContain("Try", learnedAfter);
        Assert.Equal("Guard", predictor.Predict(QueryMethod(QuerySources[0])));
    }

    // Read-only view of what the predictor actually remembers. There is no public
    // snapshot, and the point of this check is exactly that a count is not enough:
    // the pairs themselves must be the same pairs, in the same order.
    private static List<(PackedMethod Current, PackedMethod Next)> LearnedPairs(MethodKnnPredictor predictor)
    {
        var field = typeof(MethodKnnPredictor).GetField("_pairs",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.True(field is not null, "не найдено поле памяти _pairs у MethodKnnPredictor");
        var value = field!.GetValue(predictor);
        Assert.True(value is List<(PackedMethod Current, PackedMethod Next)>,
            $"поле памяти имеет неожиданный тип {value?.GetType().Name}");
        return [.. (List<(PackedMethod Current, PackedMethod Next)>)value!];
    }

    private static void AssertRejected(
        MethodKnnPredictor predictor,
        MethodScopeMaterial material,
        string expectedCode,
        string[] answersBefore)
    {
        var result = predictor.TrainWithTargetScope(material);
        Assert.False(result.IsSuccess);
        Assert.Equal(expectedCode, result.ErrorCode);

        // The refusal must be total: the table still answers exactly as it did.
        var answersAfter = QuerySources.Select(source => predictor.Predict(QueryMethod(source))).ToArray();
        Assert.Equal(answersBefore, answersAfter);
    }

    private static List<PackedMethod> ExtractLegacy()
    {
        var methods = new List<PackedMethod>();
        for (short fileId = 0; fileId < TrainingSources.Length; fileId++)
        {
            var extracted = MethodExtractor.Extract(TrainingSources[fileId], fileId);
            Assert.True(extracted.IsSuccess);
            methods.AddRange(extracted.Value!);
        }

        return methods;
    }

    private static MethodScopeMaterial ScopedMaterial()
    {
        var methods = new List<PackedMethod>();
        var scopes = new Dictionary<(short FileId, int IndexInFile), HashSet<string>>();
        for (short fileId = 0; fileId < TrainingSources.Length; fileId++)
        {
            var extracted = MethodExtractor.ExtractWithTargetScope(TrainingSources[fileId], fileId);
            Assert.True(extracted.IsSuccess);
            methods.AddRange(extracted.Value!.Methods);
            foreach (var (key, scope) in extracted.Value!.TargetScopes)
                scopes[key] = scope;
        }

        return new MethodScopeMaterial(methods, scopes);
    }

    private static PackedMethod QueryMethod(string source)
    {
        var extracted = MethodExtractor.Extract(source);
        Assert.True(extracted.IsSuccess);
        return extracted.Value![^1];
    }
}
