using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SemanticCompiler;
using SemanticCompiler.Prediction;
using ScopedExpressionExperiment;

internal static class Program
{
    private static readonly UTF8Encoding Utf8 = new(false);
    private static string Arg(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Missing argument: " + name);
        return args[index + 1];
    }
    private static int Main(string[] args)
    {
        try
        {
            return args.FirstOrDefault() switch
            {
                "discover" => Discover(),
                "primary" => Primary(Arg(args, "--root"), Arg(args, "--repo"), Arg(args, "--build-inputs")),
                "verify" => Verify(Arg(args, "--input-root"), Arg(args, "--output-root")),
                "corrupt-copy" => CorruptCopy(Arg(args, "--input-root"), Arg(args, "--output-root")),
                _ => 64
            };
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 9;
        }
    }

    private static int Discover()
    {
        Console.WriteLine(JsonSerializer.Serialize(new { Experiment = Contract.Id, Required = Contract.RequiredChecks,
            Calibration = "full honest / one target bag corruption; same Scope predicate",
            Finalizer = "each required ID false/unknown/missing/duplicate; honest preserved",
            Runtime = "four native Train; thirty-two native Predict; no checkpoint" }, Contract.Json));
        return 0;
    }

    private static int Primary(string root, string repo, string buildInputs)
    {
        if (Directory.Exists(root)) throw new IOException("Primary output already exists: " + root);
        Directory.CreateDirectory(root);
        using (new FileStream(Path.Combine(root, "primary.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { }
        var raw = new RunEvidence();
        try
        {
            // The wrapper creates a new attempt. A second producer refuses even in that directory.
            var nativeSource = Path.Combine(repo, "12.SemanticCompiler", "Prediction", "MethodKnn.cs");
            var card = Path.Combine(repo, "docs", "plans", "replanning-possible-diffs", "experimets", "cards", Contract.Id + ".md");
            raw.SourceFileSha256 = Contract.Hash(File.ReadAllBytes(nativeSource));
            raw.CardSha256 = Contract.Hash(File.ReadAllBytes(card));
            raw.ExecutedAssemblySha256 = Contract.Hash(File.ReadAllBytes(typeof(Program).Assembly.Location));
            raw.NativeAssemblySha256 = Contract.Hash(File.ReadAllBytes(typeof(MethodKnnPredictor).Assembly.Location));
            foreach (var manifest in Directory.EnumerateFiles(buildInputs, "*.inputs.txt"))
                foreach (var line in File.ReadAllLines(manifest).Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    var split = line.LastIndexOf('|');
                    Require(split > 0, "COMPILE_MANIFEST_FORMAT");
                    var entry = new CompileInput(line[..split], line[(split + 1)..].ToLowerInvariant());
                    Require(File.Exists(entry.Path) && Contract.Hash(File.ReadAllBytes(entry.Path)) == entry.Sha256, "COMPILED_SOURCE_CHANGED:" + entry.Path);
                    if (!raw.CompileInputs.Contains(entry)) raw.CompileInputs.Add(entry);
                }
            Require(raw.CompileInputs.Any(x => Path.GetFullPath(x.Path).Equals(Path.GetFullPath(nativeSource), StringComparison.OrdinalIgnoreCase)
                && x.Sha256 == raw.SourceFileSha256), "NATIVE_COMPILE_SOURCE_BINDING");
            Require(raw.CompileInputs.Any(x => x.Path.EndsWith("ScopedExpressionSeam.cs", StringComparison.OrdinalIgnoreCase))
                && raw.CompileInputs.Any(x => x.Path.EndsWith("Program.cs", StringComparison.OrdinalIgnoreCase)), "HOST_COMPILE_SOURCE_BINDING");
            Contract.WriteNew(Path.Combine(root, "runtime-identity.json"), new
            {
                ProcessId = Environment.ProcessId, ProcessStartUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime(),
                Runtime = Environment.Version.ToString(), HostAssembly = typeof(Program).Assembly.Location,
                NativeAssembly = typeof(MethodKnnPredictor).Assembly.Location, SymbolIdentity = "syntactic owner + method identifier + exact source span; no semantic ISymbol claim",
                raw.SourceFileSha256, raw.CardSha256, raw.ExecutedAssemblySha256, raw.NativeAssemblySha256
            });
            // All six fixtures prove copied A fidelity before constructing any training state.
            for (short i = 0; i < Contract.Fixtures.Length; i++)
            {
                var f = Contract.Fixtures[i];
                var relative = $"inputs/preflight/{f.Id}.cs";
                WriteSource(root, relative, f.Source);
                var source = File.ReadAllText(Path.Combine(root, relative), Utf8);
                var native = Extract(raw, "native", source, i, $"preflight/{f.Id}");
                var a = Extract(raw, "A", source, i, $"preflight/{f.Id}");
                var b = Extract(raw, "B", source, i, $"preflight/{f.Id}");
                var nTrace = Trace(raw, native, f.Id, "A", i, root, relative);
                var aTrace = Trace(raw, a, f.Id, "A", i, root, relative);
                var bTrace = Trace(raw, b, f.Id, "B", i, root, relative);
                raw.Fidelity.Add(new(nTrace, aTrace, bTrace));
                Require(Verification.FidelityEqual(nTrace, aTrace), "COPY_A_NATIVE_FIDELITY");
                Require(nTrace.Methods.Length == bTrace.Methods.Length
                    && nTrace.Methods.Zip(bTrace.Methods).All(p => Verification.PackedEqual(p.First.Packed, p.Second.Packed)), "B_CHANGED_ORDINARY_METHODS");
                RequireScope(nTrace, f.Id, "A", i);
                RequireScope(aTrace, f.Id, "A", i);
                RequireScope(bTrace, f.Id, "B", i);
            }
            var honest = raw.Fidelity[0].CopiedB;
            var corrupt = Verification.Clone(honest);
            corrupt.Methods[1] = corrupt.Methods[1] with { TargetBag = ["Call"] };
            var honestFindings = Verification.Scope(honest, "T1", "B", 0);
            var corruptFindings = Verification.Scope(corrupt, "T1", "B", 0);
            raw.ScopeCalibration = new(honest, corrupt, honestFindings, corruptFindings,
                "SCOPE", "TARGET_KIND_MISMATCH", "T1/0/1/TargetBag");
            Require(honestFindings.Length == 0 && corruptFindings.Length == 1
                && corruptFindings[0].Reason == "TARGET_KIND_MISMATCH", "SCOPE_CONTROL_NOT_REACHED");
            Contract.WriteNew(Path.Combine(root, "preflight.json"), new { raw.Fidelity, raw.ScopeCalibration });

            var queries = new PackedMethod[4];
            for (var i = 0; i < 4; i++)
            {
                WriteSource(root, $"inputs/exam/E{i + 1}.cs", Contract.Exams[i]);
                var examSource = File.ReadAllText(Path.Combine(root, $"inputs/exam/E{i + 1}.cs"), Utf8);
                Require(examSource == Contract.Exams[i], "EXAM_SOURCE_BINDING");
                var result = Measure(raw, "extraction", $"exam/E{i + 1}", () => MethodExtractor.Extract(examSource));
                Require(result.IsSuccess && result.Value!.Count == 1, "EXAM_EXTRACTION");
                queries[i] = result.Value![0];
                Require(Contract.SetEqual(queries[i].KindBag.ToArray(), Contract.Fixtures[i].Methods[0].Ordinary), "CURRENT_QUERY_UNCHANGED");
                raw.Exams.Add(new($"E{i + 1}", $"inputs/exam/E{i + 1}.cs", Contract.Hash(examSource), examSource, Pack(queries[i])));
            }

            foreach (var armId in Contract.Arms)
            {
                var variant = armId[..1];
                var k = armId.EndsWith("k1", StringComparison.Ordinal) ? 1 : 5;
                var copies = k == 1 ? 1 : 3;
                var arm = new ArmEvidence { Id = armId, Variant = variant, K = k, InstanceId = Guid.NewGuid().ToString("D") };
                raw.Arms.Add(arm);
                var methods = new List<PackedMethod>();
                var scopes = new Dictionary<(short FileId, int IndexInFile), HashSet<string>>();
                for (short fileId = 0; fileId < 4 * copies; fileId++)
                {
                    var f = Contract.Fixtures[fileId / copies];
                    var relative = $"inputs/{armId}/{fileId:D2}-{f.Id}.cs";
                    WriteSource(root, relative, f.Source);
                    var source = File.ReadAllText(Path.Combine(root, relative), Utf8);
                    var material = Extract(raw, variant, source, fileId, armId + "/" + fileId);
                    var trace = Trace(raw, material, f.Id, variant, fileId, root, relative);
                    RequireScope(trace, f.Id, variant, fileId);
                    arm.Materials.Add(trace);
                    methods.AddRange(material.Methods);
                    foreach (var pair in material.TargetScopes) scopes.Add(pair.Key, pair.Value);
                }
                var training = new MethodScopeMaterial(methods, scopes);
                var predictor = new MethodKnnPredictor(k);
                arm.NativeBeforeTrainingPairs = predictor.TrainingPairs;
                arm.BeforePairs = Measure(raw, "observer", armId + "/cold-memory", () => Snapshot(predictor));
                Require(arm.BeforePairs.Length == 0 && arm.NativeBeforeTrainingPairs == 0, "FRESH_PREDICTOR_NOT_EMPTY");
                raw.Stage = "COLD_READOUT";
                ReadPanel(predictor, arm, queries, "cold");
                raw.Stage = "UPDATE_ISSUED";
                Contract.WriteNew(Path.Combine(root, armId + ".update-intent.json"), new
                {
                    Arm = armId, ProcessId = Environment.ProcessId, IntendedPairs = 4 * copies,
                    Utc = DateTimeOffset.UtcNow, State = "NEXT_OPERATION_NATIVE_TRAIN; completion unknown until arm/metrics receipt",
                    Note = "An intent is not evidence of a completed Train. Preserve this attempt and its original process on interruption."
                });
                var retainedBefore = GC.GetTotalMemory(true);
                // Counters are advanced at the native call boundary, even if that call fails.
                arm.TrainCalls++;
                arm.PairPresentations += 4 * copies;
                var trained = Measure(raw, "native_train", armId, () => predictor.TrainWithTargetScope(training));
                var retainedDelta = GC.GetTotalMemory(true) - retainedBefore;
                arm.ManagedRetainedEstimateBytes = retainedDelta > 0 ? retainedDelta : null;
                arm.TrainSucceeded = trained.IsSuccess;
                arm.TrainReturnedPairs = trained.IsSuccess ? trained.Value : null;
                arm.TrainError = trained.IsSuccess ? null : trained.ErrorCode + ": " + trained.ErrorMessage;
                Require(trained.IsSuccess && trained.Value == 4 * copies, "NATIVE_TRAIN_REJECTED_OR_WRONG_COUNT");
                arm.AfterPairs = Measure(raw, "observer", armId + "/trained-memory", () => Snapshot(predictor));
                arm.NativeAfterTrainingPairs = predictor.TrainingPairs;
                Require(arm.AfterPairs.Length == 4 * copies && arm.NativeAfterTrainingPairs == 4 * copies, "ACTUAL_PAIR_COUNT");
                for (var i = 0; i < arm.AfterPairs.Length; i++)
                {
                    var m = arm.Materials[i].Methods;
                    Require(Verification.PackedEqual(arm.AfterPairs[i].Current, m[0].Packed)
                        && Verification.PackedEqual(arm.AfterPairs[i].Next, m[1].Packed with { KindBag = m[1].TargetBag }), "ACTUAL_NEXT_BINDING");
                }
                raw.Stage = "POST_TRAIN_READOUT";
                ReadPanel(predictor, arm, queries, "post");
                GC.KeepAlive(predictor);
                Contract.WriteNew(Path.Combine(root, armId + ".json"), arm);
            }
            Require(Contract.Hash(File.ReadAllBytes(nativeSource)) == raw.SourceFileSha256
                && Contract.Hash(File.ReadAllBytes(card)) == raw.CardSha256, "SOURCE_CHANGED_DURING_PRIMARY");
            Require(raw.CompileInputs.All(x => Contract.Hash(File.ReadAllBytes(x.Path)) == x.Sha256), "COMPILED_INPUTS_CHANGED_DURING_PRIMARY");
            raw.Stage = "READOUT_COMPLETE";
            raw.FinishedUtc = DateTimeOffset.UtcNow;
            Contract.WriteNew(Path.Combine(root, "metrics.json"), raw);
            return 0;
        }
        catch (Exception error)
        {
            raw.Errors.Add(error.ToString());
            raw.FinishedUtc = DateTimeOffset.UtcNow;
            Contract.WriteNew(Path.Combine(root, "partial-metrics.json"), raw);
            Console.Error.WriteLine(error);
            return 9;
        }
    }

    private static void WriteSource(string root, string relative, string text)
    {
        var path = Path.Combine(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        stream.Write(Utf8.GetBytes(text));
    }
    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
    private static void RequireScope(MaterialEvidence material, string fixtureId, string variant, short fileId)
    {
        var findings = Verification.Scope(material, fixtureId, variant, fileId);
        Require(findings.Length == 0, JsonSerializer.Serialize(findings, Contract.Json));
    }
    private static MethodScopeMaterial Extract(RunEvidence raw, string variant, string source, short fileId, string identity)
    {
        var result = Measure(raw, "extraction", variant + "/" + identity, () => variant switch
        {
            "native" => MethodExtractor.ExtractWithTargetScope(source, fileId),
            "A" => BaselineMethodExtractor.ExtractWithTargetScope(source, fileId),
            "B" => ScopedExpressionMethodExtractor.ExtractWithTargetScope(source, fileId),
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        });
        Require(result.IsSuccess, result.ErrorCode + ": " + result.ErrorMessage);
        return result.Value!;
    }
    private static MaterialEvidence Trace(RunEvidence raw, MethodScopeMaterial material, string fixtureId,
        string variant, short fileId, string root, string relative) => Measure(raw, "observer", variant + "/" + relative, () =>
    {
        var bytes = File.ReadAllBytes(Path.Combine(root, relative));
        var source = Utf8.GetString(bytes);
        var nodes = CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToArray();
        var methods = nodes.Select((node, index) =>
        {
            SyntaxNode? payload = (SyntaxNode?)node.Body ?? node.ExpressionBody?.Expression;
            var owner = node.Ancestors().OfType<TypeDeclarationSyntax>().First().Identifier.ValueText;
            var boundaries = payload?.DescendantNodesAndSelf().Where(x => x is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
                .Select(x => source.Substring(x.SpanStart, x.Span.Length)).ToArray() ?? [];
            return new MethodEvidence(Pack(material.Methods[index]), material.TargetScopes[(fileId, index)].Order(StringComparer.Ordinal).ToArray(),
                owner + "." + node.Identifier.ValueText, owner, node.SpanStart, node.Span.Length,
                node.Body is not null ? "block" : node.ExpressionBody is not null ? "expression" : "none",
                payload?.SpanStart ?? -1, payload?.Span.Length ?? 0, payload?.ToString() ?? "", payload?.Kind().ToString() ?? "none", boundaries);
        }).ToArray();
        return new MaterialEvidence(fixtureId, variant, fileId, relative, Contract.Hash(bytes), source, material.ProjectionVersion, methods,
            material.TargetScopes.Keys.Select(x => $"{x.FileId}:{x.IndexInFile}").Order(StringComparer.Ordinal).ToArray());
    });
    private static PackedEvidence Pack(PackedMethod method) => new(method.PackedString,
        method.KindBag.Order(StringComparer.Ordinal).ToArray(), method.FileId, method.IndexInFile);
    private static PairEvidence[] Snapshot(MethodKnnPredictor predictor)
    {
        var field = typeof(MethodKnnPredictor).GetField("_pairs", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException("Native _pairs is unavailable; no invented snapshot.");
        var pairs = (IEnumerable<(PackedMethod Current, PackedMethod Next)>)field.GetValue(predictor)!;
        return pairs.Select(x => new PairEvidence(Pack(x.Current), Pack(x.Next))).ToArray();
    }
    private static void ReadPanel(MethodKnnPredictor predictor, ArmEvidence arm, PackedMethod[] queries, string phase)
    {
        for (var i = 0; i < queries.Length; i++)
        {
            arm.PredictCalls++;
            var start = Stopwatch.GetTimestamp();
            var output = predictor.Predict(queries[i]);
            var wall = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            arm.Answers.Add(new($"E{i + 1}", phase, output, Pack(queries[i]), wall > 0 ? wall : null));
        }
    }
    private static T Measure<T>(RunEvidence raw, string operation, string identity, Func<T> action)
    {
        using var process = Process.GetCurrentProcess();
        var beforeManaged = GC.GetTotalMemory(false);
        var beforeCpu = process.TotalProcessorTime.TotalMilliseconds;
        var beforeAllocated = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        var value = action();
        var wall = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - beforeAllocated;
        process.Refresh();
        var cpu = process.TotalProcessorTime.TotalMilliseconds - beforeCpu;
        raw.Resources.Add(new(operation, identity, wall > 0 ? wall : null, cpu > 0 ? cpu : null, allocated,
            beforeManaged, GC.GetTotalMemory(false), process.PeakWorkingSet64));
        return value;
    }

    private static int Verify(string inputRoot, string outputRoot)
    {
        AssertSeparateRoots(inputRoot, outputRoot);
        CreateNewDirectory(outputRoot);
        var before = FileInventory(inputRoot);
        try
        {
            var raw = Contract.Read<RunEvidence>(Path.Combine(inputRoot, "metrics.json"));
            var checks = Verification.Evaluate(raw, inputRoot);
            var verdict = Verification.Finalize(checks);
            FinalizerControl[] finalizerControls = verdict.ExitCode == 0 ? Verification.FinalizerControls(checks) : [];
            CounterfactualControl[] counterfactualControls = verdict.ExitCode == 0 ? Verification.CounterfactualControls(raw, inputRoot) : [];
            SchemaControl[] schemaControls = verdict.ExitCode == 0 ? Verification.SchemaControls(raw) : [];
            bool? calibration = verdict.ExitCode == 0 ? finalizerControls.All(x => x.ExpectedExit == x.ObservedExit)
                && counterfactualControls.All(x => x.ExpectedExit == x.ObservedExit
                    && (x.ExpectedLearningControls == "ANY" || x.ExpectedLearningControls == x.ObservedLearningControls))
                && schemaControls.All(x => x.ExpectedAccepted == x.ObservedAccepted && x.ExpectedStage == x.ObservedStage) : null;
            var unchanged = before.SequenceEqual(FileInventory(inputRoot));
            var exit = verdict.ExitCode != 0 ? verdict.ExitCode : calibration == true && unchanged ? 0 : 9;
            Contract.WriteNew(Path.Combine(outputRoot, "validation.json"), new { verdict, FinalizerCalibration = calibration,
                FinalizerControls = finalizerControls, CounterfactualControls = counterfactualControls,
                SchemaControls = schemaControls,
                InputUnchanged = unchanged, InputFiles = before, ExitCode = exit,
                InputRoot = Path.GetFullPath(inputRoot), VerificationOutputRoot = Path.GetFullPath(outputRoot),
                VerifierAssemblySha256 = Contract.Hash(File.ReadAllBytes(typeof(Program).Assembly.Location)) });
            File.WriteAllText(Path.Combine(outputRoot, "report.md"), Report(raw, verdict, calibration, unchanged), Utf8);
            Console.WriteLine($"Procedure={verdict.Procedure}; verifier exit={exit}");
            return exit;
        }
        catch (Exception error)
        {
            Contract.WriteNew(Path.Combine(outputRoot, "verification-error.json"), new { Error = error.ToString(), ExitCode = 9, InputFiles = before,
                InputUnchanged = before.SequenceEqual(FileInventory(inputRoot)) });
            Console.Error.WriteLine(error);
            return 9;
        }
    }
    private static string Report(RunEvidence raw, Verdict verdict, bool? calibration, bool unchanged)
    {
        var report = new StringBuilder("# Проверка собственных стрелочных целей метода\n\n");
        report.AppendLine($"Целостность процедуры: {verdict.Procedure}. Блочные учебные контроли: {verdict.LearningControls}. Проверка общего итога: {calibration?.ToString() ?? "не достигнута"}. Исходные данные неизменны: {unchanged}.\n");
        report.AppendLine("KNN запоминает пары соседних методов. Вариант B читает собственное выражение целевого метода; вариант A сохраняет штатное поведение. Например, `=> await R()` должен передать признак ожидания в настоящую обученную цель. Вложенная lambda не считается выполненным телом владельца.\n");
        report.AppendLine("| Панель | До / 4 | После / 4 | Приобретены | Потеряны | E2/E4 после |\n|---|---:|---:|---|---|---:|");
        foreach (var arm in raw.Arms)
        {
            bool Correct(string phase, int i) => arm.Answers.SingleOrDefault(x => x.Phase == phase && x.Id == $"E{i + 1}")?.Value == Contract.Gold[i];
            var before = Enumerable.Range(0, 4).Count(i => Correct("cold", i));
            var after = Enumerable.Range(0, 4).Count(i => Correct("post", i));
            var gained = Enumerable.Range(0, 4).Where(i => !Correct("cold", i) && Correct("post", i)).Select(i => $"E{i + 1}");
            var lost = Enumerable.Range(0, 4).Where(i => Correct("cold", i) && !Correct("post", i)).Select(i => $"E{i + 1}");
            report.AppendLine($"| {arm.Id} | {before} | {after} | {string.Join(',', gained)} | {string.Join(',', lost)} | {new[] { 1, 3 }.Count(i => Correct("post", i))}/2 |");
        }
        foreach (var k in new[] { 1, 5 })
        {
            var a = raw.Arms.SingleOrDefault(x => x.Id == $"A-k{k}");
            var b = raw.Arms.SingleOrDefault(x => x.Id == $"B-k{k}");
            if (a is null || b is null) continue;
            int Score(ArmEvidence arm) => Enumerable.Range(0, 4).Count(i => arm.Answers.SingleOrDefault(x => x.Phase == "post" && x.Id == $"E{i + 1}")?.Value == Contract.Gold[i]);
            var delta = Score(b) - Score(a);
            report.AppendLine($"\nПри k={k} добавочная разница B−A: {delta}/4 ({delta * 25} процентных пунктов). Научный исход: {(delta > 0 ? "локальный выигрыш точности" : delta < 0 ? "локальное ухудшение точности" : "нулевая добавочная разница")}. Это не условие exit0.");
        }
        report.AppendLine("\n| Панель / запрос | Независимый gold | До → после | Приобретение / потеря | Связанный учебный источник цели |\n|---|---|---|---|---|");
        foreach (var arm in raw.Arms)
            for (var i = 0; i < 4; i++)
            {
                var before = arm.Answers.SingleOrDefault(x => x.Phase == "cold" && x.Id == $"E{i + 1}")?.Value;
                var after = arm.Answers.SingleOrDefault(x => x.Phase == "post" && x.Id == $"E{i + 1}")?.Value;
                var change = before == Contract.Gold[i] ? after == Contract.Gold[i] ? "сохранён" : "потерян" : after == Contract.Gold[i] ? "приобретён" : "не приобретён";
                var files = arm.Materials.Where(x => x.FixtureId == $"T{i + 1}").Select(x => x.FileId);
                report.AppendLine($"| {arm.Id}/E{i + 1} | {Contract.Gold[i]} | {before ?? "MISSING"} → {after ?? "MISSING"} | {change} | T{i + 1}; fileId={string.Join(',', files)}, target index=1 |");
            }
        report.AppendLine($"\nФактически вызвано: Train {raw.Arms.Sum(x => x.TrainCalls)}, предъявлений пар {raw.Arms.Sum(x => x.PairPresentations)}, Predict {raw.Arms.Sum(x => x.PredictCalls)}. Пустая память и результат после обучения относятся к одному объекту каждой панели.\n");
        report.AppendLine("Простое правило всегда отвечать Async даёт 2/4 на этом gold. Холодный fallback Mixed случайно совпадает с gold в 1/4; это не приобретённый навык. Признаки экзамена повторяют Current: измеряется усвоение назначенных пар, обобщение не измерено. В k5 три копии каждой из четырёх семей — кратность голосования, не независимые успехи. Столбец «Связанный учебный источник цели» связывает материал и actual pair; выбранный native neighbor trace не открыт. Save/Load API отсутствует; снимок `_pairs` является наблюдением, а не checkpoint.\n");
        report.AppendLine("Ресурсы ниже разрешения записаны UNKNOWN/null. Однократные окна могут включать JIT. Отдельного прогрева нет; обязательные preflight extractions уже выполнялись до учебных панелей, поэтому extraction не полностью холодный. Порядок фиксирован: A-k1, B-k1, A-k5, B-k5. CPU — процессное окно, allocations — точный счётчик текущего потока, peak — накопленный максимум процесса. Наблюдение источника и памяти измерено отдельно; запись файлов входит только во внешний runtime. Retained — оценка managed heap после GC, включает запись измерения Train, исключает поздний reflection-снимок; это не размер обученной таблицы.\n");
        static double? SumKnown(IEnumerable<double?> values)
        {
            var array = values.ToArray();
            return array.Length == 0 || array.Any(x => x is null) ? null : array.Sum(x => x!.Value);
        }
        static string Number(double? value) => value?.ToString("R", System.Globalization.CultureInfo.InvariantCulture) ?? "UNKNOWN";
        var resources = raw.Arms.Select(arm => new
        {
            arm.Id, Extraction = SumKnown(raw.Resources.Where(x => x.Operation == "extraction" && x.Identity.StartsWith(arm.Variant + "/" + arm.Id + "/", StringComparison.Ordinal)).Select(x => x.WallMs)),
            Train = raw.Resources.SingleOrDefault(x => x.Operation == "native_train" && x.Identity == arm.Id),
            Cold = SumKnown(arm.Answers.Where(x => x.Phase == "cold").Select(x => x.WallMs)),
            Post = SumKnown(arm.Answers.Where(x => x.Phase == "post").Select(x => x.WallMs)), arm.ManagedRetainedEstimateBytes
        }).ToArray();
        report.AppendLine("| Панель | Extraction wall ms | Train wall ms | Train CPU ms | Train allocations bytes | Cold Predict wall ms | Post Predict wall ms | Retained estimate bytes |\n|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var resource in resources)
            report.AppendLine($"| {resource.Id} | {Number(resource.Extraction)} | {Number(resource.Train?.WallMs)} | {Number(resource.Train?.CpuMs)} | {resource.Train?.AllocatedBytes.ToString() ?? "UNKNOWN"} | {Number(resource.Cold)} | {Number(resource.Post)} | {resource.ManagedRetainedEstimateBytes?.ToString() ?? "UNKNOWN"} |");
        static string Change(double? a, double? b) => a is null || b is null || a <= 0 ? "UNKNOWN" : Number((b - a) / a * 100) + "%";
        foreach (var k in new[] { 1, 5 })
        {
            var a = resources.SingleOrDefault(x => x.Id == $"A-k{k}");
            var b = resources.SingleOrDefault(x => x.Id == $"B-k{k}");
            if (a is null || b is null) continue;
            report.AppendLine($"\nИзменение затрат B/A, k={k} (минус означает меньше затрат): extraction {Change(a.Extraction, b.Extraction)}; Train wall {Change(a.Train?.WallMs, b.Train?.WallMs)}; Train CPU {Change(a.Train?.CpuMs, b.Train?.CpuMs)}; Train allocations {Change(a.Train?.AllocatedBytes, b.Train?.AllocatedBytes)}; cold Predict {Change(a.Cold, b.Cold)}; post Predict {Change(a.Post, b.Post)}. Из-за одного окна это наблюдение, а не доказанная стабильная экономия.");
        }
        report.AppendLine($"\nНаблюдатель: {raw.Resources.Count(x => x.Operation == "observer")} отдельных окон, wall={Number(SumKnown(raw.Resources.Where(x => x.Operation == "observer").Select(x => x.WallMs)))} ms. Peak working set процесса: {raw.Resources.Select(x => x.PeakWorkingSetBytes).DefaultIfEmpty(null).Max()?.ToString() ?? "UNKNOWN"} bytes. Полные окна extraction и observer сохранены в metrics.json; их стоимость не скрыта внутри Train.");
        report.AppendLine("\nДопуск переноса: HOLD до независимой оценки пользы и регрессий с учётом ограниченной точности однократных измерений. Продуктовый исходник не изменён. Build/дальнейшая внешняя приёмка описываются отдельной распиской оболочки.\n");
        foreach (var check in verdict.Checks.Where(x => x.Passed != true)) report.AppendLine($"Не пройдено: {check.Id}: {check.Observed}.");
        return report.ToString();
    }
    private static int CorruptCopy(string inputRoot, string outputRoot)
    {
        AssertSeparateRoots(inputRoot, outputRoot);
        CreateNewDirectory(outputRoot);
        var before = FileInventory(inputRoot);
        foreach (var source in Directory.EnumerateFiles(inputRoot, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(outputRoot, Path.GetRelativePath(inputRoot, source));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination, false);
        }
        var path = Path.Combine(outputRoot, "metrics.json");
        var raw = Contract.Read<RunEvidence>(path);
        var arm = raw.Arms.Single(x => x.Id == "B-k1");
        var old = arm.Materials[0].Methods[1];
        arm.Materials[0].Methods[1] = old with { TargetBag = ["Call"] };
        // Only the newly created test copy is changed. Its source hashes/counts/IDs stay valid.
        File.WriteAllText(path, JsonSerializer.Serialize(raw, Contract.Json), Utf8);
        Contract.WriteNew(Path.Combine(outputRoot, "corruption-receipt.json"), new { Field = "Arms[B-k1].Materials[0].Methods[1].TargetBag",
            Before = old.TargetBag, After = new[] { "Call" }, ExpectedStage = "SCOPE", ExpectedReason = "TARGET_KIND_MISMATCH",
            ExpectedVerifierExit = 9, TransportSha256 = Contract.Hash(File.ReadAllBytes(path)), InputUnchanged = before.SequenceEqual(FileInventory(inputRoot)) });
        return before.SequenceEqual(FileInventory(inputRoot)) ? 0 : 9;
    }
    private static string[] FileInventory(string root) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).Select(x => JsonSerializer.Serialize(new { Path = Path.GetRelativePath(root, x), Sha256 = Contract.Hash(File.ReadAllBytes(x)) })).ToArray();
    private static void AssertSeparateRoots(string inputRoot, string outputRoot)
    {
        var input = Path.GetFullPath(inputRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var output = Path.GetFullPath(outputRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        Require(!input.StartsWith(output, StringComparison.OrdinalIgnoreCase) && !output.StartsWith(input, StringComparison.OrdinalIgnoreCase), "INPUT_OUTPUT_ROOTS_OVERLAP");
    }
    private static void CreateNewDirectory(string root)
    {
        if (Directory.Exists(root)) throw new IOException($"Output already exists: {root}");
        Directory.CreateDirectory(root);
    }
}
