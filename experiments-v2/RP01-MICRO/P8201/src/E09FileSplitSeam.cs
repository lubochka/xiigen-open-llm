// A narrow adapter to the product logic of the structural prediction of the next
// node of the code parse (experiment 82, "one file on both sides of the split").
//
// Why it is needed. The rule of splitting the training data and the construction of the stream of nodes
// live in the experiment file 35.ExperimentsV2/Experiments/E09StructuralKnn.cs, and there
// it is one closed run: the method Run (lines 20-100) builds the stream itself, cuts
// it by the share 0.8 itself and prints the outcome itself. It has no separate public point into which
// "another composition of the training nodes" could be given. Therefore the adapter:
//
//   1) takes THE TRAINING ITSELF AND THE PREDICTION ITSELF from the product as they are. It calls
//      the public product StructuralKnnPredictor.Train (12.SemanticCompiler/
//      Prediction/StructuralKnn.cs line 177), .Predict (line 207),
//      .TrainingSize (line 242) and the public StructuralVectorExtractor.Extract
//      (line 79). Neither the formula of the vector nor the distance function nor the rule of five
//      neighbours is rewritten here.
//   2) RETELLS exactly two things, and they are named exactly so in the report:
//      - the traversal of the nodes of a file and the output of the vector (a retelling of BuildTokenVectors,
//        E09StructuralKnn.cs lines 102-124), so that different
//        compositions of the training nodes could be given;
//      - the per-file numbering of the node kinds (a retelling of lines 113-114), which
//        is needed only by the diagnostic panel.
//   3) THE RULE OF FIVE NEIGHBOURS is retold by a separate function RetoldPredict,
//      line by line by the product Predict (lines 207-224). The retelling is needed
//      only by the diagnostic panel, because the budget of the card is exactly two
//      training fits, and a third fit must not be spent. That the retelling is faithful
//      is proven by running it on the common encoder and comparing it with
//      the product Predict on all cases of the main panel.
//
// The product files 35.ExperimentsV2/Experiments/E09StructuralKnn.cs and
// 12.SemanticCompiler/Prediction/StructuralKnn.cs are NOT changed by this file: they
// are only read and called.

using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SemanticCompiler.Prediction;

namespace P8201Experiment;

// One node of the code parse in the stream of the training or of the exam.
public sealed record PoolNode(
    // The number of the file: it lies in the vector but does not take part in the distance.
    short FileId,
    // The human name of the file so that the origin is visible in the raw data.
    string FileName,
    // The place of the node inside its file counting from zero.
    int PositionInFile,
    // The place of the node in the common stream of all files in a row counting from zero.
    int GlobalPosition,
    // The numeric node kind by Roslyn: the integer value of SyntaxKind.
    int KindInt,
    // The human name of the node kind, for example MethodDeclaration.
    string KindName,
    // The label of this node by the PRODUCT encoder. The value is taken not by my
    // formula but by a call of the product function StructuralVectorExtractor
    // .NodeTypeId (12.SemanticCompiler/Prediction/StructuralKnn.cs line 159),
    // that is, by the remainder of dividing the code of the node kind by 200. The product puts this same encoder
    // as the label of the next node at training (line 199 and line
    // 273 of the consumer SemanticCompilerFacade.cs) and into four fields of the vector itself
    // (lines 145-148).
    int ProductLabel,
    // The product structural vector of this node.
    StructuralVector Vector);

// One training pair: the vector of the current node and the label of the next node.
public sealed record LabeledPair(
    short FileId,
    string FileName,
    int FromPositionInFile,
    int FromGlobalPosition,
    StructuralVector Vector,
    // The label of the next node in the encoder by which the pair was built.
    int NextLabel,
    // The numeric kind of the next node: it does not depend on the encoder.
    int NextKindInt,
    string NextKindName);

// The encoder of a node kind into an integer label.
public sealed class KindCodec
{
    private readonly Dictionary<int, int> _kindToCode;
    private readonly Dictionary<int, int> _codeToKind;

    private KindCodec(Dictionary<int, int> kindToCode, Dictionary<int, int> codeToKind, string name, int unknownCode)
    {
        _kindToCode = kindToCode;
        _codeToKind = codeToKind;
        Name = name;
        UnknownCode = unknownCode;
    }

    // The human name of the encoder for the raw data and the report.
    public string Name { get; }

    // The label for a node kind that was not in the training.
    public int UnknownCode { get; }

    // How many different node kinds the encoder knows.
    public int Size => _kindToCode.Count;

