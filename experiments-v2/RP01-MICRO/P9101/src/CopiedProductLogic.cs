// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// A VERBATIM COPY of the product logic for the ninety-first experiment.
// Passport: docs/plans/replanning-possible-diffs/experimets/cards/P91-method-pair-split.md,
// section P91-PRIMARY-01, subcase P91.1.
//
// Block 1 is a copy of the file 12.SemanticCompiler/Prediction/MethodKnn.cs, lines 6-351
//          (the whole live product implementation: the description of a method, the feature
//          extractor, the predictor of the kind of the next method).
//          The mechanical differences of the copy, there are exactly three of them and none changes the computation:
//            1) the declaration of the namespace: it was `namespace SemanticCompiler.Prediction;`,
//               it became `namespace P9101Experiment.Copied;`, otherwise the copy would collide
//               with the product type of the same name;
//            2) the line `using SemanticCompiler;` is added: in the product the result
//               envelope `OperationResult<T>` is visible by the nesting of the namespaces
//               (`SemanticCompiler.Prediction` → `SemanticCompiler`), there is no such
//               nesting in the copy, so it is attached explicitly;
//            3) ONE new method `TrainFromPairs` is added: this is the only
//               experimental change of arm B, it is marked separately below.
//
// Block 2 is a copy of the file 35.ExperimentsV2/Experiments/E13MethodLevelKnn.cs, lines 27-104
//          (the order of the run: extracting the methods, gathering the pairs, the training boundary,
//          the frequency baseline for the comparison, training and asking the predictor).
//          The differences of the copy are listed in the header of the block itself.

namespace P9101Experiment.Copied;

// The result envelope of the product assembly: in the product it is visible without an attachment,
// here it is attached explicitly (mechanical difference 2 of the header of the file).
using SemanticCompiler;

// The namespace of the syntax tree: it is needed to name the type of the node in the choice of
// the source of the features below. The same set of attachments stands in the neighbouring
// structure predictor in this same folder (Prediction/StructuralKnn.cs).
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Packed method signature plus a bag of structural syntax kinds.
public sealed record PackedMethod(
    string PackedString,
    HashSet<string> KindBag,
    short FileId,
    int IndexInFile);

// FIX-KS training material: the methods as extracted, plus a separate projection of
// each method's OUTER body — the syntax it runs itself, with local functions and
// lambdas left out. Only the target side of a pair is trained from this projection,
// so a method that is merely declared inside another method's body no longer decides
// what category that method predicts. Training-only: nothing here is a query feature.
public sealed record MethodScopeMaterial(
    IReadOnlyList<PackedMethod> Methods,
    IReadOnlyDictionary<(short FileId, int IndexInFile), HashSet<string>> TargetScopes,
    string ProjectionVersion = MethodScopeMaterial.OuterBodySyntaxV1)
{
    // The only projection this predictor knows how to train from. A material built by
    // some future projection must be rejected rather than silently trained.
    public const string OuterBodySyntaxV1 = "outer-body-syntax/v1";
}

// Extracts method-level structural signatures for E13.
public static class MethodExtractor
{
    // Extract all methods from one C# source file.
    public static OperationResult<IReadOnlyList<PackedMethod>> Extract(string csharpSource, short fileId = 0)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return OperationResult<IReadOnlyList<PackedMethod>>.Fail("Empty source.", "EMPTY_SOURCE");

        var root = CSharpSyntaxTree.ParseText(csharpSource).GetRoot();
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
        if (methods.Count == 0)
            return OperationResult<IReadOnlyList<PackedMethod>>.Fail("No methods found.", "NO_METHODS");

        var packed = new List<PackedMethod>(methods.Count);
        for (var index = 0; index < methods.Count; index++)
        {
            var method = methods[index];
            packed.Add(new PackedMethod(
                PackedString: PackMethod(method),
                KindBag: ExtractKindBag(method),
                FileId: fileId,
                IndexInFile: index));
        }

