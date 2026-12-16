// A narrow layer of experiment 83 "the expression body of a method turns into emptiness"
// (passport P83-PRIMARY-01, subcase P83.1, row Q083 of the single index).
//
// Why this file exists. Both halves of the product extraction of the features
// of a method are private: packing the signature is 12.SemanticCompiler/Prediction/
// MethodKnn.cs line 122, the set of features is there too, line 137, the shortening
// of the node names is there too, line 154. They cannot be called separately from outside,
// so arm B inevitably requires a COPY of the extractor with one edit.
//
// What is done so that the copy does not turn into an algorithm of its own:
//   1. the copy is verbatim, the edit is hidden behind the switch readExpressionBody;
//   2. with the edit switched off the copy must give byte for byte the same as
//      the product extraction, and this is checked by the number of mismatches (zero);
//   3. the training and the answer in BOTH arms are performed by one and the same product
//      predictor SemanticCompiler.Prediction.MethodKnnPredictor and not by the copy.
//      So the equality of everything except one factor is ensured by construction.
//
// The only variable factor: when a method has no block body, whether to read
// its expression body (one line through an arrow) and its subtree.

namespace P8301Experiment;

using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SemanticCompiler.Prediction;

// The observed values of one method that the card requires:
// whether there is a block body, whether there is an expression body, the size and the composition of the set
// of features, the packed signature.
public sealed record MethodObservation(
    short FileId,
    string FileName,
    int IndexInFile,
    string Identifier,
    bool BodyIsNull,
    bool ExpressionBodyPresent,
    string PackedString,
    IReadOnlyList<string> KindBag,
    int KindBagCount,
    string CanonicalType);

// The outcome of one pass of an arm: the numbers are kept separately from the content that
// will go into the data file, to read them directly, without parsing anonymous types.
public sealed record ArmOutcome(
    string Arm,
    int K,
    bool MainBudget,
    int TrainControlCorrect,
    int TrainControlTotal,
    int ExamCorrect,
    int ExamTotal,
    int Ties,
    int TiesDecidingAnswer,
    double AveragePurity,
    object Payload);

// One row of the diagnostics of a neighbour: which training pair, at which distance,
// which kind of the next method it proposes.
public sealed record NeighbourRow(
    int PairIndex,
    string PairFile,
    double Distance,
    IReadOnlyList<string> CurrentBag,
    string ProposedNextType);

// A copy of the extractor of the features of a method. There is one edit, hidden behind a switch.
public static class ExtractorCopy
{
    // It repeats the product entry point MethodExtractor.Extract (lines 37-59):
    // one parse of the source, all declarations of methods in the order of the document,
    // the place in the file is the ordinal number in this same order.
    public static List<PackedMethod> Extract(string csharpSource, short fileId, bool readExpressionBody)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            throw new InvalidOperationException("Пустой исходник опыта.");

        var root = CSharpSyntaxTree.ParseText(csharpSource).GetRoot();
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
        if (methods.Count == 0)
            throw new InvalidOperationException("В исходнике опыта нет методов.");

        var packed = new List<PackedMethod>(methods.Count);
        for (var index = 0; index < methods.Count; index++)
        {
            var method = methods[index];
            packed.Add(new PackedMethod(
                PackedString: PackMethod(method, readExpressionBody),
                KindBag: ExtractKindBag(method, readExpressionBody),
                FileId: fileId,
                IndexInFile: index));
        }

