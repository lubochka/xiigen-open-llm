// A copy of the private halves of the product extractor of the features of a method plus
// the only change of arm B, hidden behind a switch.
//
// Why a copy. Both needed halves of the product are private and they cannot be called
// separately from outside:
//   the set of features is 12.SemanticCompiler/Prediction/MethodKnn.cs lines 137-151;
//   packing the signature is there too, lines 122-134;
//   the name shortener is there too, lines 154-180.
// Therefore they are rewritten here verbatim, and the faithfulness of the copy is proven by a number:
// with the edit SWITCHED OFF the copy must match the product extraction,
// zero mismatches are required. The training, the distance and the answer in BOTH arms
// are performed by one and the same product predictor MethodKnnPredictor,
// so the equality of everything except one factor is ensured by construction.
//
// The only change of arm B. The real names of the parse nodes are
// SimpleLambdaExpression for a lambda without parentheses and ParenthesizedLambdaExpression for
// a lambda with parentheses. Neither of them equals the string "LambdaExpression",
// so the explicit branch of the common name (MethodKnn.cs line 174) NEVER FIRES for real
// lambdas: both names fall into the common rule of line 177,
// which cuts off the tail "Expression" and gives TWO DIFFERENT features,
// SimpleLambda and ParenthesizedLambda. Arm B returns the declared intent
// of the author: both real kinds of a lambda receive one common name Lambda.
//
// What does NOT enter here. The feature of the number of lambda arguments (arity) is not added
// in either arm: this is the second subcase of the card, and the card directly forbids
// changing two features at the same time. The third kind of an anonymous function,
// delegate{...}, the node AnonymousMethodExpression, is not affected either:
// the card assigns the replacement of exactly two lambdas.
//
// This file does not change the product sources, the product tests and the past experiments.

namespace P8401Experiment;

using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SemanticCompiler.Prediction;

// One observation of the features of one method: what both arms gave and what
// the product gave. The field "the copy matched the product" is the proof
// that the copy is faithful for the zero panel.
public sealed record TokenObservation(
    string Fixture,
    string Role,
    string MethodName,
    string[] ArmATokens,
    string[] ArmBTokens,
    string[] ProductTokens,
    string ArmAPacked,
    string ArmBPacked,
    string ProductPacked,
    bool CopyBagMatchesProduct,
    bool CopyPackedMatchesProduct,
    bool ArmAHasCollapsedLambdaToken,
    bool ArmBHasSplitLambdaToken,
    string CanonicalTypeArmA,
    string CanonicalTypeArmB);

// One training pair: the query method and the method of the same file that follows it.
public sealed record TrainPair(
    string Form,
    PackedMethod Current,
    PackedMethod Next);

// One neighbour in the ascending order of the distance: whose pair it is, the distance and the kind
// of the next method for which this neighbour votes.
public sealed record NeighbourRow(
    string Form,
    double Distance,
    string NextCanonicalType);

// One answer of the panel: the query, the right answer, the actual answer of the product,
// and the whole analysed order of the neighbours by which this answer was received.
public sealed record PanelAnswer(
    string Query,
    string[] QueryTokens,
    string Gold,
    string Answer,
    bool Correct,
    string VoteReplicatedFromNeighbours,
    bool ProductAnswerMatchesReplicatedVote,
    int EquidistantGroupSizeAtCut,
    bool CutDecidesAnswer,
    NeighbourRow[] Neighbours);

// The outcome of one accuracy panel. The threshold of degeneration is printed next to every
// panel: the best constant answer and the cold answer without training.
public sealed record PanelResult(
    string Panel,
    string Arm,
    int NeighbourCount,
    string NeighbourCountSetting,
    int TrainingPairs,
    int Correct,
    int Total,
    int ConstantAnswerBest,
    int ColdCorrect,
    string FixtureOrder,
    PanelAnswer[] Answers);