        return OperationResult<IReadOnlyList<PackedMethod>>.Ok(packed);
    }

    // FIX-KS: extract the same methods and, from the same single parse, the outer-body
    // projection used for the target side of a pair. The methods themselves and their
    // KindBag are byte-for-byte what Extract produces, so the query side and the
    // distance are untouched; only the extra map is new.
    public static OperationResult<MethodScopeMaterial> ExtractWithTargetScope(
        string csharpSource, short fileId = 0)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return OperationResult<MethodScopeMaterial>.Fail("Empty source.", "EMPTY_SOURCE");

        var root = CSharpSyntaxTree.ParseText(csharpSource).GetRoot();
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
        if (methods.Count == 0)
            return OperationResult<MethodScopeMaterial>.Fail("No methods found.", "NO_METHODS");

        var packed = new List<PackedMethod>(methods.Count);
        var scopes = new Dictionary<(short FileId, int IndexInFile), HashSet<string>>();
        for (var index = 0; index < methods.Count; index++)
        {
            var method = methods[index];
            packed.Add(new PackedMethod(
                PackedString: PackMethod(method),
                KindBag: ExtractKindBag(method),
                FileId: fileId,
                IndexInFile: index));
            scopes[(fileId, index)] = ExtractOuterBodyKindBag(method);
        }

        return OperationResult<MethodScopeMaterial>.Ok(
            new MethodScopeMaterial(packed, scopes));
    }

    // The outer-body projection: walk the body but do not descend into a local function
    // or a lambda, and do not count those two nodes themselves. An uncalled helper
    // declared inside the method therefore stops contributing its syntax to the
    // method's trained category. A method without a body yields an empty set, exactly
    // as the ordinary bag does — this projection claims no improvement there.
    private static HashSet<string> ExtractOuterBodyKindBag(MethodDeclarationSyntax method)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);
        if (method.Body is null)
            return bag;

        var outerNodes = method.Body.DescendantNodes(descendIntoChildren: child =>
            child is not LocalFunctionStatementSyntax
            && child is not AnonymousFunctionExpressionSyntax);

        foreach (var node in outerNodes)
        {
            if (node is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
                continue;

            var abbreviation = AbbreviateKind(node.Kind().ToString());
            if (abbreviation != "?")
                bag.Add(abbreviation);
        }

        return bag;
    }

    // Pack a method into a readable structural signature.
    private static string PackMethod(MethodDeclarationSyntax method)
    {
        var parameters = string.Join(",", method.ParameterList.Parameters.Select(parameter => parameter.Type?.ToString() ?? "?"));
        var bodyKinds = method.Body?
            .DescendantNodes()
            .Select(node => AbbreviateKind(node.Kind().ToString()))
            .Where(kind => kind != "?")
            .Distinct()
            .Take(12)
            .ToArray() ?? [];
        var kinds = bodyKinds.Length == 0 ? "Empty" : string.Join(" ", bodyKinds);
        return $"fn {method.ReturnType} {method.Identifier}({parameters}) [{kinds}]";
    }

    // Build the unordered structural feature set used by the KNN distance.
    //
    // FIX-P83, the experiment about a method written in one line through an arrow (the eighty-third
    // experiment, 1 November 2026). Formerly an early exit with an empty
    // set stood here when there is no block body, and an expression body was not read at all.
    // The consequences are measured: an empty set makes a one-liner perfectly similar
    // (the distance zero) to any declaration without a body and maximally far
    // (the distance one) from its own block semantic twin, and the kind of a method
    // with an empty set is declared "simple".
    //
    // A WARNING TO THOSE WHO WILL EDIT THIS FURTHER: the two lines of reading the nodes
    // below MUST NOT be aligned with each other, this is a load-bearing asymmetry and not
    // carelessness. For a block body the subtree is read WITHOUT the node itself: the block node
    // is the curly braces, it carries no meaning, and the set of the block twin
    // "{ return await R(); }" is measured to equal "Await, Call, Ret" without the block
    // feature. For an expression body the subtree is read TOGETHER with the expression itself: for
    // a one-liner the expression IS the content of the method, and in "=> await R()" there is exactly
    // one await node, the root one. If they are aligned, "=> await R()" will give exactly
    // the same set "Call" as the ordinary "=> Calc()", and "=> Calc()" will return to
    // an empty set: the edit will lose its meaning entirely and not partially.
    private static HashSet<string> ExtractKindBag(MethodDeclarationSyntax method)
    {
        // The set of features of a method: every shortened name of the kind of a node enters once.
        var bag = new HashSet<string>(StringComparer.Ordinal);

        // The nodes that are considered the content of the method; the source is chosen below.
        IEnumerable<SyntaxNode> nodes;
        if (method.Body is not null)
            // An ordinary method with curly braces: the subtree of the block without the block itself.
            nodes = method.Body.DescendantNodes();
        else if (method.ExpressionBody is not null)
            // A method in one line through an arrow: the expression together with its subtree.
            nodes = method.ExpressionBody.Expression.DescendantNodesAndSelf();
        else
            // A real declaration without a body, abstract, in an interface, external:
            // it has neither a block nor an expression, and an empty set is honest for it.
            return bag;

        // We go through the chosen nodes and put their kinds into the set of features.
        foreach (var node in nodes)
        {
            var abbreviation = AbbreviateKind(node.Kind().ToString());
            if (abbreviation != "?")
                bag.Add(abbreviation);
        }

        return bag;
    }

    // Collapse Roslyn kind names into the compact E13 method vocabulary.
    private static string AbbreviateKind(string kind) => kind switch
    {
        "IfStatement" => "If",
        "ElseClause" => "Else",
        "ReturnStatement" => "Ret",
        "ForStatement" => "For",
        "ForEachStatement" => "ForEach",
        "WhileStatement" => "While",
        "InvocationExpression" => "Call",
        "AssignmentExpression" => "Assign",
        "SimpleAssignmentExpression" => "Assign",
        "NullLiteralExpression" => "NullCheck",
        "ThrowStatement" => "Throw",
        "TryStatement" => "Try",
        "CatchClause" => "Catch",
        "LocalDeclarationStatement" => "Decl",
        "BinaryExpression" => "BinOp",
        "MemberAccessExpression" => "Member",
        "ObjectCreationExpression" => "New",
        "AwaitExpression" => "Await",
        "LambdaExpression" => "Lambda",
        "ConditionalExpression" => "Ternary",
        _ when kind.Length <= 6 => kind,
        _ when kind.EndsWith("Expression", StringComparison.Ordinal) => kind[..^10],
        _ when kind.EndsWith("Statement", StringComparison.Ordinal) => kind[..^9],
        _ => "?"
    };
}