        return packed;
    }

    // A separate access to the declarations of methods, needed by the panel of the edges: there the
    // nodes themselves are important (whether there is a block body, whether there is an expression body).
    public static List<MethodDeclarationSyntax> Declarations(string csharpSource)
        => CSharpSyntaxTree.ParseText(csharpSource).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();

    // The observed values of one method in the given arm.
    public static MethodObservation Observe(
        MethodDeclarationSyntax method, short fileId, string fileName, int indexInFile, bool readExpressionBody)
    {
        var bag = ExtractKindBag(method, readExpressionBody);
        return new MethodObservation(
            FileId: fileId,
            FileName: fileName,
            IndexInFile: indexInFile,
            Identifier: method.Identifier.ToString(),
            BodyIsNull: method.Body is null,
            ExpressionBodyPresent: method.ExpressionBody is not null,
            PackedString: PackMethod(method, readExpressionBody),
            KindBag: bag.OrderBy(kind => kind, StringComparer.Ordinal).ToList(),
            KindBagCount: bag.Count,
            // The kind of a method is computed by the PRODUCT function and not by mine.
            CanonicalType: MethodKnnPredictor.CanonicalType(bag));
    }

    // A verbatim copy of the product packing of the signature (MethodKnn.cs lines 122-134).
    // THE ONLY edit: when there is no block body and the switch is on, the nodes
    // are taken from the expression body together with the expression itself.
    // With the switch off the branch of the expression body is unreachable, and exactly
    // the product behaviour stays: an empty list of nodes, so the stub word.
    public static string PackMethod(MethodDeclarationSyntax method, bool readExpressionBody)
    {
        var parameters = string.Join(",", method.ParameterList.Parameters.Select(parameter => parameter.Type?.ToString() ?? "?"));

        IEnumerable<SyntaxNode> nodes;
        if (method.Body is not null)
            nodes = method.Body.DescendantNodes();
        else if (readExpressionBody && method.ExpressionBody is not null)
            nodes = method.ExpressionBody.Expression.DescendantNodesAndSelf();
        else
            nodes = Enumerable.Empty<SyntaxNode>();

        var bodyKinds = nodes
            .Select(node => AbbreviateKind(node.Kind().ToString()))
            .Where(kind => kind != "?")
            .Distinct()
            .Take(12)
            .ToArray();
        var kinds = bodyKinds.Length == 0 ? "Empty" : string.Join(" ", bodyKinds);
        return $"fn {method.ReturnType} {method.Identifier}({parameters}) [{kinds}]";
    }

    // A verbatim copy of the product set of features (MethodKnn.cs lines 137-151).
    // The same only edit. With the switch off and in the absence of
    // a block body an empty set is returned, exactly as in the product.
    public static HashSet<string> ExtractKindBag(MethodDeclarationSyntax method, bool readExpressionBody)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);

        IEnumerable<SyntaxNode> nodes;
        if (method.Body is not null)
            nodes = method.Body.DescendantNodes();
        else if (readExpressionBody && method.ExpressionBody is not null)
            nodes = method.ExpressionBody.Expression.DescendantNodesAndSelf();
        else
            return bag;

        foreach (var node in nodes)
        {
            var abbreviation = AbbreviateKind(node.Kind().ToString());
            if (abbreviation != "?")
                bag.Add(abbreviation);
        }

        return bag;
    }

    // A verbatim copy of the product shortening of the node names
    // (MethodKnn.cs lines 154-180). It does not change in either arm.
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

// Diagnostics on top of the answers of the product. NOT a single decision
// of the experiment is made here: the answer is always taken from the product Predict, and these retellings only
// show what the answer was made of and catch ties.
public static class Diagnostics
{
    // A retelling of the product rule of neighbourhood (MethodKnn.cs lines 198-205):
    // neighbouring places of the list, one and the same file, consecutive numbers in the file.
    // That the retelling is faithful is proven by a comparison with the product number of pairs.
    public static List<(PackedMethod Current, PackedMethod Next)> RetoldPairs(IReadOnlyList<PackedMethod> methods)
    {
        var pairs = new List<(PackedMethod Current, PackedMethod Next)>();
        for (var index = 0; index < methods.Count - 1; index++)
        {
            if (methods[index].FileId == methods[index + 1].FileId &&
                methods[index + 1].IndexInFile == methods[index].IndexInFile + 1)
            {
                pairs.Add((methods[index], methods[index + 1]));
            }
        }

        return pairs;
    }

