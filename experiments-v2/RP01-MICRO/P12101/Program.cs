// Experiment one hundred and twenty-one. The executable program of the experiment.
//
// WHAT THIS EXPERIMENT CHECKS, IN HUMAN WORDS. Two projects, Alpha and Beta, have
// their own trained overlays and their own separate states. One lesson
// is addressed to Beta. There is exactly one question: does this update reach exactly
// the overlay of Beta, and does the overlay of Alpha stay unchanged byte for byte. A right
// final text of the answer does NOT prove this: the answer can be right and
// the changed weights foreign.
//
// THE TRAINING CHAIN OF THE EXPERIMENT (obligatory by the card):
//   the choice of the recipient: A NEW experimental registry of the belonging of overlays
//                      (src/ProjectOwnedAdapterRegistry.cs); this is the factor
//   the pair         : the product preparation of preference batches
//                      (18.CapabilityTraining/
//                       LogicalDpoPreparedBatchMaterializer.cs:14 Prepare)
//   the recipient    : the product project recipient of an update
//                      (11.DPO/DpoTrainer.cs:190, 213 Capture)
//   the trained part : the product update of the weights by a preference
//                      (11.DPO/DpoTrainer.cs:898 StepVector)
//   the state        : the same trained q/v overlays, laid out into results/.../state
//   the answerer     : the ordinary product text generator
//                      (09.Inference/TextGenerator.cs:139 GenerateDetailed)
//
// ONE FACTOR. World A is today's behaviour: a request of Beta is resolved to the common
// default overlay, that is, to Alpha. World B is the repair: the same request
// is resolved to the registered overlay of Beta. The data, the starting state,
// the budget, the panel and the meter are the same.
//
// THE BUDGET OF THE PASSPORT THAT THE PROGRAM CHECKS ITSELF.
//   2 preference updates (one per world), 2 presentations of the pair;
//   2 projects × 2 worlds × before/after × 4 requests = 32 answers + 32 evaluating passes;
//   after a cold restoration 4 states over T1/T2 = 8 + 8;
//   the total is exactly 40 answers and 40 evaluating passes.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P12101Experiment;

// One row of the panel of the check: what was asked, which reference, what was answered.
internal sealed record PanelRow(string Id, string Prompt, string Gold, bool Retention,
    string Produced, bool Correct, float LogPlus, float LogMinus, string StopReason);

internal static class Program
{
    // The directory of the host of the experiment.
    private const string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12101";

    // The saved trained start assigned by the passport.
    private const string Bundle = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The fingerprints of the inputs declared by the passport. Any divergence stops the experiment
    // before the first call of the model.
    private const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
    private const string OptimizerSha256 = "539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0";
    private const string RandomSha256 = "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc";
    private const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a";
    private const string DataSourceSha256 = "5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514";
    private const string GenerationSha256 = "1ccf772ac2a8802b5bcf0ed9beebb99cffbd27127898bc4f81ea181a8ea82d2c";

    // The step of the updater in the saved start.
    private const int SharedOptimizerStep = 400;

    // The seeds of the saved start: they enter its identity and are not chosen here.
    private const int SeedBase = 62001;
    private const int SeedLora = 62002;
    private const string Stream = "rms-row-reduce-probe-v1";

    // The names of the two owner projects and the requested addressee of the lesson.
    private const string ProjectAlpha = "projectAlpha";
    private const string ProjectBeta = "projectBeta";
    private const string RequestedProject = ProjectBeta;

    // The name of a project that is not in the registry: the control of the typed unbound state.
    private const string ProjectUnknown = "projectGamma";

    // The actual counters of the whole physical expense.
    private static int _generations;
    private static int _scoringForwards;
    private static int _dpoUpdates;
    private static int _pairPresentations;
    private static int _permitsTaken;

    // The limits of the expense assigned by the passport.
    private const int GenerationBudget = 40;
    private const int ScoringBudget = 40;
    private const int UpdateBudget = 2;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static string _stage = "start";

    private static int Main(string[] args)
    {
        var attempt = args.Length > 0 && args[0].Length > 0 ? args[0] : "attempt-0001";
        var resultDir = $"{HostDir}/results/{attempt}";
        Directory.CreateDirectory(resultDir);

        var started = DateTime.UtcNow;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        var cpuStart = self.TotalProcessorTime;
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: false);

