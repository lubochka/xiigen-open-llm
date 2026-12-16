// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of transfer FIX-P83: reading the expression body of a method in the feature
// set of the predictor of the next method's kind. The original experiment is about a method
// written on one line with an arrow (experiment eighty-three, 1 November
// 2026); the card of the candidate lies next to the run of the experiment.
//
// What is checked here, in human terms. The predictor answers the question "what
// kind will the next method be" like this: it looks at the feature set of the question method,
// finds the most similar methods in the learned pairs and votes with the kinds of their
// continuations. The features of a method are shortened names of the kinds of nodes in its body.
// Before the transfer a method written on one line with an arrow did not have a single
// feature: the code read only a block body in curly braces and did not read
// an expression body at all. An empty feature set has two consequences, and both are checked
// here: such a method turns out to be perfectly similar to any declaration that has no
// body at all (abstract, in an interface, external) and as far as possible from its own
// block twin in meaning, that is, from the method that does exactly the same
// thing but in curly braces.
//
// The main case. An asynchronous one-liner must receive the features of awaiting and
// of a call and the kind "asynchronous", not an empty set and the kind "simple". It is exactly this
// case that fails on the former rule and passes on the new one.
//
// Controls that must answer the same both before the transfer and after. A block
// method is read as before. Real declarations without a body still have no
// features: they really have neither a block nor an expression, and an empty set is
// honest for them.
//
// Why there is a check here for two one-liners being indistinguishable. The most probable
// future breakage of this transfer is "aligning" the two node reading lines for the sake of
// beauty: for a block body the subtree is read WITHOUT the node itself, for an expression body
// TOGETHER with the expression itself, and this asymmetry is load-bearing. If it is removed,
// the asynchronous one-liner collapses into the same set as the ordinary one, and the ordinary one
// returns to an empty set. So it is asserted separately here that the sets
// of two different one-liners are different and that the set of the ordinary one-liner is not
// empty: these two assertions fail exactly on the aligned logic.
//
// The budget of this check. Parsing several short sources and one run
// of training the predictor on twenty-four pairs with the product number of neighbours,
// five. Not a single supervised training, not a single preference pair, not a single
// pass through a model.
//
// What this coverage does NOT prove. It does not prove that the gain reaches
// a working product: in the repository the training of this predictor is called by not a
// single product line, only by tests, and without training the product path
// returns "no answer". It does not prove the behaviour with a real project
// volume and variety of method forms, does not measure time and memory and says
// nothing about the rule "both sets are empty, the distance is zero", which the transfer
// deliberately does not touch.

