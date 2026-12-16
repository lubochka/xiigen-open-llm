// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The narrow adapters to the product mechanism of experiment P79-PRIMARY-01.
// There is no own prediction logic here: every method only calls
// the real product code and counts the actual calls of it.
// There is no copy of the algorithm: the reference goes to 12.SemanticCompiler directly,
// so the difference of arms A/B cannot hide in a rewritten algorithm.

namespace P7901Experiment;

using Microsoft.CodeAnalysis.CSharp;
using SemanticCompiler.Prediction;

internal static class NativeAccess
{
    // The actual calls of the product mechanism (raw counters).
    internal static int BuildVocabularyCalls;
    internal static int TokenizeCalls;
    internal static int TrigramTrainCalls;
    internal static int GrammarTrainCalls;
    internal static int GrammarTrainInternalFrequencyFits;
    internal static int PanelMaskReads;
    internal static int PanelPredictNextCalls;
    internal static int ControlMaskReads;

    // Build the vocabulary of the node kinds and the common stream of training tokens over the training files.
    internal static (List<int> Tokens, Dictionary<string, int> KindToIdx) BuildTrainVocabulary(IReadOnlyList<string> sources)
    {
        BuildVocabularyCalls++;
        var result = GrammarMaskFilter.BuildVocabulary(sources);
        if (!result.IsSuccess)
            throw new InvalidOperationException("BuildVocabulary: " + result.ErrorMessage);

        return (result.Value!.Tokens, result.Value.KindToIdx);
    }

    // Turn one source into tokens of node kinds by the training codec.
    internal static IReadOnlyList<int> Tokenize(string source, IReadOnlyDictionary<string, int> kindToIdx)
    {
        TokenizeCalls++;
        return GrammarMaskFilter.TokenizeAstKinds(source, kindToIdx);
    }

    // One common frequency pass of the trigram model over the training stream.
    internal static TrigramModelV2 FitSharedTrigram(IReadOnlyList<int> trainTokens)
    {
        var model = new TrigramModelV2();
        TrigramTrainCalls++;
        var trained = model.Train(trainTokens);
        if (!trained.IsSuccess)
            throw new InvalidOperationException("TrigramModelV2.Train: " + trained.ErrorMessage);

        return model;
    }

    // The training of the grammar of one arm. The only differing input is grammarSources.
    // The product Train creates and trains inside itself its own frequency model NgramPredictor,
    // so the inner frequency pass is counted separately, as the passport requires.
    internal static GrammarMaskFilter TrainArm(
        IReadOnlyList<int> trainTokens,
        IReadOnlyList<string> grammarSources,
        Dictionary<string, int> kindToIdx)
    {
        var filter = new GrammarMaskFilter();
        GrammarTrainCalls++;
        GrammarTrainInternalFrequencyFits++;
        var trained = filter.Train(trainTokens, grammarSources, kindToIdx);
        if (!trained.IsSuccess)
            throw new InvalidOperationException("GrammarMaskFilter.Train: " + trained.ErrorMessage);

        return filter;
    }

    // The reading of the admissible set on the examination panel.
    internal static IReadOnlySet<int> PanelMask(GrammarMaskFilter filter, int prev2, int prev1)
    {
        PanelMaskReads++;
        return filter.ValidContinuations(prev2, prev1);
    }

    // The prediction of the next node kind on the examination panel.
    internal static int PanelPredict(GrammarMaskFilter filter, int prev2, int prev1)
    {
        PanelPredictNextCalls++;
        return filter.PredictNext(prev2, prev1);
    }

    // The reading of the admissible set for the control of the training triples (counted separately from the panel).
    internal static IReadOnlySet<int> ControlMask(GrammarMaskFilter filter, int prev2, int prev1)
    {
        ControlMaskReads++;
        return filter.ValidContinuations(prev2, prev1);
    }

    // All node kinds of the source before the cut by the training codec, to account for unknown kinds.
    internal static List<string> AllKindNames(string source)
    {
        return CSharpSyntaxTree.ParseText(source)
            .GetRoot()
            .DescendantNodes()
            .Select(node => node.Kind().ToString())
            .ToList();
    }
}