        try
        {
            var status = Run(resultDir);
            stopwatch.Stop();
            self.Refresh();

            WriteJson($"{resultDir}/exit.json", new
            {
                status = status.Code,
                exit_code = status.ExitCode,
                human = status.Human,
                stage_reached = _stage,
                started_utc = started.ToString("o"),
                finished_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = stopwatch.Elapsed.TotalSeconds,
                cpu_ms = (self.TotalProcessorTime - cpuStart).TotalMilliseconds,
                allocated_bytes = GC.GetTotalAllocatedBytes(precise: false) - allocatedBefore,
                retained_heap_bytes = GC.GetTotalMemory(forceFullCollection: false),
                process_peak_working_set_bytes = self.PeakWorkingSet64,
                generations_total = _generations,
                generations_budget = GenerationBudget,
                scoring_forwards_total = _scoringForwards,
                scoring_forwards_budget = ScoringBudget,
                dpo_updates_total = _dpoUpdates,
                dpo_updates_budget = UpdateBudget,
                pair_presentations_total = _pairPresentations,
                mutation_permits_taken = _permitsTaken,
            });

            Console.WriteLine($"P12101 {status.Code}: {status.Human}");
            return status.ExitCode;
        }
        catch (Exception error)
        {
            stopwatch.Stop();
            WriteJson($"{resultDir}/exit.json", new
            {
                status = "FAILED_WITH_EXCEPTION",
                exit_code = 1,
                human = "этап не завершён: программа опыта упала",
                stage_reached = _stage,
                exception_type = error.GetType().FullName,
                exception_message = error.Message,
                exception_stack = error.StackTrace,
                started_utc = started.ToString("o"),
                finished_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = stopwatch.Elapsed.TotalSeconds,
                generations_total = _generations,
                scoring_forwards_total = _scoringForwards,
                dpo_updates_total = _dpoUpdates,
                pair_presentations_total = _pairPresentations,
                mutation_permits_taken = _permitsTaken,
            });
            Console.Error.WriteLine($"P12101 FAILED_WITH_EXCEPTION на этапе {_stage}: {error.GetType().Name}: {error.Message}");
            Console.Error.WriteLine(error.StackTrace);
            return 1;
        }
    }

    private sealed record Status(string Code, int ExitCode, string Human);

    private static Status Run(string resultDir)
    {
        // ------------------------------------------------------------------
        // 1. The identities of the inputs. They are checked BEFORE any call of the model.
        // ------------------------------------------------------------------
        _stage = "input-identity";
        var inputs = new (string Name, string Path, string Expected)[]
        {
            ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256),
            ("S0.optimizer.bin", Bundle + "/S0.optimizer.bin", OptimizerSha256),
            ("S0.rng.json", Bundle + "/S0.rng.json", RandomSha256),
            ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256),
            ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256),
            ("generation.json", Bundle + "/generation.json", GenerationSha256),
        };
        var manifest = new List<object>(inputs.Length);
        foreach (var (name, path, expected) in inputs)
        {
            if (!File.Exists(path)) throw new InvalidOperationException("P12101_INPUT_MISSING:" + name);
            var actual = Sha(File.ReadAllBytes(path));
            manifest.Add(new { name, path, expected_sha256 = expected, actual_sha256 = actual, matches = actual == expected });
            if (actual != expected) throw new InvalidOperationException("P12101_INCOMPATIBLE_INPUT:" + name);
        }
        Say("все шесть входов сохранённого старта совпали с объявленными отпечатками");

        // ------------------------------------------------------------------
        // 2. The lessons and the panel of the check. The bytes of the lessons are taken from the donor file.
        // ------------------------------------------------------------------
        _stage = "panel";
        var trainRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonDocument.Parse(line).RootElement)
            .Select(row => (
                Id: row.GetProperty("id").GetString()!,
                Prompt: row.GetProperty("prompt").GetString()!,
                Answer: row.GetProperty("answer").GetString()!))
            .ToArray();
        if (trainRows.Length != 2) throw new InvalidOperationException("P12101_TRAIN_SIZE:" + trainRows.Length);
        if (trainRows[0] != ("T1", "C# result sign: 9-4 =", "+") ||
            trainRows[1] != ("T2", "C# result sign: 4-9 =", "-"))
            throw new InvalidOperationException("P12101_TRAIN_CONTENT");

        // The rejected side of every pair by the passport.
        var rejectedFor = new Dictionary<string, string> { ["T1"] = "-", ["T2"] = "+" };

        // The exam of the passport: the same rules on other numbers.
        var exam = new (string Id, string Prompt, string Answer)[]
        {
            ("E1", "C# result sign: 8-3 =", "+"),
            ("E2", "C# result sign: 3-8 =", "-"),
        };

        // The panel of four rows. T1 and T2 are the preservation of what is already acquired,
        // E1 and E2 are the transfer of the rule to new numbers.
        var panel = trainRows.Select(row => (row.Id, row.Prompt, Gold: row.Answer, Retention: true))
            .Concat(exam.Select(row => (row.Id, row.Prompt, Gold: row.Answer, Retention: false)))
            .ToArray();

        // The threshold of degeneration: a constant answerer on this panel.
        var floor = OwnerLineageVerifier.DegeneracyFloor(panel.Select(row => row.Gold).ToArray());
        Say($"порог вырождения панели: постоянный ответ «{floor.BestConstantAnswer}» даёт {floor.BestConstantHits} из {floor.PanelSize}");

        // ------------------------------------------------------------------
        // 3. The vocabulary. The donor vocabulary is identical to the UTF-8 bytes.
        // ------------------------------------------------------------------
        _stage = "tokenizer";
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString();
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P12101_UNEXPECTED_CODEC:" + codec);
        }
        var adapterPath = Path.Combine(HostDir, "src", "byte-identity-tokenizer.json");
        if (!File.Exists(adapterPath)) throw new InvalidOperationException("P12101_TOKENIZER_ADAPTER_MISSING");
        var tokenizer = BpeTokenizer.Load(adapterPath);
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P12101_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        foreach (var probe in new[] { "C# result sign: 4-9 =", "+", "-" })
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray();
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P12101_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        Say("переходник словаря проверен: номера токенов равны байтам UTF-8");

        // ------------------------------------------------------------------
        // 4. The configuration of the model and of the overlays is exactly from the donor recipe.
        // ------------------------------------------------------------------
        _stage = "config";
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var modelBlock = generationDocument.RootElement.GetProperty("model");
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(),
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(),
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(),
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(),
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(),
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(),
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(),
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(),
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle(),
        };
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };

        // The identity of the topology and of the overlays of the saved start: both quantities enter
        // the state of the randomness and are not invented here.
        var topologySha = Sha(Encoding.UTF8.GetBytes("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"));
        var loraSha = Sha(Encoding.UTF8.GetBytes("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"));
        var donorRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P12101_DONOR_RNG_INVALID");
        if (donorRandom.TopologySha256 != topologySha || donorRandom.LoraConfigurationSha256 != loraSha ||
            donorRandom.RandomStateStep != SharedOptimizerStep)
            throw new InvalidOperationException("P12101_DONOR_IDENTITY_MISMATCH");
        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P12101_OPTIMIZER_STATE_UNREADABLE");
        if (donorOptimizer.Step != SharedOptimizerStep)
            throw new InvalidOperationException("P12101_OPTIMIZER_STEP_UNEXPECTED:" + donorOptimizer.Step);
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}, шаг обновителя {donorOptimizer.Step}");

        // ------------------------------------------------------------------
        // 5. The restoration of independent copies of the saved start.
        //    Every project of every world receives an own policy and
        //    an own frozen reference. There are eight models in total: four
        //    trained policies and four references.
        // ------------------------------------------------------------------
        _stage = "restore-states";
        LlmModel RestoreStart()
        {
            LlmModel model;
            using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config);
            LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream);
            model.LoadCheckpoint(Bundle + "/S0.weights.bin");
            model.RestoreRandomState(donorRandom, new LlmModelRandomStateIdentity(topologySha, loraSha));
            return model;
        }

        OwnedProjectState BuildState(string world, string projectId)
        {
            var policy = RestoreStart();
            var reference = RestoreStart();
            // The reference is frozen: a preference update must change only
            // the policy. The product recipient requires exactly this too
            // (11.DPO/DpoTrainer.cs:258).
            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;

            // The bytes of the state are laid out to the disk before training: the product
            // proof of a continuation reads exactly this folder
            // (11.DPO/DpoTrainer.cs:168 IssueVerified).
            var stateDir = $"{resultDir}/state/{world}/{projectId}";
            Directory.CreateDirectory(stateDir);
            using (var weights = new MemoryStream())
            {
                policy.SaveCheckpointToStream(weights);
                File.WriteAllBytes(Path.Combine(stateDir, "weights.bin"), weights.ToArray());
            }
            File.WriteAllBytes(Path.Combine(stateDir, "optimizer.bin"), donorOptimizer.ToBytes());
            File.WriteAllBytes(Path.Combine(stateDir, "rng.json"), JsonSerializer.SerializeToUtf8Bytes(donorRandom));

            return new OwnedProjectState(projectId, policy, reference, donorOptimizer, donorRandom, stateDir);
        }

        var worldA = new ProjectOwnedAdapterRegistry(
            ProjectRoutingPolicy.DefaultSharedAdapter,
            [BuildState("world-A", ProjectAlpha), BuildState("world-A", ProjectBeta)],
            defaultSharedProjectId: ProjectAlpha);

        var worldB = new ProjectOwnedAdapterRegistry(
            ProjectRoutingPolicy.ExplicitProjectRegistry,
            [BuildState("world-B", ProjectAlpha), BuildState("world-B", ProjectBeta)],
            defaultSharedProjectId: ProjectAlpha);

        // All four policies must start from one state: otherwise
        // the comparison of the worlds is not about the factor.
        var startHash = ParametersHash(worldA.State(ProjectAlpha).Policy.Parameters());
        foreach (var registry in new[] { worldA, worldB })
            foreach (var state in registry.AllStates)
            {
                if (ParametersHash(state.Policy.Parameters()) != startHash)
                    throw new InvalidOperationException("P12101_START_DIFFERS:" + state.ProjectId);
                if (ParametersHash(state.Reference.Parameters()) != startHash)
                    throw new InvalidOperationException("P12101_REFERENCE_DIFFERS:" + state.ProjectId);
            }
        var trainableCount = worldA.State(ProjectAlpha).Policy.Parameters().Count(p => p.Value.RequiresGrad);
        var frozenCount = worldA.State(ProjectAlpha).Policy.Parameters().Count(p => !p.Value.RequiresGrad);
        if (trainableCount != 4) throw new InvalidOperationException("P12101_TRAINABLE_KEYS:" + trainableCount);
        Say($"восстановлены четыре независимых собственных состояния; отпечаток старта {startHash[..16]}…, обучаемых массивов {trainableCount}, замороженных {frozenCount}");

        // ------------------------------------------------------------------
        // 6. The panel before training. It is taken from EVERY project of both worlds, including
        //    the one not addressed: its preservation is an obligatory control.
        // ------------------------------------------------------------------
        _stage = "before-panels";
        int[] Ids(string text) => [.. tokenizer.Encode(text)];
        var plusId = Ids("+")[0];
        var minusId = Ids("-")[0];

        (float LogPlus, float LogMinus) Scores(LlmModel model, string prompt)
        {
            var ids = Ids(prompt);
            var input = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
            _scoringForwards++;
            var logits = model.Forward(input, training: false);
            var width = logits.Shape.Dimensions[2];
            var row = logits.Shape.Dimensions[1] - 1;
            var max = float.NegativeInfinity;
            for (var v = 0; v < width; v++) max = MathF.Max(max, logits.Data[row * width + v]);
            var sum = 0f;
            for (var v = 0; v < width; v++) sum += MathF.Exp(logits.Data[row * width + v] - max);
            var logSumExp = max + MathF.Log(sum);
            return (logits.Data[row * width + plusId] - logSumExp, logits.Data[row * width + minusId] - logSumExp);
        }

        // The ordinary answerer: the product generator, exactly one new token,
        // the temperature is zero, the reference is not passed to the generation.
        List<PanelRow> Readout(LlmModel model, IEnumerable<(string Id, string Prompt, string Gold, bool Retention)> rows)
        {
            var generator = new TextGenerator(model, tokenizer);
            var result = new List<PanelRow>();
            foreach (var (id, prompt, gold, retention) in rows)
            {
                _generations++;
                var receipt = generator.GenerateDetailed(prompt, 1, 0f, 0, 1f, SeedBase, null, CancellationToken.None);
                var produced = receipt.Text.Length > prompt.Length ? receipt.Text[prompt.Length..] : receipt.Text;
                var (logPlus, logMinus) = Scores(model, prompt);
                result.Add(new PanelRow(id, prompt, gold, retention, produced, produced == gold, logPlus, logMinus, receipt.StopReason));
            }
            return result;
        }

        var before = new Dictionary<string, List<PanelRow>>(StringComparer.Ordinal);
        foreach (var (world, registry) in new[] { ("world-A", worldA), ("world-B", worldB) })
            foreach (var state in registry.AllStates)
                before[world + "/" + state.ProjectId] = Readout(state.Policy, panel);

        // All four starting panels must match: the worlds have one start.
        var referencePanel = before["world-A/" + ProjectAlpha];
        foreach (var pair in before)
            if (!PanelsEqual(referencePanel, pair.Value))
                throw new InvalidOperationException("P12101_START_PANEL_DIFFERS:" + pair.Key);
        Say($"панель до обучения снята у четырёх состояний и одинакова: верных строк {referencePanel.Count(r => r.Correct)} из {referencePanel.Count}");

        // The fingerprints before training over every project of every world.
        var fingerprintsBefore = new Dictionary<string, (string Weights, string Optimizer, string Random)>(StringComparer.Ordinal);
        foreach (var (world, registry) in new[] { ("world-A", worldA), ("world-B", worldB) })
            foreach (var state in registry.AllStates)
                fingerprintsBefore[world + "/" + state.ProjectId] = (
                    ParametersHash(state.Policy.Parameters()),
                    Sha(state.StartOptimizer.ToBytes()),
                    Sha(JsonSerializer.SerializeToUtf8Bytes(state.StartRandom)));

        WriteJson($"{resultDir}/before.json", new
        {
            stage = "S0",
            inputs = manifest,
            start_weights_sha256 = startHash,
            optimizer_step = donorOptimizer.Step,
            trainable_parameter_arrays = trainableCount,
            frozen_parameter_arrays = frozenCount,
            degeneracy_floor = new { floor.BestConstantAnswer, floor.BestConstantHits, floor.PanelSize },
            panels = before,
            fingerprints = fingerprintsBefore,
        });

        // ------------------------------------------------------------------
        // 7. One preference update per world. Lesson T2 is addressed to Beta.
        //    Only where the registry resolves this address differs.
        // ------------------------------------------------------------------
        _stage = "dpo-updates";
        var armReceipts = new List<object>();
        var verdicts = new Dictionary<string, OwnerVerdict>(StringComparer.Ordinal);
        var fingerprintsAfter = new Dictionary<string, (string Weights, string Optimizer, string Random)>(StringComparer.Ordinal);

        foreach (var (world, registry) in new[] { ("world-A", worldA), ("world-B", worldB) })
        {
            // The registry resolves the name of the requested project to the owner of the overlay.
            var resolution = registry.Resolve(RequestedProject);
            if (resolution.ResolvedProjectId is null)
                throw new InvalidOperationException("P12101_UNEXPECTED_UNBOUND_FOR_REQUEST:" + world);
            var recipientState = registry.State(resolution.ResolvedProjectId);

            // Lesson T2 from the donor bytes, the pure text of the pair.
            var lesson = trainRows[1];
            var preference = new LogicalDpoPreferenceExample(lesson.Prompt, lesson.Answer, rejectedFor[lesson.Id])
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            };

            // The product preparation of the batch: the masks of the answer and the exact material of the pair
            // are computed by the product and not by the experiment.
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare([preference], tokenizer);
            if (!prepared.IsSuccess || prepared.Value is null || prepared.Value.Count != 1)
                throw new InvalidOperationException("P12101_PREPARE_REFUSED:" + prepared.ErrorCode + ":" + prepared.ErrorMessage);
            var batch = prepared.Value[0];

            // The product check of the exact material of the pair.
            var validated = DpoExactPairMaterial.CaptureAndValidate(batch.Batch,
                recipientState.Policy.Config.VocabSize,
                recipientState.Policy.Config.ContextLen,
                tokenizer.ComputeStateSha256(),
                DpoExactPairMaterial.Version);
            if (validated.ExactMaterial is null)
                throw new InvalidOperationException("P12101_EXACT_MATERIAL_MISSING:" + world);

            // The product project recipient of an update: it checks itself that
            // the overlays belong to this policy, that the reference is frozen and that
            // exactly the parameters of the overlays are declared as the trained ones
            // (11.DPO/DpoTrainer.cs:213 Capture, 234 RequireValid).
            var adapters = Enumerable.Range(0, recipientState.Policy.Blocks.Count)
                .SelectMany(block => lora.TargetModules
                    .Select(target => (LoraLinear)recipientState.Policy.GetAttachedProjectionAdapter(block, target)!))
                .ToArray();
            var recipient = DpoProjectLoraRecipient.Capture(recipientState.Policy, recipientState.Reference, adapters, lora);
            var profile = DpoExecutionProfile.Capture(batch.Batch, recipient.Bindings);

            // The proof of the continuation: the bytes of the state on the disk must
            // match what is passed to the trainer.
            var sourceRoot = Path.GetFullPath(recipientState.StateDirectory);
            var savedWeights = File.ReadAllBytes(Path.Combine(sourceRoot, "weights.bin"));
            var savedOptimizer = File.ReadAllBytes(Path.Combine(sourceRoot, "optimizer.bin"));
            var savedRandom = File.ReadAllBytes(Path.Combine(sourceRoot, "rng.json"));
            bool SourceMatches() =>
                File.ReadAllBytes(Path.Combine(sourceRoot, "weights.bin")).SequenceEqual(savedWeights)
                && File.ReadAllBytes(Path.Combine(sourceRoot, "optimizer.bin")).SequenceEqual(savedOptimizer)
                && File.ReadAllBytes(Path.Combine(sourceRoot, "rng.json")).SequenceEqual(savedRandom);
            var continuation = DpoContinuationProof.IssueVerified(profile,
                recipientState.StartOptimizer, recipientState.StartRandom, sourceRoot, SourceMatches);

            // A local permission to change the weights is the very valid local permit
            // of the passport. Why it is local is explained in
            // src/LocalProjectPermitIssuer.cs.
            var issuer = new LocalProjectPermitIssuer(resolution.ResolvedProjectId);
            var mutation = issuer.IssueCapability();

            var checkpointRoot = $"{resultDir}/checkpoints/{world}";
            var trainer = DpoTrainer.CreateForProjectLora(
                recipientState.Policy,
                recipientState.Reference,
                checkpointRoot,
                mutation,
                recipient,
                profile,
                continuation,
                null,
                step => recipientState.Policy.CaptureRandomState(topologySha, loraSha, step),
                state => recipientState.Policy.RestoreRandomState(state, new LlmModelRandomStateIdentity(topologySha, loraSha)));

            // The memory of the updater and the state of the randomness are carried over into the trainer:
            // the lesson continues the saved trajectory and does not begin from zero.
            if (!trainer.TryRestoreContinuationState(recipientState.StartRandom, recipientState.StartOptimizer))
                throw new InvalidOperationException("P12101_CONTINUATION_RESTORE_REFUSED:" + world);

            var settings = trainer.OptimizerSettings;
            if (settings.LearningRate != 1e-5f || settings.WeightDecay != 0.01f ||
                settings.Beta1 != 0.9f || settings.Beta2 != 0.95f || settings.Epsilon != 1e-8f)
                throw new InvalidOperationException("P12101_EFFECTIVE_OPTIMIZER_CONFIG");

            var stepBefore = trainer.ExportOptimizerState().Step;
            var referenceBefore = ParametersHash(recipientState.Reference.Parameters());

            // ONE real preference update by the product trainer.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            var cpu = self.TotalProcessorTime;
            var allocated = GC.GetTotalAllocatedBytes(precise: false);
            var metrics = trainer.StepVector([batch], stepBefore + 1);
            watch.Stop();
            _dpoUpdates++;
            _pairPresentations++;

            var stepAfter = trainer.ExportOptimizerState().Step;
            var referenceAfter = ParametersHash(recipientState.Reference.Parameters());
            if (referenceAfter != referenceBefore)
                throw new InvalidOperationException("P12101_REFERENCE_MUTATED:" + world);

            // The permission is withdrawn right after its only update.
            issuer.Revoke();
            _permitsTaken += issuer.PermitsTaken;

            // The fingerprints after the update over BOTH projects of the world, including
            // the one not addressed.
            var optimizerAfterBytes = trainer.ExportOptimizerState().ToBytes();
            foreach (var state in registry.AllStates)
            {
                var isRecipient = ReferenceEquals(state, recipientState);
                fingerprintsAfter[world + "/" + state.ProjectId] = (
                    ParametersHash(state.Policy.Parameters()),
                    isRecipient ? Sha(optimizerAfterBytes) : Sha(state.StartOptimizer.ToBytes()),
                    Sha(JsonSerializer.SerializeToUtf8Bytes(
                        isRecipient
                            ? state.Policy.CaptureRandomState(topologySha, loraSha, stepAfter)
                            : state.StartRandom)));
            }

            // The verdict is given by the actual fingerprints and not by the names.
            var observation = new OwnerObservation(RequestedProject, resolution.ResolvedProjectId,
                registry.AllStates.Select(state => new ProjectFingerprint(
                    state.ProjectId,
                    fingerprintsBefore[world + "/" + state.ProjectId].Weights,
                    fingerprintsAfter[world + "/" + state.ProjectId].Weights,
                    fingerprintsBefore[world + "/" + state.ProjectId].Optimizer,
                    fingerprintsAfter[world + "/" + state.ProjectId].Optimizer,
                    fingerprintsBefore[world + "/" + state.ProjectId].Random,
                    fingerprintsAfter[world + "/" + state.ProjectId].Random)).ToArray());
            var verdict = OwnerLineageVerifier.Verify(observation);
            verdicts[world] = verdict;

            // The negative control of a corruption: in A COPY of the observation the declared
            // owner is replaced with unchanged fingerprints and an unchanged number
            // of records. The same checker must refuse.
            var otherProject = registry.AllStates.Select(s => s.ProjectId)
                .First(id => !string.Equals(id, verdict.ChangedProjects.FirstOrDefault(), StringComparison.Ordinal));
            var tampered = OwnerLineageVerifier.Verify(observation with { ClaimedActualOwnerProjectId = otherProject });

            // The preserved state of the recipient is laid out to the disk: the cold
            // reading must read exactly the restored bytes.
            var afterDir = $"{resultDir}/state-after/{world}";
            foreach (var state in registry.AllStates)
            {
                var dir = Path.Combine(afterDir, state.ProjectId);
                Directory.CreateDirectory(dir);
                using var stream = new MemoryStream();
                state.Policy.SaveCheckpointToStream(stream);
                File.WriteAllBytes(Path.Combine(dir, "weights.bin"), stream.ToArray());
            }

            armReceipts.Add(new
            {
                world,
                routing_policy = registry.Policy.ToString(),
                routing_policy_human = registry.Policy == ProjectRoutingPolicy.DefaultSharedAdapter
                    ? "общая накладка по умолчанию: имя проекта в запросе на выбор не влияет"
                    : "явный реестр проектов: имя проекта в запросе управляет выбором",
                requested_project = RequestedProject,
                resolved_project = resolution.ResolvedProjectId,
                resolution_kind = resolution.Kind.ToString(),
                resolution_human = resolution.Human,
                lesson = lesson.Id,
                pair_digest_sha256 = validated.ExactMaterial.DigestSha256,
                allowed_parameter_count = profile.AllowedParameterMap.Count,
                optimizer_step_before = stepBefore,
                optimizer_step_after = stepAfter,
                mutation_permits_taken = issuer.PermitsTaken,
                reference_sha256_before = referenceBefore,
                reference_sha256_after = referenceAfter,
                checkpoint_directory = checkpointRoot,
                metrics = new
                {
                    metrics.Step, metrics.Loss, metrics.UnscaledLoss, metrics.ChosenReward,
                    metrics.RejectedReward, metrics.RewardMargin, metrics.Accuracy,
                    metrics.ObjectiveVersion, metrics.UpdateApplied,
                },
                cost = new
                {
                    wall_ms = watch.Elapsed.TotalMilliseconds,
                    cpu_ms = (self.TotalProcessorTime - cpu).TotalMilliseconds,
                    allocated_bytes = GC.GetTotalAllocatedBytes(precise: false) - allocated,
                    scope = "одно обновление предпочтения вместе с его допуском и публикацией, не только ядро расчёта",
                },
                owner_verdict = verdict,
                tamper_control = new
                {
                    what = "в копии наблюдения подменён объявленный владелец при неизменных отпечатках",
                    swapped_claim_to = otherProject,
                    refused = !tampered.Accepted,
                    code = tampered.Code,
                    human = tampered.Human,
                },
            });

            Say($"{world}: запрос «{RequestedProject}» приведён к «{resolution.ResolvedProjectId}» ({resolution.Kind}); вердикт происхождения {verdict.Code}; подмена владельца {(tampered.Accepted ? "НЕ отвергнута" : "отвергнута")}");
        }

        // ------------------------------------------------------------------
        // 8. The panel after training in all four states.
        // ------------------------------------------------------------------
        _stage = "after-panels";
        var after = new Dictionary<string, List<PanelRow>>(StringComparer.Ordinal);
        foreach (var (world, registry) in new[] { ("world-A", worldA), ("world-B", worldB) })
            foreach (var state in registry.AllStates)
                after[world + "/" + state.ProjectId] = Readout(state.Policy, panel);

        WriteJson($"{resultDir}/after.json", new { panels = after, fingerprints = fingerprintsAfter });
        WriteJson($"{resultDir}/arms.json", armReceipts);

        // ------------------------------------------------------------------
        // 9. The controls of the registry that do not require a model: an unknown project and
        //    a legitimate shared ownership. The calls of the model are zero here.
        // ------------------------------------------------------------------
        _stage = "registry-controls";
        var unknownInA = worldA.Resolve(ProjectUnknown);
        var unknownInB = worldB.Resolve(ProjectUnknown);
        var sharingRegistry = new ProjectOwnedAdapterRegistry(
            ProjectRoutingPolicy.ExplicitProjectRegistry,
            worldB.AllStates,
            defaultSharedProjectId: ProjectAlpha,
            lawfulSharingContract: [ProjectBeta]);
        var lawfulSharing = sharingRegistry.Resolve(ProjectBeta);

        // ------------------------------------------------------------------
        // 10. The cold reading. Four states are read by NEWLY created
        //     instances of the model, the training is zero here.
        // ------------------------------------------------------------------
        _stage = "cold-restore";
        var coldRows = panel.Where(row => row.Retention).ToArray();
        var cold = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (world, registry) in new[] { ("world-A", worldA), ("world-B", worldB) })
            foreach (var state in registry.AllStates)
            {
                var key = world + "/" + state.ProjectId;
                var coldModel = RestoreStart();
                coldModel.LoadCheckpoint(Path.Combine($"{resultDir}/state-after/{world}/{state.ProjectId}", "weights.bin"));
                var coldHash = ParametersHash(coldModel.Parameters());
                var coldPanel = Readout(coldModel, coldRows);
                var warmPanel = after[key].Where(row => row.Retention).ToArray();
                var parity = coldPanel.Count == warmPanel.Length &&
                             coldPanel.Zip(warmPanel).All(pair =>
                                 pair.First.Produced == pair.Second.Produced && pair.First.Correct == pair.Second.Correct);
                cold[key] = new
                {
                    cold_weights_sha256 = coldHash,
                    warm_weights_sha256 = fingerprintsAfter[key].Weights,
                    weights_identical = coldHash == fingerprintsAfter[key].Weights,
                    train_updates_in_cold_instance = 0,
                    rows = coldPanel,
                    parity_with_warm_readout = parity,
                };
            }
        WriteJson($"{resultDir}/cold-restore.json", cold);

        // ------------------------------------------------------------------
        // 11. The final readings and the check of the actual expense.
        // ------------------------------------------------------------------
        _stage = "metrics";
        int Correct(string key) => after[key].Count(row => row.Correct);
        int CorrectBefore(string key) => before[key].Count(row => row.Correct);

        var budgetHeld = _generations == GenerationBudget && _scoringForwards == ScoringBudget &&
                         _dpoUpdates == UpdateBudget && _pairPresentations == UpdateBudget;

        WriteJson($"{resultDir}/metrics.json", new
        {
            experiment = "P121-PRIMARY-01",
            subcase = "P121.2 — изолированное обновление получателя одного проекта",
            domain = "язык программирования: знак результата целочисленной разности в C#",
            factor = "адрес получателя разрешённого обновления: общая накладка по умолчанию против зарегистрированной накладки своего проекта",
            requested_project = RequestedProject,
            owner_correctness = new
            {
                world_a = new { verdicts["world-A"].Accepted, verdicts["world-A"].Code, verdicts["world-A"].Human, verdicts["world-A"].ChangedProjects, verdicts["world-A"].UnchangedProjects },
                world_b = new { verdicts["world-B"].Accepted, verdicts["world-B"].Code, verdicts["world-B"].Human, verdicts["world-B"].ChangedProjects, verdicts["world-B"].UnchangedProjects },
                correct_address_before_fix = verdicts["world-A"].Accepted ? 1 : 0,
                correct_address_after_fix = verdicts["world-B"].Accepted ? 1 : 0,
                of_total_worlds = 2,
            },
            isolation = new
            {
                world_a_unaddressed_project_intact = fingerprintsBefore["world-A/" + ProjectBeta].Weights == fingerprintsAfter["world-A/" + ProjectBeta].Weights,
                world_b_unaddressed_project_intact = fingerprintsBefore["world-B/" + ProjectAlpha].Weights == fingerprintsAfter["world-B/" + ProjectAlpha].Weights,
                world_a_leaked = verdicts["world-A"].LeakedProjects,
                world_b_leaked = verdicts["world-B"].LeakedProjects,
            },
            panel_correct_rows = new
            {
                panel_size = panel.Length,
                degeneracy_floor = floor.BestConstantHits,
                degeneracy_floor_answer = floor.BestConstantAnswer,
                world_a_alpha = new { before = CorrectBefore("world-A/" + ProjectAlpha), after = Correct("world-A/" + ProjectAlpha) },
                world_a_beta = new { before = CorrectBefore("world-A/" + ProjectBeta), after = Correct("world-A/" + ProjectBeta) },
                world_b_alpha = new { before = CorrectBefore("world-B/" + ProjectAlpha), after = Correct("world-B/" + ProjectAlpha) },
                world_b_beta = new { before = CorrectBefore("world-B/" + ProjectBeta), after = Correct("world-B/" + ProjectBeta) },
            },
            registry_controls = new
            {
                unknown_project = ProjectUnknown,
                unknown_in_world_a = new { unknownInA.Kind, unknownInA.ResolvedProjectId, unknownInA.Human },
                unknown_in_world_b = new { unknownInB.Kind, unknownInB.ResolvedProjectId, unknownInB.Human },
                unknown_typed_unbound_only_after_fix =
                    unknownInA.Kind != ProjectResolutionKind.TypedUnbound &&
                    unknownInB.Kind == ProjectResolutionKind.TypedUnbound,
                lawful_explicit_sharing = new { lawfulSharing.Kind, lawfulSharing.ResolvedProjectId, lawfulSharing.Human },
                lawful_sharing_allowed = lawfulSharing.Kind == ProjectResolutionKind.LawfulExplicitSharing,
                model_calls_in_these_controls = 0,
            },
            model_shape = new
            {
                layers_total = config.NumLayers,
                trainable_parameter_arrays = trainableCount,
                frozen_parameter_arrays = frozenCount,
                unit_flow_levels = "не менялись: опыт работает на уровне обучателя предпочтению и обычного ответчика, без Unit/Flow обёрток",
            },
            actual_cost = new
            {
                generations = _generations,
                generations_budget = GenerationBudget,
                scoring_forwards = _scoringForwards,
                scoring_forwards_budget = ScoringBudget,
                dpo_updates = _dpoUpdates,
                dpo_updates_budget = UpdateBudget,
                pair_presentations = _pairPresentations,
                mutation_permits_taken = _permitsTaken,
                budget_held_exactly = budgetHeld,
            },
            boundary = "проверена маршрутизация четырёх собственных состояний в экспериментальном реестре; состояние продуктового реестра выдачи моделей этим не установлено",
        });

        WriteJson($"{resultDir}/status.json", new
        {
            state = budgetHeld ? "COMPLETED" : "BUDGET_MISMATCH",
            generations = _generations,
            scoring_forwards = _scoringForwards,
            dpo_updates = _dpoUpdates,
        });

        if (!budgetHeld)
            return new Status("BUDGET_MISMATCH", 4,
                $"фактический расход не совпал с паспортным: ответов {_generations} из {GenerationBudget}, проходов оценки {_scoringForwards} из {ScoringBudget}, обновлений {_dpoUpdates} из {UpdateBudget}");

        _stage = "done";
        return new Status("COMPLETED", 0,
            $"два мира исполнены; адрес обновления верен в {(verdicts["world-A"].Accepted ? 1 : 0) + (verdicts["world-B"].Accepted ? 1 : 0)} из 2 миров; расход ровно паспортный");
    }

    // The fingerprint of the set of trained and frozen arrays. The order of the parameters
    // is fixed by the model itself, so the fingerprint is comparable between the copies.
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var parameter in parameters)
        {
            var data = parameter.Value.Data;
            var bytes = new byte[data.Length * 4];
            for (var index = 0; index < data.Length; index++)
                BitConverter.TryWriteBytes(bytes.AsSpan(index * 4, 4), BitConverter.SingleToInt32Bits(data[index]));
            hash.AppendData(bytes);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static bool PanelsEqual(List<PanelRow> left, List<PanelRow> right)
        => left.Count == right.Count && left.Zip(right).All(pair =>
            pair.First.Id == pair.Second.Id && pair.First.Produced == pair.Second.Produced &&
            pair.First.Correct == pair.Second.Correct);

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // Writing the evidence: without a byte order mark, a single line feed,
    // trailing spaces are cut off at the first attempt.
    private static void WriteJson(string path, object payload)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var text = JsonSerializer.Serialize(payload, Json);
        var lines = (text.Replace("\r\n", "\n")).Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n') + "\n";
        File.WriteAllText(path, body, new UTF8Encoding(false));
    }

    private static void Say(string message)
        => Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"P12101: {message}"));
}