    // THE COMMON STABLE encoder: one label for one node kind in the whole experiment.
    // This is what the card of the experiment requires, because the reference is the kind of the next node.
    // The labels begin with one, zero is left for the kind "did not occur".
    public static KindCodec BuildShared(IEnumerable<PoolNode> trainNodes)
    {
        // All node kinds of the training set, once each, in the ascending order
        // of the numeric value, the same as in the live code line 113.
        var kinds = trainNodes.Select(node => node.KindInt).Distinct().OrderBy(value => value).ToList();
        var kindToCode = new Dictionary<int, int>();
        var codeToKind = new Dictionary<int, int>();
        for (var index = 0; index < kinds.Count; index++)
        {
            // The label is greater by one than the ordinal number: zero is taken by "did not occur".
            kindToCode[kinds[index]] = index + 1;
            codeToKind[index + 1] = kinds[index];
        }
        return new KindCodec(kindToCode, codeToKind, "общий устойчивый кодировщик вида узла", 0);
    }

    // THE PER-FILE encoder: a retelling of the live lines 113-114, where the label is
    // the ordinal number of the node kind inside ONE file counting from zero.
    // Exactly because of it one integer means different kinds in two files.
    public static KindCodec BuildPerFile(IEnumerable<PoolNode> fileNodes, string fileName)
    {
        var kinds = fileNodes.Select(node => node.KindInt).Distinct().OrderBy(value => value).ToList();
        var kindToCode = new Dictionary<int, int>();
        var codeToKind = new Dictionary<int, int>();
        for (var index = 0; index < kinds.Count; index++)
        {
            // The numbering from zero and without a spare label, exactly as in the live code.
            kindToCode[kinds[index]] = index;
            codeToKind[index] = kinds[index];
        }
        return new KindCodec(kindToCode, codeToKind, "пер-файловая нумерация файла " + fileName, -1);
    }

    // The label of the node kind; if the kind is unknown, the label "did not occur".
    public int Encode(int kindInt) => _kindToCode.TryGetValue(kindInt, out var code) ? code : UnknownCode;

    // The reverse translation of a label into the numeric node kind; zero if the label is empty.
    public int DecodeKindInt(int code) => _codeToKind.TryGetValue(code, out var kind) ? kind : 0;

    // The reverse translation of a label into the human name of the node kind.
    public string DecodeKindName(int code)
        => _codeToKind.TryGetValue(code, out var kind) ? ((SyntaxKind)kind).ToString() : "НЕ_ВСТРЕЧАЛСЯ";

    // The mapping "label -> node kind" as a whole: it goes into the raw data of the experiment
    // so that the comparison with the reference can be rechecked by hand.
    public List<object> MappingForRaw()
        => _codeToKind.OrderBy(pair => pair.Key)
            .Select(pair => (object)new
            {
                label = pair.Key,
                kindInt = pair.Value,
                kindName = ((SyntaxKind)pair.Value).ToString()
            })
            .ToList();
}

public static class E09FileSplitSeam
{
    // The construction of the stream of nodes over the files in a row.
    //
    // A retelling of BuildTokenVectors (E09StructuralKnn.cs lines 102-124) with one
    // difference: the label of the node is NOT assigned here. The live code at once nailed to
    // the node a per-file ordinal number, because of which the stream of two files lost
    // the link of the label with the node kind. Here the node kind itself is stored at the node, and the label
    // is put by the chosen encoder: this is what allows showing two panels.
    //
    // The vector is taken from the product: StructuralVectorExtractor.Extract, line 79.
    //
    // The initial number of the file is moved into a parameter: the training files get numbers
    // from zero, as in the live code, and the examination ones from ten, so that in the raw
    // data the numbers do not cross. This does not affect the measurement: the number of the file
    // does not take part in the distance function (StructuralKnn.cs lines 27-35).
    public static List<PoolNode> BuildPool(
        IReadOnlyList<(string Name, string Source)> files,
        short startFileId = 0)
    {
        var result = new List<PoolNode>();
        // The number of the file grows the same way as in the live code: a short integer in order.
        for (var index = 0; index < files.Count; index++)
        {
            var fileId = (short)(startFileId + index);
            // Parsing the text of the file into a Roslyn tree, as in the live line 106.
            var tree = CSharpSyntaxTree.ParseText(files[index].Source);
            // All nodes of the tree in the order of the traversal, as in the live line 107.
            var nodes = tree.GetRoot().DescendantNodes().ToList();
            for (var position = 0; position < nodes.Count; position++)
            {
                var node = nodes[position];
                result.Add(new PoolNode(
                    FileId: fileId,
                    FileName: files[index].Name,
                    PositionInFile: position,
                    // The place in the common stream: the length of the stream gathered so far.
                    GlobalPosition: result.Count,
                    KindInt: (int)node.Kind(),
                    KindName: node.Kind().ToString(),
                    // The label by the product encoder: a call of the product function.
                    ProductLabel: StructuralVectorExtractor.NodeTypeId(node),
                    // The product extraction of the vector without a cache, the prediction path.
                    Vector: StructuralVectorExtractor.Extract(node, fileId)));
            }
        }
        return result;
    }

    // The training pairs only inside one file.
    //
    // The live code made the pairs by a shift of the whole stream by one node
    // (E09StructuralKnn.cs line 64: train.Zip(train.Skip(1))), and at the junction
    // of the files a pair "the last node of the first file -> the first node
    // of the second" came out. The card of the experiment forbids interfile transitions in both arms,
    // so a pair is taken only when the next node is from the same file and
    // stands right after the current one.
    public static List<LabeledPair> FileLocalPairs(IReadOnlyList<PoolNode> nodes, KindCodec codec)
        => FileLocalPairs(nodes, next => codec.Encode(next.KindInt));