// A verbatim copy of the two private halves of the product extractor.
public static class ExtractorCopy
{
    // A copy of the set of features: MethodKnn.cs lines 137-151.
    // A set without repetitions, so two parameter nodes in (x,y) collapse
    // into one, and the number of lambda arguments is not visible even as a count.
    public static HashSet<string> ExtractKindBag(
        MethodDeclarationSyntax method, bool collapseLambdaFamily)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);
        if (method.Body is null)
            return bag;

        foreach (var node in method.Body.DescendantNodes())
        {
            var abbreviation = AbbreviateKind(node.Kind().ToString(), collapseLambdaFamily);
            if (abbreviation != "?")
                bag.Add(abbreviation);
        }

        return bag;
    }

    // A copy of packing the signature: MethodKnn.cs lines 122-134. It does not take part
    // in the distance and is needed only to prove that the copy is faithful.
    public static string PackMethod(
        MethodDeclarationSyntax method, bool collapseLambdaFamily)
    {
        var parameters = string.Join(",", method.ParameterList.Parameters.Select(parameter => parameter.Type?.ToString() ?? "?"));
        var bodyKinds = method.Body?
            .DescendantNodes()
            .Select(node => AbbreviateKind(node.Kind().ToString(), collapseLambdaFamily))
            .Where(kind => kind != "?")
            .Distinct()
            .Take(12)
            .ToArray() ?? [];
        var kinds = bodyKinds.Length == 0 ? "Empty" : string.Join(" ", bodyKinds);
        return $"fn {method.ReturnType} {method.Identifier}({parameters}) [{kinds}]";
    }

    // A copy of the name shortener: MethodKnn.cs lines 154-180.
    // The first three lines of the body are the only change of arm B. Everything below
    // is rewritten from the product without edits, so with the edit switched off the copy
    // must give the same features.
    public static string AbbreviateKind(string kind, bool collapseLambdaFamily)
    {
        if (collapseLambdaFamily && (kind == "SimpleLambdaExpression" || kind == "ParenthesizedLambdaExpression"))
            return "Lambda";

        return kind switch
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
}

// Observers: the order of the neighbours, the cut by equal distances, the fingerprint
// of the training material. None of this takes part in the answer of the product: it is
// only an analysis of how the answer came out.
public static class Diagnostics
{
    // The features in a stable order so that they can be compared by eye and
    // by a fingerprint.
    public static string[] Sorted(HashSet<string> bag)
        => bag.OrderBy(token => token, StringComparer.Ordinal).ToArray();

    // The whole order of the neighbours the way the product builds it: by ascending
    // distance, at equality in the order of getting into the table (the stable
    // sorting of the product, MethodKnn.cs line 265).
    public static NeighbourRow[] Neighbours(PackedMethod query, IReadOnlyList<TrainPair> pairs)
        => pairs
            .Select(pair => new NeighbourRow(
                pair.Form,
                MethodKnnPredictor.JaccardDistance(query.KindBag, pair.Current.KindBag),
                MethodKnnPredictor.CanonicalType(pair.Next.KindBag)))
            .OrderBy(row => row.Distance)
            .ToArray();

    // A repetition of the product vote over the analysed order of the neighbours: we take the first k,
    // count the kinds, at an equality of votes the first by the alphabet wins; this is
    // exactly the rule of the product (MethodKnn.cs lines 267-271).
    public static string ReplicateVote(NeighbourRow[] ordered, int neighbourCount)
    {
        if (ordered.Length == 0)
            return "Mixed";

        return ordered
            .Take(neighbourCount)
            .GroupBy(row => row.NextCanonicalType)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .First()
            .Key;
    }

    // How many neighbours stand at the same distance as the last one that got into
    // the cut, and whether an arbitrary cut changes the answer. This is a check that
    // the "right" answer is not won by the order of insertion.
    public static (int GroupSize, bool CutDecides) CutAtBoundary(
        NeighbourRow[] ordered, int neighbourCount, string answer)
    {
        if (ordered.Length <= neighbourCount)
            return (0, false);

        var boundaryDistance = ordered[neighbourCount - 1].Distance;
        var groupSize = ordered.Count(row => Math.Abs(row.Distance - boundaryDistance) < 1e-12);
        if (groupSize <= 1)
            return (groupSize, false);

        // All kinds that occur among the equidistant ones at the boundary: if
        // there is a kind among them that differs from the chosen answer, the cut decides.
        var labelsAtBoundary = ordered
            .Where(row => Math.Abs(row.Distance - boundaryDistance) < 1e-12)
            .Select(row => row.NextCanonicalType)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return (groupSize, labelsAtBoundary.Any(label => !string.Equals(label, answer, StringComparison.Ordinal)));
    }

    // The fingerprint of the training material passed into the memory: for every pair
    // the features of the query, the features of the next method and its kind. This is the fingerprint
    // of WHAT is being taught; the number of records in the memory itself is taken separately, from
    // the own counter of the product predictor.
    public static string MaterialFingerprint(IReadOnlyList<TrainPair> pairs)
    {
        var builder = new StringBuilder();
        foreach (var pair in pairs)
        {
            builder.Append(pair.Form);
            builder.Append('|');
            builder.Append(string.Join(",", Sorted(pair.Current.KindBag)));
            builder.Append('|');
            builder.Append(string.Join(",", Sorted(pair.Next.KindBag)));
            builder.Append('|');
            builder.Append(MethodKnnPredictor.CanonicalType(pair.Next.KindBag));
            builder.Append(';');
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
