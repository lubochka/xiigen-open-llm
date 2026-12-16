// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// Q130: copies of MethodExtractor only; native PackedMethod and predictor remain in the product assembly.
using SemanticCompiler;
using SemanticCompiler.Prediction;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ScopedExpressionExperiment;
internal static class BaselineMethodExtractor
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

internal static class ScopedExpressionMethodExtractor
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

    // B preserves the block traversal and additionally includes an expression body
    // with its root. Neither local functions nor lambdas (including a root lambda)
    // contribute their boundary nodes or descendants. Absent bodies remain empty.
    private static HashSet<string> ExtractOuterBodyKindBag(MethodDeclarationSyntax method)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);
        // The only factor of B: an own expression enters together with its root;
        // a nested lambda/local function gives away neither its node nor its descendants.
        IEnumerable<SyntaxNode> outerNodes;
        if (method.Body is not null)
            outerNodes = method.Body.DescendantNodes(descendIntoChildren: child =>
                child is not LocalFunctionStatementSyntax
                && child is not AnonymousFunctionExpressionSyntax);
        else if (method.ExpressionBody is not null)
            outerNodes = method.ExpressionBody.Expression.DescendantNodesAndSelf(descendIntoChildren: child =>
                child is not LocalFunctionStatementSyntax
                && child is not AnonymousFunctionExpressionSyntax);
        else
            return bag;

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
