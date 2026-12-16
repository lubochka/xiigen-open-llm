// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace SemanticCompiler.Prediction;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Packed method signature plus a bag of structural syntax kinds.
public sealed record PackedMethod(
    string PackedString,
    HashSet<string> KindBag,
    short FileId,
    int IndexInFile);

// THE FACTOR OF EXPERIMENT METHOD-KNN-TARGET-SCOPE-01.
// The extraction material: the original packed methods and a separate projection of the scope
// of the outer method. The projection is computed on the same parse tree and in the same order,
// while the original packed methods stay unchanged.
public sealed record MethodScopeMaterial(
    IReadOnlyList<PackedMethod> Methods,
    IReadOnlyDictionary<(short FileId, int IndexInFile), HashSet<string>> TargetScopes);

// The observation of one prediction: the nearest pairs, the distances and the votes are already computed
// by the call itself; the observer recomputes nothing and works the same in both arms.
public sealed record MethodKnnNeighbourObservation(
    short FileId,
    int IndexInFile,
    double Distance,
    string NextCanonicalType);

public sealed record MethodKnnPairSnapshot(
    short CurrentFileId,
    int CurrentIndexInFile,
    string[] CurrentKinds,
    short NextFileId,
    int NextIndexInFile,
    string[] NextKinds);