using SemanticCompiler.Prediction;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class MethodKnnExpressionBodyLearningTests
{
    // The product number of neighbours of the predictor: SemanticCompilerFacade.cs line 46.
    private const int ProductionNeighbours = 5;

    // The actual training texts of experiment eighty-three. The calls R() and Calc()
    // are not defined anywhere: the parser builds a syntax tree, and this does not hinder
    // the extraction of features.
    private const string AsyncArrow = "class E1{async Task<int> M()=>await R();}";
    private const string AsyncBlockTwin = "class E2{async Task<int> M(){return await R();}}";
    private const string PlainArrow = "class E3{int M()=>Calc();}";
    private const string AbstractNoBody = "abstract class E4{abstract int M();}";
    private const string InterfaceDeclaration = "interface E5{int M();}";
    private const string ExternNoBody = "class E6{extern int M();}";

    // The main case: a one-liner with an arrow must have the features of its own
    // expression, not an empty set.
    [Fact]
    public void ArrowBodiedMethod_GetsFeaturesOfItsExpression_NotAnEmptySet()
    {
        var method = Single(AsyncArrow);

        Assert.Equal(["Await", "Call"], Sorted(method.KindBag));
        Assert.Equal("Async", MethodKnnPredictor.CanonicalType(method.KindBag));
    }

    // The same change on an ordinary one-liner: one feature of a call, the kind "mixed".
    // Fails if the two node reading lines are aligned with each other.
    [Fact]
    public void PlainArrowBodiedMethod_GetsTheCallFeature_NotAnEmptySet()
    {
        var method = Single(PlainArrow);

        Assert.Equal(["Call"], Sorted(method.KindBag));
        Assert.NotEmpty(method.KindBag);
    }

    // Two different one-liners must stay distinguishable. This assertion
    // fails exactly on the aligned logic: there both give one and the same set.
    [Fact]
    public void TwoDifferentArrowBodiedMethods_StayDistinguishable()
    {
        var asyncBag = Single(AsyncArrow).KindBag;
        var plainBag = Single(PlainArrow).KindBag;

        Assert.NotEqual(Sorted(asyncBag), Sorted(plainBag));
        Assert.Equal(0.5, MethodKnnPredictor.JaccardDistance(asyncBag, plainBag), precision: 9);
    }

    // A control: a block method is read exactly as before, the transfer did not affect it.
    [Fact]
    public void BlockBodiedMethod_IsReadExactlyAsBefore()
    {
        var method = Single(AsyncBlockTwin);

        Assert.Equal(["Await", "Call", "Ret"], Sorted(method.KindBag));
        Assert.Equal("Async", MethodKnnPredictor.CanonicalType(method.KindBag));
    }

    // A control: a real declaration without a body has no features and must not have any.
    [Theory]
    [InlineData(AbstractNoBody)]
    [InlineData(InterfaceDeclaration)]
    [InlineData(ExternNoBody)]
    public void DeclarationWithoutAnyBody_StaysWithoutFeatures(string source)
    {
        var method = Single(source);

        Assert.Empty(method.KindBag);
        Assert.Equal("Simple", MethodKnnPredictor.CanonicalType(method.KindBag));
    }

    // The first half of the two-sided distance defect: a one-liner no longer
    // lies at the maximum distance from its own block twin.
    [Fact]
    public void ArrowBodiedMethod_IsNoLongerMaximallyFarFromItsBlockTwin()
    {
        var distance = MethodKnnPredictor.JaccardDistance(
            Single(AsyncArrow).KindBag,
            Single(AsyncBlockTwin).KindBag);

        Assert.Equal(1.0 / 3.0, distance, precision: 9);
        Assert.True(distance < 1.0, "однострочник не должен быть максимально далёк от своего двойника");
    }

    // The second half of the same defect: a one-liner no longer looks like a perfect
    // match with a declaration that has no body at all.
    [Theory]
    [InlineData(AbstractNoBody)]
    [InlineData(InterfaceDeclaration)]
    [InlineData(ExternNoBody)]
    public void ArrowBodiedMethod_IsNoLongerAPerfectMatchForABodilessDeclaration(string source)
    {
        var distance = MethodKnnPredictor.JaccardDistance(
            Single(AsyncArrow).KindBag,
            Single(source).KindBag);

        Assert.Equal(1.0, distance, precision: 9);
    }

    // The product setting: five neighbours and a training volume larger than the number of neighbours.
    // For each learned pair we ask its own question method and expect the kind of its
    // own continuation. Before the transfer such a control gave 18 right out of 24, because
    // two one-liners with empty sets spoiled the vote; after the transfer it gives 24 out of 24.
    [Fact]
    public void AtProductionNeighbours_EveryLearnedPairAnswersItsOwnTarget()
    {
        var methods = new List<PackedMethod>();
        short fileId = 0;
        for (var copy = 1; copy <= 6; copy++)
        {
            foreach (var source in VolumeForms(copy))
            {
                var extracted = MethodExtractor.Extract(source, fileId++);
                Assert.True(extracted.IsSuccess);
                methods.AddRange(extracted.Value!);
            }
        }

        var predictor = new MethodKnnPredictor(k: ProductionNeighbours);
        predictor.Train(methods);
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

    // The four forms of the experiment's training file: a one-liner with a block twin and both
    // block ones, in the asynchronous and the ordinary form. The second method of each file is a block one,
    // so the kind of the target does not change with this transfer.
    private static string[] VolumeForms(int copy) =>
    [
        $"class A{copy}{{async Task<int> M()=>await R();async Task<int> N(){{return await R();}}}}",
        $"class B{copy}{{async Task<int> M(){{return await R();}}async Task<int> N(){{return await R();}}}}",
        $"class C{copy}{{int M()=>Calc();int N(){{return Calc();}}}}",
        $"class D{copy}{{int M(){{return Calc();}}int N(){{return Calc();}}}}"
    ];

    // Parse a source with one method and return this method.
    private static PackedMethod Single(string source)
    {
        var extracted = MethodExtractor.Extract(source);
        Assert.True(extracted.IsSuccess, extracted.ErrorMessage);
        return Assert.Single(extracted.Value!);
    }

    // The feature set in a stable order: the set itself does not keep an order.
    private static string[] Sorted(HashSet<string> bag) =>
        bag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray();
}