    // The same pairs, but the label of the next node is given by the passed function. The third
    // panel is built through it: the label is taken by the product encoder.
    public static List<LabeledPair> FileLocalPairs(
        IReadOnlyList<PoolNode> nodes,
        Func<PoolNode, int> labelOfNext)
    {
        var result = new List<LabeledPair>();
        for (var index = 0; index + 1 < nodes.Count; index++)
        {
            var current = nodes[index];
            var next = nodes[index + 1];
            // We skip the junction of the files: it is the forbidden interfile transition.
            if (current.FileId != next.FileId) continue;
            // We skip a gap inside a file too: a pair must be a neighbouring one.
            if (next.PositionInFile != current.PositionInFile + 1) continue;
            result.Add(new LabeledPair(
                FileId: current.FileId,
                FileName: current.FileName,
                FromPositionInFile: current.PositionInFile,
                FromGlobalPosition: current.GlobalPosition,
                Vector: current.Vector,
                // The label of the next node is put by the passed labelling function.
                NextLabel: labelOfNext(next),
                NextKindInt: next.KindInt,
                NextKindName: next.KindName));
        }
        return result;
    }

    // How many interfile junctions would occur in this set under the original
    // rule of pairs. The number is printed in the report and must be zero in both arms.
    public static int CrossFileAdjacencyCount(IReadOnlyList<PoolNode> nodes)
    {
        var count = 0;
        for (var index = 0; index + 1 < nodes.Count; index++)
            if (nodes[index].FileId != nodes[index + 1].FileId) count++;
        return count;
    }

    // A retelling of the product prediction (StructuralKnn.cs lines 207-224),
    // line by line: an empty training gives zero; otherwise the five nearest by
    // the distance, the most frequent label among them, at equality the smaller label.
    // The distance is taken from the product: StructuralVector.DistanceTo, line 27.
    public static int RetoldPredict(
        IReadOnlyList<(StructuralVector Vector, int NextToken)> training,
        StructuralVector context,
        int k)
    {
        // The cold answer of the product on an untrained predictor is zero.
        if (training.Count == 0) return 0;

        // The five nearest: the sorting is stable, like the product OrderBy.
        var nearest = training
            .Select(item => (Distance: context.DistanceTo(item.Vector), item.NextToken))
            .OrderBy(item => item.Distance)
            .Take(k)
            .ToArray();

        // The most frequent label among the neighbours, at equality the smaller label.
        return nearest
            .GroupBy(item => item.NextToken)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .First()
            .Key;
    }

    // The pairs in the form in which the product training method expects them.
    public static List<(StructuralVector vector, int nextToken)> ForTraining(IReadOnlyList<LabeledPair> pairs)
        => pairs.Select(pair => (pair.Vector, pair.NextLabel)).ToList();

    // The same pairs in the form accepted by the retelling of the prediction.
    public static List<(StructuralVector Vector, int NextToken)> ForRetold(IReadOnlyList<LabeledPair> pairs)
        => pairs.Select(pair => (pair.Vector, pair.NextLabel)).ToList();

    // The text record of a vector: all ten fields in the order of the declaration.
    // It is needed for the fingerprint of the trained state, so the order of the fields is fixed.
    public static string VectorText(StructuralVector vector)
        => string.Join(",",
            vector.AstNodeType,
            vector.Parent1Type,
            vector.Parent2Type,
            vector.Parent3Type,
            vector.PositionInParent,
            vector.SiblingCount,
            vector.DepthInMethod,
            vector.ScopeDepth,
            vector.FileId,
            vector.SyntacticRole);

    // The fingerprint of the trained state of the predictor.
    //
    // The trained state of this unit is its list of pairs (StructuralKnn.cs line
    // 168), and it is closed for reading from outside, while the exam by the requirement of the work order goes
    // only through the public interface. Therefore the fingerprint is computed by the very
    // set of pairs that is passed into the public training method, in the order
    // of passing, and the match of the number of pairs is checked by the public property
    // TrainingSize (line 242). The fingerprint of an empty string corresponds to
    // an empty state.
    public static string FingerprintTrainingState(IReadOnlyList<LabeledPair> pairs)
    {
        var builder = new StringBuilder();
        foreach (var pair in pairs)
        {
            builder.Append(pair.FileName).Append('|');
            builder.Append(pair.FromPositionInFile).Append('|');
            builder.Append(VectorText(pair.Vector)).Append('|');
            builder.Append(pair.NextLabel).Append('|');
            builder.Append(pair.NextKindInt).Append('\n');
        }
        return Sha256(builder.ToString());
    }

    // The fingerprint of an arbitrary text: the hexadecimal record of SHA-256 in lower case.
    public static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
