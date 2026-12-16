// AST-SIB-CACHE-01 runner: measures one real StructuralKnnPredictor.TrainFromSource per process.
// Arm A is the pinned original; arm B adds only a scoped sibling-feature cache inside TrainFromSource.
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

// One training row in a namespace-independent canonical shape.
internal readonly record struct Row(
    short AstNodeType,
    short Parent1Type,
    short Parent2Type,
    short Parent3Type,
    byte PositionInParent,
    byte SiblingCount,
    byte DepthInMethod,
    byte ScopeDepth,
    short FileId,
    byte SyntacticRole,
    int NextToken);

// Uniform access to either arm's concrete predictor type.
internal interface IArmModel
{
    int TrainingSize { get; }
    void TrainFromSource(string source, short fileId);
    int PredictFromNode(SyntaxNode node, short fileId);
    short NodeTypeId(SyntaxNode node);
    IReadOnlyList<Row> Snapshot();
}

// Arm A wrapper: calls the pinned original code unchanged.
internal sealed class ArmA : IArmModel
{
    private readonly AstSibCache01.A.StructuralKnnPredictor _model = new();

    public int TrainingSize => _model.TrainingSize;

    public void TrainFromSource(string source, short fileId) => _model.TrainFromSource(source, fileId);

    public int PredictFromNode(SyntaxNode node, short fileId) => _model.PredictFromNode(node, fileId);

    public short NodeTypeId(SyntaxNode node) => AstSibCache01.A.StructuralVectorExtractor.NodeTypeId(node);

    // Read-only reflection snapshot of the learned memory, taken outside the timed section.
    public IReadOnlyList<Row> Snapshot()
    {
        var field = typeof(AstSibCache01.A.StructuralKnnPredictor)
            .GetField("_training", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var items = (List<(AstSibCache01.A.StructuralVector Vector, int NextToken)>)field.GetValue(_model)!;
        var rows = new List<Row>(items.Count);
        foreach (var item in items)
        {
            var v = item.Vector;
            rows.Add(new Row(v.AstNodeType, v.Parent1Type, v.Parent2Type, v.Parent3Type,
                v.PositionInParent, v.SiblingCount, v.DepthInMethod, v.ScopeDepth,
                v.FileId, v.SyntacticRole, item.NextToken));
        }

        return rows;
    }
}

// Arm B wrapper: same public surface, cached sibling features inside training only.
internal sealed class ArmB : IArmModel
{
    private readonly AstSibCache01.B.StructuralKnnPredictor _model = new();

    public int TrainingSize => _model.TrainingSize;

    public void TrainFromSource(string source, short fileId) => _model.TrainFromSource(source, fileId);

    public int PredictFromNode(SyntaxNode node, short fileId) => _model.PredictFromNode(node, fileId);

    public short NodeTypeId(SyntaxNode node) => AstSibCache01.B.StructuralVectorExtractor.NodeTypeId(node);

    public IReadOnlyList<Row> Snapshot()
    {
        var field = typeof(AstSibCache01.B.StructuralKnnPredictor)
            .GetField("_training", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var items = (List<(AstSibCache01.B.StructuralVector Vector, int NextToken)>)field.GetValue(_model)!;
        var rows = new List<Row>(items.Count);
        foreach (var item in items)
        {
            var v = item.Vector;
            rows.Add(new Row(v.AstNodeType, v.Parent1Type, v.Parent2Type, v.Parent3Type,
                v.PositionInParent, v.SiblingCount, v.DepthInMethod, v.ScopeDepth,
                v.FileId, v.SyntacticRole, item.NextToken));
        }

        return rows;
    }
}

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        try
        {
            var compareIndex = Array.IndexOf(args, "--compare");
            if (compareIndex >= 0)
                return Compare(args[compareIndex + 1]);

            return RunArm(Arg(args, "--arm"), Arg(args, "--profile"), Arg(args, "--output"));
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 2;
        }
    }