// KNN predictor for the canonical type of the next method.
public sealed class MethodKnnPredictor
{
    private readonly List<(PackedMethod Current, PackedMethod Next)> _pairs = [];
    private readonly int _k;

    public MethodKnnPredictor(int k = 5)
    {
        _k = k;
    }

    // Train from ordered method lists, preserving only adjacent methods in the same file.
    public void Train(IReadOnlyList<PackedMethod> methods)
    {
        _pairs.Clear();
        for (var index = 0; index < methods.Count - 1; index++)
        {
            if (methods[index].FileId == methods[index + 1].FileId &&
                methods[index + 1].IndexInFile == methods[index].IndexInFile + 1)
            {
                _pairs.Add((methods[index], methods[index + 1]));
            }
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    // THE ONLY EXPERIMENTAL CHANGE OF THE COPY (arm B).
    // Passport P91-PRIMARY-01: "One mechanical TrainPairs seam over the native pair
    // storage, a common predictor algorithm; A keeps the former reconstruction,
    // B receives immutable pairs".
    //
    // What happens here in human terms: instead of guessing the
    // training pairs from a cut list of methods, the predictor accepts exactly
    // the list of pairs that is already selected by the training boundary. The list
    // is moved into an own storage, so a later change
    // of the list on the side of the caller cannot rewrite the trained memory.
    //
    // The algorithm of the answer, the distance, k, the vote and the rule of the kind of a method do NOT
    // change: this is a seam only over the storage of the pairs.
    // ══════════════════════════════════════════════════════════════════════════
    public void TrainFromPairs(IReadOnlyList<(PackedMethod Current, PackedMethod Next)> pairs)
    {
        _pairs.Clear();
        _pairs.AddRange(pairs);
    }

    // FIX-KS: train from the same adjacency rule, but take the target side's feature
    // set from the outer-body projection instead of the method's full bag. The current
    // side, the query, Jaccard, k, the vote and CanonicalType are all unchanged.
    //
    // The table is replaced only after the whole material validates, so a rejected
    // material leaves previously learned pairs answering. Each accepted target set is
    // copied, so a later change to the projection map cannot rewrite a trained target.
    public OperationResult<int> TrainWithTargetScope(MethodScopeMaterial material)
    {
        if (material.ProjectionVersion != MethodScopeMaterial.OuterBodySyntaxV1)
            return OperationResult<int>.Fail(
                $"Unsupported target scope projection '{material.ProjectionVersion}'.",
                "UNSUPPORTED_TARGET_SCOPE_VERSION");

        var seen = new HashSet<(short, int)>();
        foreach (var method in material.Methods)
        {
            var key = (method.FileId, method.IndexInFile);
            if (!seen.Add(key))
                return OperationResult<int>.Fail(
                    $"Duplicate method key {key}.", "DUPLICATE_METHOD_KEY");

            // An empty projection set is legitimate; a missing one is not.
            if (!material.TargetScopes.ContainsKey(key))
                return OperationResult<int>.Fail(
                    $"No target scope for method {key}.", "TARGET_SCOPE_MISSING_FOR_METHOD");
        }

        var built = new List<(PackedMethod Current, PackedMethod Next)>();
        for (var index = 0; index < material.Methods.Count - 1; index++)
        {
            var current = material.Methods[index];
            var next = material.Methods[index + 1];
            if (current.FileId != next.FileId || next.IndexInFile != current.IndexInFile + 1)
                continue;

            // Only the Next role gets the projected set, and only as a fresh copy. The
            // same method appearing as Current in the following pair keeps its own bag.
            var projected = material.TargetScopes[(next.FileId, next.IndexInFile)];
            built.Add((current, next with
            {
                KindBag = new HashSet<string>(projected, StringComparer.Ordinal)
            }));
        }

        _pairs.Clear();
        _pairs.AddRange(built);
        return OperationResult<int>.Ok(_pairs.Count);
    }

    // Predict the canonical type of the method that should follow the query.
    public string Predict(PackedMethod query)
    {
        if (_pairs.Count == 0)
            return "Mixed";

        return _pairs
            .OrderBy(pair => JaccardDistance(query.KindBag, pair.Current.KindBag))
            .Take(_k)
            .GroupBy(pair => CanonicalType(pair.Next.KindBag))
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .First()
            .Key;
    }

    // Jaccard distance over method kind bags.
    public static double JaccardDistance(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 && b.Count == 0)
            return 0;

        var intersection = a.Count(b.Contains);
        var union = a.Count + b.Count - intersection;
        return union == 0 ? 0 : 1.0 - intersection / (double)union;
    }

    // Average nearest-neighbour distance for scaling diagnostics.
    public double AverageNearestNeighbourDistance(IReadOnlyList<PackedMethod> queries)
    {
        if (_pairs.Count == 0 || queries.Count == 0)
            return 1.0;

        return queries
            .Take(50)
            .Average(query => _pairs.Min(pair => JaccardDistance(query.KindBag, pair.Current.KindBag)));
    }

    // Canonical method type used by the E13 vote.
    public static string CanonicalType(HashSet<string> kinds)
    {
        if (kinds.Contains("Try") || kinds.Contains("Catch"))
            return "ErrorHandling";
        if (kinds.Contains("If") && kinds.Contains("Ret"))
            return "Guard";
        if (kinds.Contains("ForEach") || kinds.Contains("For"))
            return "Loop";
        if (kinds.Contains("Await"))
            return "Async";
        if (kinds.Count == 0)
            return "Simple";
        return "Mixed";
    }

    public int TrainingSize => _pairs.Count;

    public int TrainingPairs => _pairs.Count;

    // ADDED ONLY FOR OBSERVATION, it does not take part in the answer: it allows recording
    // into the raw outputs which pairs exactly lie in the trained memory and which kind
    // of the next method each of them promises. A reading of the state and not a change of it.
    public IReadOnlyList<(PackedMethod Current, PackedMethod Next)> TrainedPairs => _pairs;
}

// ══════════════════════════════════════════════════════════════════════════════
// Block 2. A copy of the order of the run from 35.ExperimentsV2/Experiments/E13MethodLevelKnn.cs,
// lines 27-104. The differences of the copy, there are exactly four of them:
//   1) instead of the product envelope `OperationResult<ExperimentV2Result>` the method
//      returns a simple report object `E13Outcome`: the passport directly permits
//      simple data objects instead of the product API to a small experimental host;
//   2) the parameter of the arm `arm` is added: in arm A the former line of training
//      (line 71 of the original) is executed VERBATIM, in arm B the new seam over the pairs.
//      This is the only factor under study;
//   3) the parameter `k` is added so that the passport value "K1" is set from outside
//      and the default value 5 is not taken from the constructor;
//   4) observations that were not in the original are additionally put into the report
//      object: the identifiers of the training pairs, the actual answers and
//      the reachable kinds of the answer. The computation does not change because of this.
// ══════════════════════════════════════════════════════════════════════════════

// Which arm is executed.
public enum E13Arm
{
    // A: the former reconstruction of the pairs from a cut list of methods (the original, line 71).
    MethodsPrefix,