    // All training pairs ordered by the distance to the question, as
    // the product Predict does it (line 265). The distance is computed by the PRODUCT function
    // MethodKnnPredictor.JaccardDistance.
    public static List<NeighbourRow> Neighbours(
        IReadOnlyList<(PackedMethod Current, PackedMethod Next)> pairs,
        PackedMethod query,
        IReadOnlyList<string> pairFileNames)
    {
        var rows = new List<NeighbourRow>();
        for (var index = 0; index < pairs.Count; index++)
        {
            rows.Add(new NeighbourRow(
                PairIndex: index,
                PairFile: index < pairFileNames.Count ? pairFileNames[index] : "?",
                Distance: MethodKnnPredictor.JaccardDistance(query.KindBag, pairs[index].Current.KindBag),
                CurrentBag: pairs[index].Current.KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToList(),
                ProposedNextType: MethodKnnPredictor.CanonicalType(pairs[index].Next.KindBag)));
        }

        return rows.OrderBy(row => row.Distance).ToList();
    }

    // A tie at the boundary of the neighbourhood. We take the k nearest; if the distance of the k-th
    // is shared by MORE pairs than were taken, the cut inside the equidistant group
    // is arbitrary. We separately mark the case when such a group proposes
    // DIFFERENT kinds of the next method: then an arbitrary cut decides the answer.
    public static (int EquidistantGroupSize, bool CutIsArbitrary, bool CutDecidesAnswer, IReadOnlyList<string> GroupTypes)
        TieAtBoundary(IReadOnlyList<NeighbourRow> ordered, int k)
    {
        if (ordered.Count == 0)
            return (0, false, false, Array.Empty<string>());

        var taken = Math.Min(k, ordered.Count);
        var boundaryDistance = ordered[taken - 1].Distance;
        var group = ordered.Where(row => row.Distance == boundaryDistance).ToList();
        var groupSize = group.Count;
        var cutIsArbitrary = groupSize > taken - ordered.Count(row => row.Distance < boundaryDistance);

        // The kinds proposed by the whole equidistant group of the boundary.
        var types = group.Select(row => row.ProposedNextType).Distinct().OrderBy(t => t, StringComparer.Ordinal).ToList();
        var cutDecidesAnswer = cutIsArbitrary && types.Count > 1;
        return (groupSize, cutIsArbitrary, cutDecidesAnswer, types);
    }

    // The purity of the neighbourhood: which share of the k nearest proposes the right kind.
    // This value is stable to the order of inserting the pairs, unlike the answer itself.
    public static double NeighbourhoodPurity(IReadOnlyList<NeighbourRow> ordered, int k, string gold)
    {
        if (ordered.Count == 0) return 0.0;
        var taken = Math.Min(k, ordered.Count);
        var hits = 0;
        for (var index = 0; index < taken; index++)
            if (string.Equals(ordered[index].ProposedNextType, gold, StringComparison.Ordinal))
                hits++;
        return hits / (double)taken;
    }

    // The fingerprint of the training material: a stable text of all pairs, then SHA-256.
    // This is the fingerprint of the INPUT of the training; the private table of pairs of the product cannot be
    // read, so the change of the state is also proven by the observed
    // values of the product (the number of pairs, the mean distance, the answers).
    public static string FingerprintMaterial(IReadOnlyList<(PackedMethod Current, PackedMethod Next)> pairs)
    {
        var builder = new StringBuilder();
        foreach (var (current, next) in pairs)
        {
            builder.Append(current.FileId).Append('/').Append(current.IndexInFile).Append(':');
            builder.Append(string.Join(",", current.KindBag.OrderBy(kind => kind, StringComparer.Ordinal)));
            builder.Append(" -> ");
            builder.Append(next.FileId).Append('/').Append(next.IndexInFile).Append(':');
            builder.Append(string.Join(",", next.KindBag.OrderBy(kind => kind, StringComparer.Ordinal)));
            builder.Append('|').Append(MethodKnnPredictor.CanonicalType(next.KindBag)).Append('\n');
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
