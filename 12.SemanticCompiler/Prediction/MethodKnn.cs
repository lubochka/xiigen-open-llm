// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace SemanticCompiler.Prediction;

// Parse-tree namespace: needed to name the node type when selecting
// the feature source below. The neighboring structure predictor in
// this folder uses the same imports (Prediction/StructuralKnn.cs).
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

    // The outer-body projection: the syntax the method itself runs. A local function
    // or a lambda does not count, not even when that lambda is the whole arrow body.
    // A braced body is read without the brace node. An arrow body is read with its
    // root, so "=> await R()" keeps Await and Call. A method with neither body yields
    // an empty set. This walk is not the query extractor: the query bag still reads
    // every nested node, and the target bag has its own set.
    private static HashSet<string> ExtractOuterBodyKindBag(MethodDeclarationSyntax method)
    {
        // One fresh set. It belongs to the target side of a pair, not to the query.
        var bag = new HashSet<string>(StringComparer.Ordinal);
        // The nodes that are the method's own body. The branch below picks the source.
        IEnumerable<SyntaxNode> outerNodes;
        if (method.Body is not null)
        {
            // Braced method: walk inside the braces, and do not enter a nested function.
            outerNodes = method.Body.DescendantNodes(descendIntoChildren: child =>
                child is not LocalFunctionStatementSyntax
                && child is not AnonymousFunctionExpressionSyntax);
        }
        else if (method.ExpressionBody is not null)
        {
            // The expression after the arrow is the method's own body.
            var expression = method.ExpressionBody.Expression;
            // A lambda standing in for that whole body is still a nested function.
            if (expression is AnonymousFunctionExpressionSyntax)
                return bag;

            // Keep the root node, so a leading await or call is part of the label.
            outerNodes = expression.DescendantNodesAndSelf(descendIntoChildren: child =>
                child is not LocalFunctionStatementSyntax
                && child is not AnonymousFunctionExpressionSyntax);
        }
        else
        {
            // No braces and no arrow: there is no body to label.
            return bag;
        }

        foreach (var node in outerNodes)
        {
            // The nested function's own node is not the enclosing method's syntax.
            if (node is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
                continue;

            // Same short names the rest of this file already uses for a node kind.
            var abbreviation = AbbreviateKind(node.Kind().ToString());
            // "?" means the kind is not part of the method vocabulary.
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
    // FIX-P83, the expression-bodied one-line method experiment (the eighty-
    // third experiment, November 1, 2026). Previously, this returned an empty
    // set early when there was no block body, never reading the expression body.
    // The measured consequences: an empty set makes a one-liner perfectly similar
    // (distance zero) to any bodyless declaration and maximally distant
    // (distance one) from its own semantically equivalent block-bodied method; with
    // an empty set, the method kind is declared "simple".
    //
    // WARNING TO THE NEXT EDITOR: the two node-reading lines
    // below MUST NOT be made symmetrical; this asymmetry is essential, not
    // carelessness. For a block body, the subtree is read WITHOUT the node itself: the block node
    // represents braces and carries no meaning, and the feature set for the block-bodied equivalent
    // "{ return await R(); }" is measured as "Await, Call, Ret", with no block
    // feature. For an expression body, the subtree is read WITH the expression itself:
    // in a one-liner, the expression IS the method content, and "=> await R()" has exactly
    // one await node, at the root. Making the reads symmetrical would make "=> await R()" yield
    // the same "Call" set as ordinary "=> Calc()", while "=> Calc()" would return to
    // an empty set: the change would lose its meaning entirely, not partially.
    private static HashSet<string> ExtractKindBag(MethodDeclarationSyntax method)
    {
        // Method feature set: each abbreviated node-kind name appears once.
        var bag = new HashSet<string>(StringComparer.Ordinal);

        // Nodes considered method content; the source is selected below.
        IEnumerable<SyntaxNode> nodes;
        if (method.Body is not null)
            // An ordinary braced method: the block subtree without the block itself.
            nodes = method.Body.DescendantNodes();
        else if (method.ExpressionBody is not null)
            // An expression-bodied one-line method: the expression together with its subtree.
            nodes = method.ExpressionBody.Expression.DescendantNodesAndSelf();
        else
            // A genuinely bodyless declaration — abstract, in an interface, or external:
            // it has neither block nor expression, so an empty set is accurate.
            return bag;

        // Iterate through the selected nodes and collect their kinds into the feature set.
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

    // FIX-KS: train from the same adjacency rule, but take the target side's feature
    // set from the outer-body projection instead of the method's full bag. The current
    // side, the query, Jaccard, k, the vote and CanonicalType are all unchanged.
    //
    // The table is replaced only after the whole material validates, so a rejected
    // material leaves previously learned pairs answering. The stored target is a set
    // this predictor owns: the projection is copied as the pair is built, so a caller
    // that goes on editing its own material cannot silently rewrite a label that has
    // already been learned. That copy costs one extra set per accepted pair, which is
    // the Train allocation this card measured as the price of the outer-body label.
    // The next role is a separate record, so the same method can still be the current
    // side of the following pair with its own bag.
    public OperationResult<int> TrainWithTargetScope(MethodScopeMaterial material)
    {
        // Unknown projection versions are refused before the table is touched.
        if (material.ProjectionVersion != MethodScopeMaterial.OuterBodySyntaxV1)
            return OperationResult<int>.Fail(
                $"Unsupported target scope projection '{material.ProjectionVersion}'.",
                "UNSUPPORTED_TARGET_SCOPE_VERSION");

        for (var index = 0; index < material.Methods.Count; index++)
        {
            // The method being checked, and the key the projection map uses for it.
            var method = material.Methods[index];
            var key = (method.FileId, method.IndexInFile);
            for (var earlier = 0; earlier < index; earlier++)
            {
                // A second row with the same file and index is not another lesson.
                var previous = material.Methods[earlier];
                if (previous.FileId == method.FileId && previous.IndexInFile == method.IndexInFile)
                    return OperationResult<int>.Fail(
                        $"Duplicate method key {key}.", "DUPLICATE_METHOD_KEY");
            }

            // An empty projection set is legitimate; a missing one is not.
            if (!material.TargetScopes.ContainsKey(key))
                return OperationResult<int>.Fail(
                    $"No target scope for method {key}.", "TARGET_SCOPE_MISSING_FOR_METHOD");
        }

        // The material is usable. Only now replace the pairs that are still answering.
        _pairs.Clear();
        for (var index = 0; index < material.Methods.Count - 1; index++)
        {
            // The method the query is compared with, and the method whose label is stored.
            var current = material.Methods[index];
            var next = material.Methods[index + 1];
            // Neighbours only: same file, and the next index is exactly one higher.
            if (current.FileId != next.FileId || next.IndexInFile != current.IndexInFile + 1)
                continue;

            // The projection the caller built. It stays the caller's set: the caller may
            // keep it, reuse it for the next batch, or edit it after this call returns.
            var projected = material.TargetScopes[(next.FileId, next.IndexInFile)];
            // So the label actually learned is this predictor's own set, filled from that
            // projection and compared the same ordinal way the projection was built. From
            // here on, a later edit outside cannot reach what the pair answers with.
            var ownedLabel = new HashSet<string>(projected, StringComparer.Ordinal);
            // A distinct record keeps the current role's bag when this method is reused.
            _pairs.Add((current, new PackedMethod(
                next.PackedString,
                ownedLabel,
                next.FileId,
                next.IndexInFile)));
        }

        // The number of neighbour pairs now stored.
        return OperationResult<int>.Ok(_pairs.Count);
    }

    // Predict the canonical type of the method that should follow the query.
    //
    // FIX-KNN-TIE-01: a tied vote is resolved by DISTANCE, not label spelling.
    //
    // What was wrong. Voting counted only votes, and ties were resolved by
    // ordinal comparison of label names. The production route creates this predictor
    // with five neighbors (`SemanticCompilerFacade.cs`, line 46) and answers starting
    // at four trained pairs (line 370), so on a set with "one pair per
    // label", the vote is TIED — one vote per label — and the
    // alphabetically first label wins. Measured in experiment eighty-five with the production configuration:
    // all four exam queries received `ErrorHandling`, although their closest
    // pairs differed; the previous label accuracy dropped from four out of four with
    // one neighbor to ZERO out of four with five.
    //
    // Why this is a logical error rather than a setting. For all four queries,
    // the closest pair matched the query EXACTLY, at distance zero, yet the vote
    // still selected a different label. Label spelling has nothing to do with the query:
    // rename `ErrorHandling` to something starting with "Я" (Cyrillic ya), and with the same
    // distances the answer would change. Distance is the very measure on which
    // the mechanism is built, and before the change it was discarded when votes tied.
    //
    // What changed. Distance is computed once and carried forward with the pair.
    // Decision order: more votes; on a tie, smaller distance to the
    // closest neighbor within the group; only if both tie, the previous
    // ordinal name comparison as a last resort to keep the answer
    // deterministic.
    //
    // Cost and boundaries, stated in advance. Distance-weighted voting is NOT introduced:
    // it is a separate untested hypothesis recorded in the registry as a proposed
    // experiment card. The neighbor set is unchanged. Two neighboring
    // predictors in this folder have the same tie-breaking defect
    // (`StructuralKnn.cs`, lines 220–221, and `FileActionKnn.cs`, lines 138–139),
    // but they have no measurements, and production reachability of their tied votes
    // has not been checked. Changing unmeasured code is prohibited, so they are recorded
    // as a separate work item.
    public string Predict(PackedMethod query)
    {
        // Empty trained memory returns the previous absence code: the change does not
        // affect this, and nothing substitutes for having been trained.
        if (_pairs.Count == 0)
            return "Mixed";

        // Distance to each trained pair is computed ONCE and then carried
        // alongside the pair itself. Previously, it existed only inside sorting and was
        // lost by voting time, which is precisely why a tie
        // could only be resolved by label name.
        var neighbours = _pairs
            .Select(pair => (Pair: pair, Distance: JaccardDistance(query.KindBag, pair.Current.KindBag)))
            // Neighbor selection order is UNCHANGED: ascending distance, with
            // equal distances resolved by insertion order because the sort
            // is stable. This change does not alter the `_k` neighbors; resolving
            // equal distances during selection is a separate factor.
            .OrderBy(item => item.Distance)
            .Take(_k)
            .ToArray();

        // Vote by neighbor labels: one group per label, as before.
        return neighbours
            .GroupBy(item => CanonicalType(item.Pair.Next.KindBag))
            // The first rule is unchanged and primary: more votes rank higher.
            .OrderByDescending(group => group.Count())
            // The second rule is new: with equal votes, the group containing
            // a neighbor CLOSER to the query ranks higher. An exact match can no longer
            // lose to a label with the same number of votes.
            .ThenBy(group => group.Min(item => item.Distance))
            // The third rule is the previous ordinal name comparison, used only as a
            // last resort: when both votes and closest distances tie, the mechanism
            // is indifferent to the choice, but the answer must be deterministic.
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
}