    // B: the predictor receives exactly the list of pairs selected by the training boundary.
    ExplicitTrainPairs
}

// A simple report object of the experiment instead of the product envelope (difference 1).
public sealed record E13Outcome(
    string Arm,
    int Methods,
    int Pairs,
    int TrainPairsCount,
    int ValPairsCount,
    string MostFrequentType,
    double BaselineAccuracy,
    double BaselineTimeMs,
    double KnnAccuracy,
    double EnhancedTimeMs,
    double AvgNearestDistance,
    bool ShouldScaleUp,
    string TypeDistribution,
    string Notes,
    int KnnTrainedPairsCount,
    IReadOnlyList<string> KnnTrainedPairIds,
    IReadOnlyList<string> KnnTrainedNextLabels,
    IReadOnlyList<string> BaselineTrainPairIds,
    IReadOnlyList<string> ExamPairIds,
    IReadOnlyList<string> ExamGold,
    IReadOnlyList<string> ExamPredictions,
    IReadOnlyList<double> ExamNearestDistance,
    IReadOnlyList<string> ExamNearestPairId,
    IReadOnlyList<string> ReachableAnswers);

// E13: method-level K-NN — AST-packed strings instead of tokens.
//
// Hypothesis: knowing the structure of method N (KindBag), K-NN predicts
// the canonical type of method N+1 better than a frequency baseline.
public sealed class CopiedE13MethodLevelKnn
{
    private readonly int _k;
    public CopiedE13MethodLevelKnn(int k = 5) => _k = k;