    // Read one required command-line value.
    private static string Arg(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length)
            throw new ArgumentException($"MISSING_ARG {name}");
        return args[index + 1];
    }

    // Write a file only when it does not exist yet; partial attempts are never overwritten.
    private static void WriteNew(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static void WriteJson(string path, object value) =>
        WriteNew(path, JsonSerializer.Serialize(value, JsonOptions) + "\n");

    // Canonical namespace-independent text of the learned state, in fixed field order.
    private static string CanonicalText(IReadOnlyList<Row> rows)
    {
        var builder = new StringBuilder();
        foreach (var r in rows)
        {
            builder.Append(r.AstNodeType).Append(',')
                .Append(r.Parent1Type).Append(',')
                .Append(r.Parent2Type).Append(',')
                .Append(r.Parent3Type).Append(',')
                .Append(r.PositionInParent).Append(',')
                .Append(r.SiblingCount).Append(',')
                .Append(r.DepthInMethod).Append(',')
                .Append(r.ScopeDepth).Append(',')
                .Append(r.FileId).Append(',')
                .Append(r.SyntacticRole).Append(',')
                .Append(r.NextToken).Append('\n');
        }

        return builder.ToString();
    }

    private static string Sha256(string text)
    {
        var hash = SHA256.HashData(new UTF8Encoding(false).GetBytes(text));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // Execute exactly one training of one arm on one profile, with 16 frozen queries before and after.
    private static int RunArm(string arm, string profile, string output)
    {
        var host = AppContext.BaseDirectory;
        var hostRoot = Path.GetFullPath(Path.Combine(host, "..", "..", ".."));
        var dataDir = Path.Combine(hostRoot, "data");

        Directory.CreateDirectory(output);
        using (new FileStream(Path.Combine(output, "training.claim"),
                   FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
        }

        var trainFile = profile switch
        {
            "narrow" => "train-narrow.cs",
            "wide" => "train-wide.cs",
            _ => throw new ArgumentException($"BAD_PROFILE {profile}")
        };

        var trainText = File.ReadAllText(Path.Combine(dataDir, trainFile));
        var heldoutText = File.ReadAllText(Path.Combine(dataDir, "heldout.cs"));

        IArmModel model = arm switch
        {
            "A" => new ArmA(),
            "B" => new ArmB(),
            _ => throw new ArgumentException($"BAD_ARM {arm}")
        };

        // The 16-query exam panel is parsed once and never enters training.
        var examNodes = CSharpSyntaxTree.ParseText(heldoutText).GetRoot().DescendantNodes().ToArray();
        if (examNodes.Length < 17)
            throw new InvalidOperationException($"EXAM_PANEL_TOO_SMALL {examNodes.Length}");

        var queries = new List<(SyntaxNode Node, int Gold, string GoldKind)>();
        for (var i = 0; i < 16; i++)
            queries.Add((examNodes[i], model.NodeTypeId(examNodes[i + 1]), examNodes[i + 1].Kind().ToString()));

        var before = model.Snapshot();
        var predictionsBefore = queries.Select(q => model.PredictFromNode(q.Node, 0)).ToArray();
        var accuracyBefore = predictionsBefore.Where((p, i) => p == queries[i].Gold).Count() / 16.0;
        var sizeBefore = model.TrainingSize;

        // Timed section: the whole real TrainFromSource, nothing else.
        var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var ticksStart = Stopwatch.GetTimestamp();
        model.TrainFromSource(trainText, 0);
        var ticksEnd = Stopwatch.GetTimestamp();
        var allocatedEnd = GC.GetAllocatedBytesForCurrentThread();

        var after = model.Snapshot();
        var predictionsAfter = queries.Select(q => model.PredictFromNode(q.Node, 0)).ToArray();
        var accuracyAfter = predictionsAfter.Where((p, i) => p == queries[i].Gold).Count() / 16.0;

        var elapsedMs = (ticksEnd - ticksStart) * 1000.0 / Stopwatch.Frequency;
        var trainNodes = CSharpSyntaxTree.ParseText(trainText).GetRoot().DescendantNodes().ToArray();
        var maxParentWidth = trainNodes
            .Where(n => n.Parent is not null)
            .GroupBy(n => n.Parent!)
            .Select(g => g.Count())
            .DefaultIfEmpty(0)
            .Max();

        WriteJson(Path.Combine(output, "state-before.json"), new
        {
            trainingSize = sizeBefore,
            sha256 = Sha256(CanonicalText(before)),
            rows = before
        });

        WriteJson(Path.Combine(output, "state-after.json"), new
        {
            trainingSize = model.TrainingSize,
            sha256 = Sha256(CanonicalText(after)),
            rows = after
        });

        WriteJson(Path.Combine(output, "predictions.json"), new
        {
            arm,
            profile,
            queries = queries.Select((q, i) => new
            {
                index = i,
                queryKind = q.Node.Kind().ToString(),
                goldCompactId = q.Gold,
                goldSyntaxKind = q.GoldKind,
                predictedBefore = predictionsBefore[i],
                predictedAfter = predictionsAfter[i]
            }).ToArray()
        });

        WriteJson(Path.Combine(output, "metrics.json"), new
        {
            arm,
            profile,
            train_allocated_bytes = allocatedEnd - allocatedStart,
            train_elapsed_ms = Math.Round(elapsedMs, 4),
            training_calls = 1,
            training_size_before = sizeBefore,
            training_size_after = model.TrainingSize,
            trained_pairs_sha256 = Sha256(CanonicalText(after)),
            next_compact_id_accuracy_before = accuracyBefore,
            next_compact_id_accuracy_after = accuracyAfter,
            input_bytes = new UTF8Encoding(false).GetByteCount(trainText),
            input_ast_nodes = trainNodes.Length,
            max_parent_child_count = maxParentWidth,
            exam_queries = 16,
            peak_rss_bytes = "NOT_MEASURED",
            cpu_time_ms = "NOT_MEASURED",
            semantic_free_answer_accuracy = "NOT_MEASURED",
            runtime = Environment.Version.ToString(),
            roslyn = typeof(CSharpSyntaxTree).Assembly.GetName().Version?.ToString()
        });

        WriteJson(Path.Combine(output, "status.json"), new
        {
            arm,
            profile,
            execution_status = "COMPLETED",
            training_started = true,
            exception = (string?)null
        });

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{arm}/{profile} OK alloc={allocatedEnd - allocatedStart} ms={elapsedMs:F3} size={model.TrainingSize} accBefore={accuracyBefore:F3} accAfter={accuracyAfter:F3}"));
        return 0;
    }

    // Read-only comparison of the four finished arms. No training, no inference, no process launch.
    private static int Compare(string attemptRoot)
    {
        var phases = new[] { "nA", "nB", "wA", "wB" };
        var metrics = new Dictionary<string, JsonElement>();
        var predictions = new Dictionary<string, JsonElement>();
        foreach (var phase in phases)
        {
            metrics[phase] = JsonDocument
                .Parse(File.ReadAllText(Path.Combine(attemptRoot, phase, "metrics.json"))).RootElement.Clone();
            predictions[phase] = JsonDocument
                .Parse(File.ReadAllText(Path.Combine(attemptRoot, phase, "predictions.json"))).RootElement.Clone();
        }

        object ProfileRow(string profile, string armA, string armB)
        {
            var a = metrics[armA];
            var b = metrics[armB];
            var allocA = a.GetProperty("train_allocated_bytes").GetInt64();
            var allocB = b.GetProperty("train_allocated_bytes").GetInt64();
            var msA = a.GetProperty("train_elapsed_ms").GetDouble();
            var msB = b.GetProperty("train_elapsed_ms").GetDouble();
            var shaA = a.GetProperty("trained_pairs_sha256").GetString();
            var shaB = b.GetProperty("trained_pairs_sha256").GetString();

            var qa = predictions[armA].GetProperty("queries");
            var qb = predictions[armB].GetProperty("queries");
            var disagreements = new List<object>();
            for (var i = 0; i < qa.GetArrayLength(); i++)
            {
                var pa = qa[i].GetProperty("predictedAfter").GetInt32();
                var pb = qb[i].GetProperty("predictedAfter").GetInt32();
                if (pa != pb)
                    disagreements.Add(new { index = i, a = pa, b = pb });
            }

            return new
            {
                profile,
                train_allocated_bytes = new { a = allocA, b = allocB, delta = allocB - allocA },
                train_elapsed_ms = new { a = msA, b = msB, delta = Math.Round(msB - msA, 4) },
                training_size = new
                {
                    a = a.GetProperty("training_size_after").GetInt32(),
                    b = b.GetProperty("training_size_after").GetInt32()
                },
                trained_pairs_sha256 = new { a = shaA, b = shaB, identical = shaA == shaB },
                next_compact_id_accuracy = new
                {
                    a_before = a.GetProperty("next_compact_id_accuracy_before").GetDouble(),
                    a_after = a.GetProperty("next_compact_id_accuracy_after").GetDouble(),
                    b_before = b.GetProperty("next_compact_id_accuracy_before").GetDouble(),
                    b_after = b.GetProperty("next_compact_id_accuracy_after").GetDouble()
                },
                input_ast_nodes = new
                {
                    a = a.GetProperty("input_ast_nodes").GetInt32(),
                    b = b.GetProperty("input_ast_nodes").GetInt32()
                },
                max_parent_child_count = new
                {
                    a = a.GetProperty("max_parent_child_count").GetInt32(),
                    b = b.GetProperty("max_parent_child_count").GetInt32()
                },
                prediction_disagreements = new { count = disagreements.Count, items = disagreements }
            };
        }

        var comparison = new
        {
            id = "AST-SIB-CACHE-01",
            narrow = ProfileRow("narrow", "nA", "nB"),
            wide = ProfileRow("wide", "wA", "wB")
        };

        WriteJson(Path.Combine(attemptRoot, "comparison.json"), comparison);
        Console.WriteLine(JsonSerializer.Serialize(comparison, JsonOptions));
        return 0;
    }
}