public sealed record MethodKnnPredictionObservation(
    int TrainingPairs,
    int K,
    string Winner,
    IReadOnlyList<MethodKnnNeighbourObservation> Neighbours);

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

    // THE FACTOR OF THE EXPERIMENT: the same extraction plus a separate projection of the outer method's scope.
    // One and the same parsing of the text and the same order of the method declarations; the packed
    // methods and their original marker sets are created by the former functions without changes.
    public static OperationResult<MethodScopeMaterial> ExtractWithTargetScope(string csharpSource, short fileId = 0)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return OperationResult<MethodScopeMaterial>.Fail("Empty source.", "EMPTY_SOURCE");

        var root = CSharpSyntaxTree.ParseText(csharpSource).GetRoot();
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
        if (methods.Count == 0)
            return OperationResult<MethodScopeMaterial>.Fail("No methods found.", "NO_METHODS");

        var packed = new List<PackedMethod>(methods.Count);
        var scopes = new Dictionary<(short FileId, int IndexInFile), HashSet<string>>(methods.Count);
        for (var index = 0; index < methods.Count; index++)
        {
            var method = methods[index];
            packed.Add(new PackedMethod(
                PackedString: PackMethod(method),
                KindBag: ExtractKindBag(method),
                FileId: fileId,
                IndexInFile: index));
            scopes[(fileId, index)] = ExtractTargetScopeKindBag(method);
        }

        return OperationResult<MethodScopeMaterial>.Ok(new MethodScopeMaterial(packed, scopes));
    }

    // THE FACTOR OF THE EXPERIMENT: the markers only of the control operations of the outer method itself.
    // Nested local functions and lambdas that are not called are not expanded and do not themselves get
    // into the set; everything else is shortened by the former name function and compared ordinally.
    private static HashSet<string> ExtractTargetScopeKindBag(MethodDeclarationSyntax method)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);
        if (method.Body is null)
            return bag;

        foreach (var node in method.Body.DescendantNodes(descendIntoChildren: child =>
                     child is not LocalFunctionStatementSyntax && child is not AnonymousFunctionExpressionSyntax))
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
    private static HashSet<string> ExtractKindBag(MethodDeclarationSyntax method)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);
        if (method.Body is null)
            return bag;

        foreach (var node in method.Body.DescendantNodes())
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
    private readonly IReadOnlyDictionary<(short FileId, int IndexInFile), HashSet<string>>? _targetScopes;
    private readonly bool _useTargetScope;

    // THE FACTOR OF THE EXPERIMENT: both arms receive one and the same projection material; only the flag
    // tells them apart. Each set is copied by a protective copy, so that the owner of the material
    // cannot change the trained memory after the intake.
    public MethodKnnPredictor(
        int k = 5,
        IReadOnlyDictionary<(short FileId, int IndexInFile), HashSet<string>>? targetScopes = null,
        bool useTargetScope = false)
    {
        _k = k;
        _useTargetScope = useTargetScope;

        if (targetScopes is not null)
        {
            var copy = new Dictionary<(short FileId, int IndexInFile), HashSet<string>>(targetScopes.Count);
            foreach (var entry in targetScopes)
            {
                if (entry.Value is null)
                    throw new ArgumentException("TARGET_SCOPE_SET_NULL", nameof(targetScopes));
                copy[entry.Key] = new HashSet<string>(entry.Value, StringComparer.Ordinal);
            }

            _targetScopes = copy;
        }

        if (useTargetScope && _targetScopes is null)
            throw new ArgumentException("TARGET_SCOPE_MAP_REQUIRED", nameof(targetScopes));
    }

    // The check of the material is performed the same way in both arms and before the memory is cleared:
    // the method keys are unique, there is a projection for each method, and not one set is a
    // null reference. An error stops the training entirely, no partial memory is left.
    private void RequireUsableTargetScopes(IReadOnlyList<PackedMethod> methods)
    {
        var keys = new HashSet<(short FileId, int IndexInFile)>();
        foreach (var method in methods)
        {
            if (!keys.Add((method.FileId, method.IndexInFile)))
                throw new InvalidOperationException("DUPLICATE_METHOD_KEY");

            if (_targetScopes is null)
                continue;

            if (!_targetScopes.TryGetValue((method.FileId, method.IndexInFile), out var scope) || scope is null)
                throw new InvalidOperationException("TARGET_SCOPE_MISSING_FOR_METHOD");
        }
    }

    // Train from ordered method lists, preserving only adjacent methods in the same file.
    public void Train(IReadOnlyList<PackedMethod> methods)
    {
        RequireUsableTargetScopes(methods);
        _pairs.Clear();
        for (var index = 0; index < methods.Count - 1; index++)
        {
            if (methods[index].FileId == methods[index + 1].FileId &&
                methods[index + 1].IndexInFile == methods[index].IndexInFile + 1)
            {
                if (_useTargetScope)
                {
                    // THE FACTOR OF THE EXPERIMENT: the target side of a pair receives a separate record with the projection
                    // of the outer method's scope. The original methods and their marker sets do not change,
                    // so the same method as the current one in the next pair stays the former one.
                    var next = methods[index + 1];
                    _pairs.Add((methods[index], next with
                    {
                        KindBag = new HashSet<string>(
                            _targetScopes![(next.FileId, next.IndexInFile)], StringComparer.Ordinal)
                    }));
                }
                else
                {
                    _pairs.Add((methods[index], methods[index + 1]));
                }
            }
        }
    }

    // The observer of the experiment: it is switched on the same way in both arms and only records the distances,
    // the nearest pairs and the vote already computed by this same call.
    public Action<MethodKnnPredictionObservation>? PredictionObserver { get; set; }

    // Predict the canonical type of the method that should follow the query.
    public string Predict(PackedMethod query)
    {
        if (_pairs.Count == 0)
        {
            PredictionObserver?.Invoke(new MethodKnnPredictionObservation(
                0, _k, "Mixed", Array.Empty<MethodKnnNeighbourObservation>()));
            return "Mixed";
        }

        // The same order and the same vote as before; the sequence is materialised
        // once, so that the observer reads it without a single repeated computation.
        var nearest = _pairs
            .OrderBy(pair => JaccardDistance(query.KindBag, pair.Current.KindBag))
            .Take(_k)
            .ToArray();

        var winner = nearest
            .GroupBy(pair => CanonicalType(pair.Next.KindBag))
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .First()
            .Key;

        if (PredictionObserver is not null)
        {
            var neighbours = new MethodKnnNeighbourObservation[nearest.Length];
            for (var index = 0; index < nearest.Length; index++)
            {
                var pair = nearest[index];
                neighbours[index] = new MethodKnnNeighbourObservation(
                    pair.Current.FileId,
                    pair.Current.IndexInFile,
                    JaccardDistance(query.KindBag, pair.Current.KindBag),
                    CanonicalType(pair.Next.KindBag));
            }

            PredictionObserver(new MethodKnnPredictionObservation(_pairs.Count, _k, winner, neighbours));
        }

        return winner;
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

    // The observation of the trained memory: a copy of the marker sets of each pair after the training.
    // Only a copying of the sets already saved, without a repeated computation of distances,
    // categories or predictions; it works the same in both arms.
    public IReadOnlyList<MethodKnnPairSnapshot> SnapshotPairs() =>
        _pairs.Select(pair => new MethodKnnPairSnapshot(
            pair.Current.FileId,
            pair.Current.IndexInFile,
            pair.Current.KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray(),
            pair.Next.FileId,
            pair.Next.IndexInFile,
            pair.Next.KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray()))
        .ToArray();

    public int TrainingSize => _pairs.Count;

    public int TrainingPairs => _pairs.Count;
}