    // The human name of a training pair: the file and the places of two neighbouring methods.
    public static string PairId((PackedMethod Current, PackedMethod Next) pair)
        => $"f{pair.Current.FileId}:M{pair.Current.IndexInFile}->f{pair.Next.FileId}:M{pair.Next.IndexInFile}";

    public E13Outcome Run(
        IReadOnlyList<(string Path, string Text)> files,
        E13Arm arm)
    {
        if (files.Count == 0)
            throw new InvalidOperationException("Нет файлов для E13");

        var allMethods = new List<PackedMethod>();
        for (short fid = 0; fid < (short)Math.Min(files.Count, short.MaxValue); fid++)
        {
            var op = MethodExtractor.Extract(files[fid].Text, fid);
            if (op.IsSuccess) allMethods.AddRange(op.Value!);
        }

        if (allMethods.Count < 4)
            throw new InvalidOperationException(
                $"Слишком мало методов: {allMethods.Count}. Нужно ≥ 4.");

        var pairs = new List<(PackedMethod Current, PackedMethod Next)>();
        for (int i = 0; i < allMethods.Count - 1; i++)
            if (allMethods[i].FileId == allMethods[i + 1].FileId &&
                allMethods[i + 1].IndexInFile == allMethods[i].IndexInFile + 1)
                pairs.Add((allMethods[i], allMethods[i + 1]));

        if (pairs.Count < 4)
            throw new InvalidOperationException(
                $"Слишком мало пар методов: {pairs.Count}. Нужно ≥ 4.");

        int split      = (int)(pairs.Count * 0.8);
        var trainPairs = pairs.Take(split).ToList();
        var valPairs   = pairs.Skip(split).ToList();

        // ── Baseline: frequency predictor ────────────────────────────────────
        var t0 = Stopwatch();
        var typeFreq = new Dictionary<string, int>();
        foreach (var (_, next) in trainPairs)
        {
            string typ = MethodKnnPredictor.CanonicalType(next.KindBag);
            typeFreq[typ] = typeFreq.GetValueOrDefault(typ) + 1;
        }
        string mostFreq    = typeFreq.Count > 0 ? typeFreq.MaxBy(kv => kv.Value).Key : "Mixed";
        int baseCorrect    = valPairs.Count(p => MethodKnnPredictor.CanonicalType(p.Next.KindBag) == mostFreq);
        double baselineAcc = valPairs.Count > 0 ? baseCorrect / (double)valPairs.Count : 0;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: K-NN (Jaccard) ──────────────────────────────────────────
        var t1 = Stopwatch();
        var knn = new MethodKnnPredictor(_k);

        // THE ONLY DIFFERING LINE OF THE EXPERIMENT (difference 2 of the header of the block).
        if (arm == E13Arm.MethodsPrefix)
            // Arm A is verbatim line 71 of the original: the predictor is given a cut
            // list of methods, and it guesses the training pairs anew itself.
            knn.Train(allMethods.Take((int)(allMethods.Count * 0.8)).ToList());
        else
            // Arm B is the seam assigned by the passport: the same list of pairs as the frequency
            // baseline of the comparison has is passed directly, without a repeated guess.
            knn.TrainFromPairs(trainPairs);

        int knnCorrect = 0;
        var predictions = new List<string>();
        foreach (var (current, next) in valPairs)
        {
            string predicted = knn.Predict(current);
            predictions.Add(predicted);
            if (predicted == MethodKnnPredictor.CanonicalType(next.KindBag))
                knnCorrect++;
        }
        double knnAcc     = valPairs.Count > 0 ? knnCorrect / (double)valPairs.Count : 0;
        double enhancedMs = ElapsedMs(t1);

        double avgDist  = knn.AverageNearestNeighbourDistance(valPairs.Select(p => p.Current).ToList());
        string typeDist = string.Join(", ", typeFreq.OrderByDescending(kv => kv.Value)
                                                    .Select(kv => $"{kv.Key}={kv.Value}"));

        // ── Observations that were not in the original (difference 4) ───────────────
        // The nearest neighbour of every examination question and its distance: this
        // distinguishes a hit by an exact match from a generalization.
        var nearestDistance = new List<double>();
        var nearestPairId = new List<string>();
        foreach (var (current, _) in valPairs)
        {
            if (knn.TrainedPairs.Count == 0)
            {
                nearestDistance.Add(double.NaN);
                nearestPairId.Add("память пуста");
                continue;
            }

            var best = knn.TrainedPairs
                .Select(p => (Pair: p, Distance: MethodKnnPredictor.JaccardDistance(current.KindBag, p.Current.KindBag)))
                .OrderBy(x => x.Distance)
                .First();
            nearestDistance.Add(best.Distance);
            nearestPairId.Add(PairId(best.Pair));
        }

        // Which kinds of the answer are reachable at all from the trained memory of this arm.
        var reachable = knn.TrainedPairs
            .Select(p => MethodKnnPredictor.CanonicalType(p.Next.KindBag))
            .Distinct()
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();
        if (reachable.Count == 0) reachable.Add("Mixed (память пуста, ответ по умолчанию)");

        return new E13Outcome(
            Arm: arm == E13Arm.MethodsPrefix ? "A" : "B",
            Methods: allMethods.Count,
            Pairs: pairs.Count,
            TrainPairsCount: trainPairs.Count,
            ValPairsCount: valPairs.Count,
            MostFrequentType: mostFreq,
            BaselineAccuracy: baselineAcc,
            BaselineTimeMs: baselineMs,
            KnnAccuracy: knnAcc,
            EnhancedTimeMs: enhancedMs,
            AvgNearestDistance: avgDist,
            ShouldScaleUp: avgDist > 0.6 || valPairs.Count < 5,
            TypeDistribution: typeDist,
            Notes: $"methods={allMethods.Count}, pairs={pairs.Count}, " +
                   $"trainPairs={trainPairs.Count}, k={_k}, " +
                   $"baseAcc={baselineAcc:P1}, knnAcc={knnAcc:P1}, " +
                   $"avgDist={avgDist:F3}, types=[{typeDist}]",
            KnnTrainedPairsCount: knn.TrainingPairs,
            KnnTrainedPairIds: knn.TrainedPairs.Select(PairId).ToList(),
            KnnTrainedNextLabels: knn.TrainedPairs.Select(p => MethodKnnPredictor.CanonicalType(p.Next.KindBag)).ToList(),
            BaselineTrainPairIds: trainPairs.Select(PairId).ToList(),
            ExamPairIds: valPairs.Select(PairId).ToList(),
            ExamGold: valPairs.Select(p => MethodKnnPredictor.CanonicalType(p.Next.KindBag)).ToList(),
            ExamPredictions: predictions,
            ExamNearestDistance: nearestDistance,
            ExamNearestPairId: nearestPairId,
            ReachableAnswers: reachable);
    }

    private static long   Stopwatch() => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t0)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t0)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
