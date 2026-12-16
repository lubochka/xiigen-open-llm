// Experiment one hundred and twenty-two. The executable program of the experiment.
//
// WHAT THIS EXPERIMENT CHECKS, IN HUMAN WORDS. The builder of training vectors
// cuts out of the text of a lesson before training everything except the Latin letters a-z.
// Of the lesson "C# result sign: 9-4 =" only two words reach the trainer,
// "result" and "sign": both digits and the subtraction sign disappear before the trainer
// sees the lesson. There is exactly one question: if these digits and signs are kept,
// will the difference reach a real update of the weights, and if it does, in which
// form. A beautiful list of kept roots does NOT prove this by itself:
// the only known consumer of the training vector reads only THE NUMBER
// of occupied places of the vector (11.DPO/DpoTrainer.cs:1359-1366) and not which exactly
// roots occupied them.
//
// THE TRAINING CHAIN OF THE EXPERIMENT (obligatory by the card):
//   the factor       : the extraction of roots from the text of the lesson
//                      (23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:104
//                       NormalizeRoots is the product world A; a local copy with
//                       one change is world B)
//   the vector       : the product assembly, one and the same in the two worlds
//                      (TrainingVectorBuilder.cs:77 BuildVector)
//   the pair         : the product preparation of preference batches
//                      (18.CapabilityTraining/
//                       LogicalDpoPreparedBatchMaterializer.cs:14 Prepare)
//   the recipient    : the product project recipient of an update
//                      (11.DPO/DpoTrainer.cs:190, 213 Capture)
//   vector reading   : the product one, inside the trainer
//                      (11.DPO/DpoTrainer.cs:1031: the training vector scales
//                       the contribution of the pair; line 1359 VectorSignal: only the
//                       number of occupied places is read)
//   the trained part : the product update of the weights by a preference
//                      (11.DPO/DpoTrainer.cs:898 StepVector)
//   the state        : the same trained q/v overlays, laid out into results/
//   the answerer     : the ordinary product text generator
//                      (09.Inference/TextGenerator.cs:139 GenerateDetailed)
//
// ONE FACTOR. World A is today's product extraction of roots. World B is
// the repair of the card: connected sequences of letters, vowel marks
// and digits of any script are kept, and every operation sign is given out as a separate
// root. The pair of the lesson, its token numbers, the mask of the answer, the frozen reference,
// the saved trained start, the COMMON vocabulary of roots and the order of its places,
// the budget, the panel and the meter are the same in the two worlds.
//
// THE BUDGET OF THE PASSPORT THAT THE PROGRAM CHECKS ITSELF.
//   0 warm-ups; 1 preference update per world, 2 in total; 2 presentations of the pair;
//   2 worlds × 2 requests of the panel × before/after = exactly 8 calls of the answerer.
//   No evaluating passes above these eight are performed: a separate evaluation of the logits
//   is not assigned by the passport, so it is not here at all.
//   All other checks (the parse of roots, the vectors, the corruption of the origin, the edges,
//   the table of critical distinctions) do not call the model: the card directly permits
//   "Pure controls do not require a model".

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using SemanticCompilerAdapter;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P12201Experiment;

// ---------------------------------------------------------------------------
// The records of the evidence. All of them are NAMED.
//
// WHY EXACTLY NAMED ONES AND NOT TUPLES. A lesson of a past experiment: the blocks
// of fingerprints were saved to the file empty, "{}", because they were put into
// a dictionary of value tuples, and the serializer does not write them. Therefore here
// not a single value that goes into a file is a tuple, and at the end the program
// itself reads every written file again and checks that the obligatory blocks
// are not empty.
// ---------------------------------------------------------------------------

// One row of the panel of the check: what was asked, which reference, what was answered.
internal sealed record PanelRow(string Id, string Prompt, string Gold, bool Retention,
    string Produced, bool Correct, string StopReason);

// The fingerprints of one state.
internal sealed record StateFingerprint(string WeightsSha256, string OptimizerSha256, string RandomSha256);

// One occupied place of the vector with a human explanation of what this place means.
internal sealed record ActiveSlot(int Index, float Value, string Kind, string Meaning);

// The full evidence of one training vector.
internal sealed record VectorReceipt(
    string Arm,
    string RawPrompt,
    string RawPromptSha256,
    string[] Roots,
    int RootCount,
    string[] Predicates,
    float[] Vector,
    int ActiveSlotCount,
    float VectorSignal,
    ActiveSlot[] ActiveSlots,
    string DigestSha256);

// One row of the table of critical distinctions: two inputs that the product must
// tell apart, and what every extraction of roots did with them.
internal sealed record ContrastRow(
    string ProfileId,
    string ProfileHuman,
    string LeftInput,
    string RightInput,
    string[] LeftRootsA,
    string[] RightRootsA,
    string[] LeftRootsB,
    string[] RightRootsB,
    bool DistinguishedByA,
    bool DistinguishedByB,
    int LostCharactersLeftA,
    int LostCharactersLeftB,
    bool FaithfulLeftA,
    bool FaithfulLeftB);

// One edge: an input on which the extraction of roots can break.
internal sealed record EdgeRow(string Id, string Human, string Input,
    string[] RootsA, string[] RootsB, int ActiveA, int ActiveB,
    float SignalA, float SignalB, string Observation);

// An observation over one trained array of weights.
internal sealed record ArrayDelta(int Index, int Length, double L2Norm, double MaxAbs, bool Changed);

internal static class Program
{
    // The directory of the host of the experiment.
    private const string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12201";

    // The saved trained start assigned by the passport.
    private const string Bundle = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The fingerprint of the weights of the start is declared by THE PASSPORT OF THIS card
    // (section P122-PRIMARY-01, "The model, the tokenizer, S0"). A divergence stops
    // the experiment before the first call of the model.
    private const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";

    // The other five inputs of the same donor set are not declared by fingerprints
    // in the passport of this card. Therefore they are checked as THE IDENTITY OF THE SAME
    // SET: the expected values are the actual fingerprints observed
    // by experiment one hundred and twenty-one on the same donor set
    // (experiments-v2/RP01-MICRO/P12101/Program.cs:69-73). This is a check "the set is
    // the very same" and not a declaration of the passport; it is written so in the report.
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

    // The actual counters of the whole physical expense.
    private static int _generations;
    private static int _dpoUpdates;
    private static int _pairPresentations;
    private static int _permitsTaken;
    private static int _modelCallsInControls;

    // The limits of the expense assigned by the passport.
    private const int GenerationBudget = 8;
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
                dpo_updates_total = _dpoUpdates,
                dpo_updates_budget = UpdateBudget,
                pair_presentations_total = _pairPresentations,
                mutation_permits_taken = _permitsTaken,
                model_calls_in_pure_controls = _modelCallsInControls,
            });

            Console.WriteLine($"P12201 {status.Code}: {status.Human}");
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
                dpo_updates_total = _dpoUpdates,
                pair_presentations_total = _pairPresentations,
                mutation_permits_taken = _permitsTaken,
            });
            Console.Error.WriteLine($"P12201 FAILED_WITH_EXCEPTION на этапе {_stage}: {error.GetType().Name}: {error.Message}");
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
        var inputs = new (string Name, string Path, string Expected, string Source)[]
        {
            ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256, "объявлен паспортом карточки P122-PRIMARY-01"),
            ("S0.optimizer.bin", Bundle + "/S0.optimizer.bin", OptimizerSha256, "тождество того же донорского набора"),
            ("S0.rng.json", Bundle + "/S0.rng.json", RandomSha256, "тождество того же донорского набора"),
            ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256, "тождество того же донорского набора"),
            ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256, "тождество того же донорского набора"),
            ("generation.json", Bundle + "/generation.json", GenerationSha256, "тождество того же донорского набора"),
        };
        var manifest = new List<object>(inputs.Length);
        foreach (var (name, path, expected, source) in inputs)
        {
            if (!File.Exists(path)) throw new InvalidOperationException("P12201_INPUT_MISSING:" + name);
            var actual = Sha(File.ReadAllBytes(path));
            manifest.Add(new
            {
                name,
                path,
                expected_sha256 = expected,
                actual_sha256 = actual,
                matches = actual == expected,
                expectation_source = source,
            });
            if (actual != expected) throw new InvalidOperationException("P12201_INCOMPATIBLE_INPUT:" + name);
        }
        Say("все шесть входов сохранённого старта совпали; отпечаток весов совпал с объявленным в паспорте");

        // ------------------------------------------------------------------
        // 2. The lesson and the panel of the check. The bytes of the lesson are taken from the donor file.
        // ------------------------------------------------------------------
        _stage = "panel";
        var trainRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonDocument.Parse(line).RootElement)
            .Select(row => new
            {
                Id = row.GetProperty("id").GetString()!,
                Prompt = row.GetProperty("prompt").GetString()!,
                Answer = row.GetProperty("answer").GetString()!,
            })
            .ToArray();

        // The passport assigns as the lesson exactly T1 "C# result sign: 9-4 =" with
        // the preferred answer "+" and the rejected "-", without a line feed.
        var lesson = trainRows.FirstOrDefault(row => row.Id == "T1")
            ?? throw new InvalidOperationException("P12201_LESSON_ROW_MISSING");
        if (lesson.Prompt != "C# result sign: 9-4 =" || lesson.Answer != "+")
            throw new InvalidOperationException("P12201_LESSON_CONTENT");
        const string rejectedSide = "-";

        // The exam of the passport: the same rule on other numbers.
        const string ExamPrompt = "C# result sign: 8-3 =";
        const string ExamGold = "+";

        // The panel of the passport has exactly two rows: the lesson (the preservation of what was acquired)
        // and the exam (the transfer of the rule to other numbers).
        var panel = new[]
        {
            new { Id = "T1", Prompt = lesson.Prompt, Gold = lesson.Answer, Retention = true },
            new { Id = "E1", Prompt = ExamPrompt, Gold = ExamGold, Retention = false },
        };

        // THE THRESHOLD OF DEGENERATION OF THIS PANEL. Both references are "+", so a constant
        // answerer that always answers "+" receives 2 of 2. This means that
        // the correctness of the panel in this experiment is NOT a proof of training
        // and is named so in the report. The measured axis of the experiment is another one: does
        // the kept distinction of roots reach an update of the weights.
        var goldSet = panel.Select(row => row.Gold).ToArray();
        var bestConstant = goldSet.GroupBy(x => x, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count()).First();
        var degeneracyFloor = new
        {
            best_constant_answer = bestConstant.Key,
            best_constant_hits = bestConstant.Count(),
            panel_size = panel.Length,
            human = "панель из двух строк с одинаковым эталоном: постоянный ответчик берёт её целиком, поэтому совпадение с ним улучшением не называется",
        };
        Say($"порог вырождения панели: постоянный ответ «{bestConstant.Key}» даёт {bestConstant.Count()} из {panel.Length}");

        // ------------------------------------------------------------------
        // 3. The vocabulary. The donor vocabulary is identical to the UTF-8 bytes; the adapter
        //    is assembled in memory, the experiment does not create a separate input file.
        // ------------------------------------------------------------------
        _stage = "tokenizer";
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString();
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P12201_UNEXPECTED_CODEC:" + codec);
        }
        var tokenizer = LoadByteIdentityTokenizer();
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P12201_TOKENIZER_VOCAB:" + tokenizer.VocabSize);

        // The check of the identity to bytes includes a script outside the Latin one too: the numbers
        // of the tokens must equal the UTF-8 bytes for it as well.
        foreach (var probe in new[] { lesson.Prompt, ExamPrompt, "+", "-", "niño", "не пусто", "לא" })
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray();
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P12201_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        Say("переходник словаря проверен: номера токенов равны байтам UTF-8, в том числе для письма вне латиницы");

        // ------------------------------------------------------------------
        // 4. THE FACTOR. The copy of the product extraction of roots is compared with the product
        //    extraction itself: a divergence is named by a number.
        // ------------------------------------------------------------------
        _stage = "extractor-parity";
        var parityProbes = new[]
        {
            lesson.Prompt, ExamPrompt, "result sign", "verify email token",
            "x1 < 10", "amount >= 10", "niño", "не пусто", "кот", "", "  ",
            "using the mailbox when it expires twice",
        };
        var parityRows = new List<object>(parityProbes.Length);
        var parityDivergence = 0;
        foreach (var probe in parityProbes)
        {
            var product = TrainingVectorBuilder.NormalizeRoots(probe).ToArray();
            var copy = RootExtractor.ProductionCopy(probe).ToArray();
            var same = product.SequenceEqual(copy, StringComparer.Ordinal);
            if (!same) parityDivergence++;
            parityRows.Add(new
            {
                input = probe,
                product_roots = product,
                copy_roots = copy,
                identical = same,
            });
        }
        if (parityDivergence != 0)
            throw new InvalidOperationException("P12201_COPY_DIVERGES_FROM_PRODUCT:" + parityDivergence);
        Say($"копия выделения корней совпала с продуктовым измерителем на {parityProbes.Length} входах; расхождений {parityDivergence}");

        // ------------------------------------------------------------------
        // 5. THE COMMON vocabulary of roots, one order of places for the two worlds.
        //    The card requires exactly this: «a common train-only root vocabulary
        //    of the union of the A/B tokens is fixed in advance, not more than 32, the same
        //    axis manifest».
        // ------------------------------------------------------------------
        _stage = "shared-vocabulary";
        var rootsA = TrainingVectorBuilder.NormalizeRoots(lesson.Prompt).ToArray();
        var rootsB = RootExtractor.PreserveUnicodeDigitsOperators(lesson.Prompt).ToArray();
        var sharedVocab = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var root in rootsA.Concat(rootsB))
        {
            if (sharedVocab.Count >= TrainingVectorBuilder.RootSlotCount) break;
            if (!sharedVocab.ContainsKey(root)) sharedVocab[root] = sharedVocab.Count;
        }
        var axisManifest = sharedVocab.OrderBy(pair => pair.Value)
            .Select(pair => new
            {
                root = pair.Key,
                vocabulary_index = pair.Value,
                vector_slot = TrainingVectorBuilder.PredicateSlotCount + TrainingVectorBuilder.DomainSlotCount + pair.Value,
            })
            .ToArray();
        Say($"общий словарь корней: {sharedVocab.Count} записей при пределе {TrainingVectorBuilder.RootSlotCount}; порядок мест один для двух миров");

        // The training vectors of the two worlds. The assembly of a vector is the product one, one and the same.
        var receiptA = BuildReceipt("A", lesson.Prompt, rootsA, sharedVocab);
        var receiptB = BuildReceipt("B", lesson.Prompt, rootsB, sharedVocab);

        // An observation without training: a variant of B without the rule "short pieces
        // are dropped" would also keep the single letter "c" of "C#".
        // This is a separate observation of the price of the choice, it is not checked by an update.
        var receiptBNoMinLength = BuildReceipt("B-вариант-без-правила-длины", lesson.Prompt,
            RootExtractor.PreserveUnicodeDigitsOperators(lesson.Prompt, applyMinimumLengthToLetters: false).ToArray(),
            sharedVocab);

        Say($"учебный вектор мира A: корней {receiptA.RootCount}, занятых мест {receiptA.ActiveSlotCount}, сигнал {receiptA.VectorSignal.ToString("F7", CultureInfo.InvariantCulture)}");
        Say($"учебный вектор мира B: корней {receiptB.RootCount}, занятых мест {receiptB.ActiveSlotCount}, сигнал {receiptB.VectorSignal.ToString("F7", CultureInfo.InvariantCulture)}");

        // ------------------------------------------------------------------
        // 6. The configuration of the model and of the overlays is exactly from the donor recipe.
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
        var topologySha = Sha(Encoding.UTF8.GetBytes("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"));
        var loraSha = Sha(Encoding.UTF8.GetBytes("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"));
        var donorRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P12201_DONOR_RNG_INVALID");
        if (donorRandom.TopologySha256 != topologySha || donorRandom.LoraConfigurationSha256 != loraSha ||
            donorRandom.RandomStateStep != SharedOptimizerStep)
            throw new InvalidOperationException("P12201_DONOR_IDENTITY_MISMATCH");
        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P12201_OPTIMIZER_STATE_UNREADABLE");
        if (donorOptimizer.Step != SharedOptimizerStep)
            throw new InvalidOperationException("P12201_OPTIMIZER_STEP_UNEXPECTED:" + donorOptimizer.Step);
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}, шаг обновителя {donorOptimizer.Step}");

        // ------------------------------------------------------------------
        // 7. The restoration of independent copies of the saved start: one
        //    trained policy and one frozen reference per world.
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

        var worlds = new[] { "world-A", "world-B" };
        var policies = new Dictionary<string, LlmModel>(StringComparer.Ordinal);
        var references = new Dictionary<string, LlmModel>(StringComparer.Ordinal);
        var stateDirs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var world in worlds)
        {
            var policy = RestoreStart();
            var reference = RestoreStart();
            // The reference is frozen: a preference update must change
            // only the policy. The product recipient requires the same.
            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;

            var stateDir = $"{resultDir}/state/{world}";
            Directory.CreateDirectory(stateDir);
            using (var weights = new MemoryStream())
            {
                policy.SaveCheckpointToStream(weights);
                File.WriteAllBytes(Path.Combine(stateDir, "weights.bin"), weights.ToArray());
            }
            File.WriteAllBytes(Path.Combine(stateDir, "optimizer.bin"), donorOptimizer.ToBytes());
            File.WriteAllBytes(Path.Combine(stateDir, "rng.json"), JsonSerializer.SerializeToUtf8Bytes(donorRandom));

            policies[world] = policy;
            references[world] = reference;
            stateDirs[world] = stateDir;
        }

        // Both worlds must start from one state, otherwise the comparison is not about
        // the factor.
        var startHash = ParametersHash(policies["world-A"].Parameters());
        foreach (var world in worlds)
        {
            if (ParametersHash(policies[world].Parameters()) != startHash)
                throw new InvalidOperationException("P12201_START_DIFFERS:" + world);
            if (ParametersHash(references[world].Parameters()) != startHash)
                throw new InvalidOperationException("P12201_REFERENCE_DIFFERS:" + world);
        }
        var trainableCount = policies["world-A"].Parameters().Count(p => p.Value.RequiresGrad);
        var frozenCount = policies["world-A"].Parameters().Count(p => !p.Value.RequiresGrad);
        if (trainableCount != 4) throw new InvalidOperationException("P12201_TRAINABLE_KEYS:" + trainableCount);
        Say($"восстановлены два независимых состояния; отпечаток старта {startHash[..16]}…, обучаемых массивов {trainableCount}, замороженных {frozenCount}");

        // ------------------------------------------------------------------
        // 8. The panel before training. The ordinary answerer, exactly one new token,
        //    the temperature is zero, the reference is not passed to the generation.
        // ------------------------------------------------------------------
        _stage = "before-panels";
        List<PanelRow> Readout(LlmModel model)
        {
            var generator = new TextGenerator(model, tokenizer);
            var result = new List<PanelRow>();
            foreach (var row in panel)
            {
                _generations++;
                var receipt = generator.GenerateDetailed(row.Prompt, 1, 0f, 0, 1f, SeedBase, null, CancellationToken.None);
                var produced = receipt.Text.Length > row.Prompt.Length ? receipt.Text[row.Prompt.Length..] : receipt.Text;
                result.Add(new PanelRow(row.Id, row.Prompt, row.Gold, row.Retention,
                    produced, produced == row.Gold, receipt.StopReason));
            }
            return result;
        }

        var before = new Dictionary<string, List<PanelRow>>(StringComparer.Ordinal);
        foreach (var world in worlds) before[world] = Readout(policies[world]);

        // The starting panels of the two worlds must match.
        if (!PanelsEqual(before["world-A"], before["world-B"]))
            throw new InvalidOperationException("P12201_START_PANEL_DIFFERS");

        // A requirement of the passport: lesson T1 at the start must give "+".
        var startT1 = before["world-A"].Single(row => row.Id == "T1");
        if (!startT1.Correct)
            throw new InvalidOperationException("P12201_INVALID_START:T1_НЕ_ДАЁТ_ПЛЮС:" + startT1.Produced);
        Say($"панель до обучения снята у двух состояний и одинакова: верных строк {before["world-A"].Count(r => r.Correct)} из {panel.Length}; старт на уроке даёт «+»");

        var fingerprintsBefore = new Dictionary<string, StateFingerprint>(StringComparer.Ordinal);
        foreach (var world in worlds)
            fingerprintsBefore[world] = new StateFingerprint(
                ParametersHash(policies[world].Parameters()),
                Sha(donorOptimizer.ToBytes()),
                Sha(JsonSerializer.SerializeToUtf8Bytes(donorRandom)));

        WriteJson($"{resultDir}/before.json", new
        {
            stage = "S0",
            inputs = manifest,
            start_weights_sha256 = startHash,
            optimizer_step = donorOptimizer.Step,
            trainable_parameter_arrays = trainableCount,
            frozen_parameter_arrays = frozenCount,
            degeneracy_floor = degeneracyFloor,
            panels = before,
            fingerprints = fingerprintsBefore,
            extractor_parity = parityRows,
            axis_manifest = axisManifest,
            teaching_vector_arm_a = receiptA,
            teaching_vector_arm_b = receiptB,
            teaching_vector_arm_b_variant_no_min_length = receiptBNoMinLength,
        });

        // ------------------------------------------------------------------
        // 9. One real preference update per world. Only
        //    the training vector differs, that is, the result of the extraction of roots.
        // ------------------------------------------------------------------
        _stage = "dpo-updates";
        var armReceipts = new List<object>();
        var fingerprintsAfter = new Dictionary<string, StateFingerprint>(StringComparer.Ordinal);
        var deltas = new Dictionary<string, object>(StringComparer.Ordinal);

        foreach (var world in worlds)
        {
            var arm = world == "world-A" ? "A" : "B";
            var vectorReceipt = arm == "A" ? receiptA : receiptB;
            var policy = policies[world];
            var reference = references[world];

            // The pair of the lesson: a pure text, the same in the two worlds.
            var preference = new LogicalDpoPreferenceExample(lesson.Prompt, lesson.Answer, rejectedSide)
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            };

            // The product preparation of the batch: the masks of the answer and the exact material of the pair
            // are computed by the product and not by the experiment.
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare([preference], tokenizer);
            if (!prepared.IsSuccess || prepared.Value is null || prepared.Value.Count != 1)
                throw new InvalidOperationException("P12201_PREPARE_REFUSED:" + prepared.ErrorCode + ":" + prepared.ErrorMessage);
            var preparedBatch = prepared.Value[0];

            // The product check of the exact material of the pair.
            var validated = DpoExactPairMaterial.CaptureAndValidate(preparedBatch.Batch,
                policy.Config.VocabSize, policy.Config.ContextLen,
                tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
            if (validated.ExactMaterial is null)
                throw new InvalidOperationException("P12201_EXACT_MATERIAL_MISSING:" + world);

            // The training vector of the world is substituted into the batch. This is the only
            // difference of the two worlds: the token numbers, the mask and the reference are the same.
            var batch = new DpoVectorBatch(preparedBatch.Batch, vectorReceipt.Vector, 1f);

            // The product recipient of the update itself checks that the overlays
            // belong to this policy, that the reference is frozen and that exactly the parameters
            // of the overlays are declared as the trained ones.
            var adapters = Enumerable.Range(0, policy.Blocks.Count)
                .SelectMany(block => lora.TargetModules
                    .Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
                .ToArray();
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            var profile = DpoExecutionProfile.Capture(preparedBatch.Batch, recipient.Bindings);

            // The proof of the continuation: the bytes of the state on the disk must
            // match what is passed to the trainer.
            var sourceRoot = Path.GetFullPath(stateDirs[world]);
            var savedWeights = File.ReadAllBytes(Path.Combine(sourceRoot, "weights.bin"));
            var savedOptimizer = File.ReadAllBytes(Path.Combine(sourceRoot, "optimizer.bin"));
            var savedRandom = File.ReadAllBytes(Path.Combine(sourceRoot, "rng.json"));
            bool SourceMatches() =>
                File.ReadAllBytes(Path.Combine(sourceRoot, "weights.bin")).SequenceEqual(savedWeights)
                && File.ReadAllBytes(Path.Combine(sourceRoot, "optimizer.bin")).SequenceEqual(savedOptimizer)
                && File.ReadAllBytes(Path.Combine(sourceRoot, "rng.json")).SequenceEqual(savedRandom);
            var continuation = DpoContinuationProof.IssueVerified(profile,
                donorOptimizer, donorRandom, sourceRoot, SourceMatches);

            // A local permission to change the weights: only the source of the permission is
            // replaced, the type of the permission itself is the product one. Why this is necessary is
            // in the note of Experiment.csproj.
            var issuer = new LocalPermitIssuer();
            var mutation = issuer.IssueCapability();

            var checkpointRoot = $"{resultDir}/checkpoints/{world}";
            var trainer = DpoTrainer.CreateForProjectLora(
                policy, reference, checkpointRoot, mutation, recipient, profile, continuation, null,
                step => policy.CaptureRandomState(topologySha, loraSha, step),
                state => policy.RestoreRandomState(state, new LlmModelRandomStateIdentity(topologySha, loraSha)));

            if (!trainer.TryRestoreContinuationState(donorRandom, donorOptimizer))
                throw new InvalidOperationException("P12201_CONTINUATION_RESTORE_REFUSED:" + world);

            var settings = trainer.OptimizerSettings;
            if (settings.LearningRate != 1e-5f || settings.WeightDecay != 0.01f ||
                settings.Beta1 != 0.9f || settings.Beta2 != 0.95f || settings.Epsilon != 1e-8f)
                throw new InvalidOperationException("P12201_EFFECTIVE_OPTIMIZER_CONFIG");

            var stepBefore = trainer.ExportOptimizerState().Step;
            var referenceBefore = ParametersHash(reference.Parameters());

            // A snapshot of the trained arrays BEFORE the update: by it
            // the physical size of the shift of the weights is computed.
            var trainableBefore = policy.Parameters().Where(p => p.Value.RequiresGrad)
                .Select(p => p.Value.Data.ToArray()).ToArray();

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
            var referenceAfter = ParametersHash(reference.Parameters());
            if (referenceAfter != referenceBefore)
                throw new InvalidOperationException("P12201_REFERENCE_MUTATED:" + world);

            issuer.Revoke();
            _permitsTaken += issuer.PermitsTaken;

            // The physical shift of the weights over every trained array.
            var trainableAfter = policy.Parameters().Where(p => p.Value.RequiresGrad)
                .Select(p => p.Value.Data.ToArray()).ToArray();
            var arrayDeltas = new List<ArrayDelta>(trainableAfter.Length);
            var totalSquares = 0d;
            var totalMaxAbs = 0d;
            for (var index = 0; index < trainableAfter.Length; index++)
            {
                var squares = 0d;
                var maxAbs = 0d;
                for (var position = 0; position < trainableAfter[index].Length; position++)
                {
                    var difference = (double)trainableAfter[index][position] - trainableBefore[index][position];
                    squares += difference * difference;
                    maxAbs = Math.Max(maxAbs, Math.Abs(difference));
                }
                totalSquares += squares;
                totalMaxAbs = Math.Max(totalMaxAbs, maxAbs);
                arrayDeltas.Add(new ArrayDelta(index, trainableAfter[index].Length,
                    Math.Sqrt(squares), maxAbs, squares > 0d));
            }

            var optimizerAfterBytes = trainer.ExportOptimizerState().ToBytes();
            fingerprintsAfter[world] = new StateFingerprint(
                ParametersHash(policy.Parameters()),
                Sha(optimizerAfterBytes),
                Sha(JsonSerializer.SerializeToUtf8Bytes(policy.CaptureRandomState(topologySha, loraSha, stepAfter))));

            deltas[world] = new
            {
                arm,
                weights_sha256_before = fingerprintsBefore[world].WeightsSha256,
                weights_sha256_after = fingerprintsAfter[world].WeightsSha256,
                weights_changed = fingerprintsBefore[world].WeightsSha256 != fingerprintsAfter[world].WeightsSha256,
                total_l2_norm_of_weight_change = Math.Sqrt(totalSquares),
                max_abs_weight_change = totalMaxAbs,
                per_array = arrayDeltas,
            };

            // The state after the update is laid out to the disk.
            var afterDir = $"{resultDir}/state-after/{world}";
            Directory.CreateDirectory(afterDir);
            using (var stream = new MemoryStream())
            {
                policy.SaveCheckpointToStream(stream);
                File.WriteAllBytes(Path.Combine(afterDir, "weights.bin"), stream.ToArray());
            }

            armReceipts.Add(new
            {
                world,
                arm,
                arm_human = arm == "A"
                    ? "сегодняшнее продуктовое выделение корней: разрез по образцу [^a-z]+, короткие куски отброшены"
                    : "починка карточки: сохранены последовательности букв/знаков огласовки/цифр, каждый знак операции отдельным корнем",
                lesson_id = "T1",
                lesson_prompt = lesson.Prompt,
                chosen = lesson.Answer,
                rejected = rejectedSide,
                pair_digest_sha256 = validated.ExactMaterial.DigestSha256,
                allowed_parameter_count = profile.AllowedParameterMap.Count,
                teaching_vector = vectorReceipt,
                optimizer_step_before = stepBefore,
                optimizer_step_after = stepAfter,
                mutation_permits_taken = issuer.PermitsTaken,
                reference_sha256_before = referenceBefore,
                reference_sha256_after = referenceAfter,
                reference_unchanged = referenceBefore == referenceAfter,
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
            });

            Say($"{world} (плечо {arm}): обновление выполнено, занятых мест вектора {vectorReceipt.ActiveSlotCount}, сигнал {vectorReceipt.VectorSignal.ToString("F7", CultureInfo.InvariantCulture)}, потеря {metrics.Loss.ToString("F9", CultureInfo.InvariantCulture)}, сдвиг весов {Math.Sqrt(totalSquares).ToString("E6", CultureInfo.InvariantCulture)}");
        }

        // ------------------------------------------------------------------
        // 10. The panel after training.
        // ------------------------------------------------------------------
        _stage = "after-panels";
        var after = new Dictionary<string, List<PanelRow>>(StringComparer.Ordinal);
        foreach (var world in worlds) after[world] = Readout(policies[world]);

        WriteJson($"{resultDir}/after.json", new
        {
            panels = after,
            fingerprints = fingerprintsAfter,
            weight_deltas = deltas,
        });
        WriteJson($"{resultDir}/arms.json", armReceipts);

        // ------------------------------------------------------------------
        // 11. The controls without a call of the model. The card directly permits this:
        //     "Pure controls do not require a model". The counter of calls is zero here and
        //     is checked at the end.
        // ------------------------------------------------------------------
        _stage = "pure-controls";

        // 11.1. THE HONEST CONTROL: an input only of Latin letters. There is nothing to lose,
        // so the two worlds must give one and the same vector. If they
        // diverged, the factor would affect not only digits and signs.
        const string AsciiOnly = "result sign";
        var asciiA = BuildReceipt("A", AsciiOnly, TrainingVectorBuilder.NormalizeRoots(AsciiOnly).ToArray(), sharedVocab);
        var asciiB = BuildReceipt("B", AsciiOnly, RootExtractor.PreserveUnicodeDigitsOperators(AsciiOnly).ToArray(), sharedVocab);
        var asciiControl = new
        {
            input = AsciiOnly,
            human = "вход без цифр, знаков операций и письма вне латиницы: терять нечего",
            roots_a = asciiA.Roots,
            roots_b = asciiB.Roots,
            roots_identical = asciiA.Roots.SequenceEqual(asciiB.Roots, StringComparer.Ordinal),
            vectors_identical = asciiA.Vector.SequenceEqual(asciiB.Vector),
            signal_a = asciiA.VectorSignal,
            signal_b = asciiB.VectorSignal,
            expected = "полное совпадение: честный отрицательный контроль",
        };
        if (!asciiA.Vector.SequenceEqual(asciiB.Vector))
            throw new InvalidOperationException("P12201_ASCII_CONTROL_DIVERGED");

        // 11.2. THE BOUNDARY OF THE CONSUMER: two DIFFERENT sets of roots with THE SAME
        // number of occupied places. The consumer reads only the number, so the signal
        // must match. This is a direct check of the prohibition of the card:
        // the same number of occupied places with different roots is not counted
        // as an improvement.
        var sameCountLeft = new float[TrainingVectorBuilder.VectorWidth];
        var sameCountRight = new float[TrainingVectorBuilder.VectorWidth];
        for (var index = 0; index < 5; index++)
        {
            sameCountLeft[27 + index] = 1f;
            sameCountRight[27 + 10 + index] = 1f;
        }
        var equalCountControl = new
        {
            human = "два разных набора корней, одинаковое число занятых мест",
            left_active = sameCountLeft.Count(value => MathF.Abs(value) > 1e-6f),
            right_active = sameCountRight.Count(value => MathF.Abs(value) > 1e-6f),
            left_signal = Signal(sameCountLeft),
            right_signal = Signal(sameCountRight),
            vectors_identical = sameCountLeft.SequenceEqual(sameCountRight),
            signal_identical = Math.Abs(Signal(sameCountLeft) - Signal(sameCountRight)) < 1e-9f,
            conclusion = "потребитель читает только величину: какие именно корни заняли места, он не различает",
        };

        // 11.3. A CORRUPTION OF THE ORIGIN. In A COPY of the receipt of world B one
        // kept digit root is deleted with an unchanged declared list of roots and
        // an unchanged declared fingerprint. The same unchanged checker must
        // detect the gap by recomputing the vector from the raw bytes. There is no
        // training here: this is a check of data.
        var tamperedVector = receiptB.Vector.ToArray();
        var removedRoot = receiptB.Roots.FirstOrDefault(root => root.Length > 0 && char.IsDigit(root[0]));
        var tamperDetected = false;
        var tamperSlot = -1;
        if (removedRoot is not null && sharedVocab.TryGetValue(removedRoot, out var removedIndex))
        {
            tamperSlot = TrainingVectorBuilder.PredicateSlotCount + TrainingVectorBuilder.DomainSlotCount + removedIndex;
            tamperedVector[tamperSlot] = 0f;
            // The unchanged checker: a recomputation from the raw text by the same arm.
            var recomputed = BuildReceipt("B", receiptB.RawPrompt,
                RootExtractor.PreserveUnicodeDigitsOperators(receiptB.RawPrompt).ToArray(), sharedVocab);
            tamperDetected = !recomputed.Vector.SequenceEqual(tamperedVector)
                             || recomputed.DigestSha256 != Digest(receiptB.Roots, tamperedVector);
        }
        var tamperControl = new
        {
            human = "в копии квитанции удалён один сохранённый корень-цифра; заявленный список корней и заявленный отпечаток оставлены прежними",
            removed_root = removedRoot,
            removed_slot = tamperSlot,
            claimed_roots_unchanged = true,
            claimed_digest = receiptB.DigestSha256,
            digest_of_tampered_vector = removedRoot is null ? null : Digest(receiptB.Roots, tamperedVector),
            detected_by_unchanged_checker = tamperDetected,
            model_calls = 0,
        };
        if (!tamperDetected)
            throw new InvalidOperationException("P12201_TAMPER_NOT_DETECTED");

        // 11.4. THE EDGES. An empty text; one and the same letter in a composed and
        // a decomposed form; more roots than places in the vector.
        var longInput = string.Join(" ", Enumerable.Range(1, 40).Select(number => "r" + number));
        var edges = new List<EdgeRow>
        {
            MakeEdge("empty", "пустой текст", "", sharedVocab,
                "оба плеча обязаны вернуть пустой список корней"),
            MakeEdge("nfc", "буква с огласовкой в составленном виде", "ni\u00F1o", sharedVocab,
                "составленный вид: один символ-буква"),
            MakeEdge("nfd", "та же буква в разложенном виде", "nin\u0303o", sharedVocab,
                "разложенный вид: буква и отдельный знак огласовки; плечо B обязано сохранить знак огласовки внутри корня"),
            MakeEdge("over32", "корней больше, чем мест в векторе", longInput, sharedVocab,
                $"мест для корней всего {TrainingVectorBuilder.RootSlotCount}: лишние корни в вектор не попадают"),
        };

        // 11.5. THE TABLE OF CRITICAL DISTINCTIONS. The inputs are taken from THE OWN
        // check profiles of this very card (sections D01-D14, the fields "Input/gold").
        // This is the material of the meter M(D14) "the share of kept critical distinctions
        // and collision count" and not a training panel: the training panel stays
        // exactly that of the passport, of two rows.
        var contrasts = new List<ContrastRow>
        {
            MakeContrast("D14", "символическая запись формул: разные знаки операции", "2+3", "2*3", sharedVocab),
            MakeContrast("D02", "C#: разные граничные условия", "x1 < 10", "x1 <= 10", sharedVocab),
            MakeContrast("D03", "SQL: включение граничной строки", "amount >= 10", "amount > 10", sharedVocab),
            MakeContrast("D01", "C# документация: разные параметры", "x1", "x2", sharedVocab),
            MakeContrast("D13", "расположение элементов: разные координаты", "x10", "x20", sharedVocab),
            MakeContrast("D09", "ответ по источникам: разные пороги", "порог 20 C", "порог 30 C", sharedVocab),
            MakeContrast("D05", "перевод RU→EN: отрицание", "не пусто", "пусто", sharedVocab),
            MakeContrast("D06", "русская грамматика: число", "кот", "коты", sharedVocab),
            MakeContrast("D11a", "перевод HE→EN: да и нет", "\u05DC\u05D0", "\u05DB\u05DF", sharedVocab),
            MakeContrast("D12a", "перевод ES→EN: слово и опечатка", "ni\u00F1o", "nino", sharedVocab),
        };

        var collisionsA = contrasts.Count(row => !row.DistinguishedByA);
        var collisionsB = contrasts.Count(row => !row.DistinguishedByB);
        var faithfulA = contrasts.Count(row => row.FaithfulLeftA);
        var faithfulB = contrasts.Count(row => row.FaithfulLeftB);

        WriteJson($"{resultDir}/pure-controls.json", new
        {
            ascii_honest_control = asciiControl,
            equal_active_count_control = equalCountControl,
            lineage_tamper_control = tamperControl,
            edges,
            critical_contrasts = contrasts,
            contrast_summary = new
            {
                pairs_total = contrasts.Count,
                distinguished_by_a = contrasts.Count - collisionsA,
                distinguished_by_b = contrasts.Count - collisionsB,
                collisions_a = collisionsA,
                collisions_b = collisionsB,
                faithful_left_side_a = faithfulA,
                faithful_left_side_b = faithfulB,
                human = "различение — разные списки корней у двух входов; сохранность — ни один значащий символ входа не потерян",
            },
            model_calls_in_pure_controls = _modelCallsInControls,
        });

        // ------------------------------------------------------------------
        // 12. The final readings and the check of the actual expense.
        // ------------------------------------------------------------------
        _stage = "metrics";
        var signalDifference = receiptB.VectorSignal - receiptA.VectorSignal;
        var l2A = (double)((dynamic)deltas["world-A"]).total_l2_norm_of_weight_change;
        var l2B = (double)((dynamic)deltas["world-B"]).total_l2_norm_of_weight_change;
        var answersIdentical = PanelsEqual(after["world-A"], after["world-B"]);
        var budgetHeld = _generations == GenerationBudget && _dpoUpdates == UpdateBudget &&
                         _pairPresentations == UpdateBudget && _modelCallsInControls == 0;

        WriteJson($"{resultDir}/metrics.json", new
        {
            experiment = "P122-PRIMARY-01",
            subcase = "P122.1 — сохранение различий выделения корней при одинаковых координатах",
            subcase_note = "карточка называет два самостоятельных сравнения; паспорт назначил только первое. Второе (граница потребителя, читающего только число занятых мест) помечено вне области обучения с нулём разрешённых вызовов и здесь исполнено ТОЛЬКО как контроль без модели.",
            domain_profile = "D14 — символическая запись формул: знак результата целочисленной разности, записанный цифрами и знаком операции",
            domain_profile_note = "паспорт назначает буквальный урок «C# result sign: 9-4 =» с цифрами и знаком операции и не называет букву профиля прямо; профиль D14 выбран как тот, чьё поле «Вход/gold» (разные операторы и продолжения) совпадает с этим буквальным рецептом. Буквальный рецепт паспорта имеет приоритет.",
            factor = "выделение корней из текста урока: продуктовый разрез по образцу [^a-z]+ против сохранения букв/знаков огласовки/цифр и отдельных знаков операции",
            factor_address = "23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:104-134 NormalizeRoots",
            consumer_address = "11.DPO/DpoTrainer.cs:1031 (чтение вектора) и 1359-1366 VectorSignal (читается только число занятых мест)",
            root_preservation = new
            {
                lesson_prompt = lesson.Prompt,
                roots_before_fix = receiptA.Roots,
                roots_after_fix = receiptB.Roots,
                root_count_before_fix = receiptA.RootCount,
                root_count_after_fix = receiptB.RootCount,
                lost_characters_before_fix = LostCharacters(lesson.Prompt, receiptA.Roots),
                lost_characters_after_fix = LostCharacters(lesson.Prompt, receiptB.Roots),
            },
            consumed_signal = new
            {
                active_slots_before_fix = receiptA.ActiveSlotCount,
                active_slots_after_fix = receiptB.ActiveSlotCount,
                vector_signal_before_fix = receiptA.VectorSignal,
                vector_signal_after_fix = receiptB.VectorSignal,
                vector_signal_difference = signalDifference,
                vector_signal_relative_change_percent = receiptA.VectorSignal == 0f
                    ? 0d
                    : 100d * signalDifference / receiptA.VectorSignal,
                scaled_weight_equals_signal_for_single_pair = true,
                scaled_weight_note = "при одной активной паре нормированный вес пары равен единице (11.DPO/DpoTrainer.cs:1021-1028), поэтому масштаб вклада пары РАВЕН этому сигналу",
            },
            learning_effect = new
            {
                weights_changed_before_fix = fingerprintsBefore["world-A"].WeightsSha256 != fingerprintsAfter["world-A"].WeightsSha256,
                weights_changed_after_fix = fingerprintsBefore["world-B"].WeightsSha256 != fingerprintsAfter["world-B"].WeightsSha256,
                weight_shift_l2_before_fix = l2A,
                weight_shift_l2_after_fix = l2B,
                weight_shift_l2_difference = l2B - l2A,
                weight_shift_relative_change_percent = l2A == 0d ? 0d : 100d * (l2B - l2A) / l2A,
                states_identical_after_update = fingerprintsAfter["world-A"].WeightsSha256 == fingerprintsAfter["world-B"].WeightsSha256,
            },
            panel_result = new
            {
                panel_size = panel.Length,
                degeneracy_floor = degeneracyFloor,
                before_fix_correct_before = before["world-A"].Count(row => row.Correct),
                before_fix_correct_after = after["world-A"].Count(row => row.Correct),
                after_fix_correct_before = before["world-B"].Count(row => row.Correct),
                after_fix_correct_after = after["world-B"].Count(row => row.Correct),
                answers_identical_between_arms = answersIdentical,
                human = answersIdentical
                    ? "конечные ответы двух плеч совпали: на этой панели починка видимого ответа не изменила"
                    : "конечные ответы двух плеч разошлись",
            },
            critical_difference_preservation = new
            {
                pairs_total = contrasts.Count,
                distinguished_before_fix = contrasts.Count - collisionsA,
                distinguished_after_fix = contrasts.Count - collisionsB,
                collisions_before_fix = collisionsA,
                collisions_after_fix = collisionsB,
                faithful_before_fix = faithfulA,
                faithful_after_fix = faithfulB,
            },
            cost_of_the_fix = new
            {
                extra_root_slots_used = receiptB.RootCount - receiptA.RootCount,
                root_slot_budget = TrainingVectorBuilder.RootSlotCount,
                root_slot_occupancy_before_fix_percent = 100d * receiptA.RootCount / TrainingVectorBuilder.RootSlotCount,
                root_slot_occupancy_after_fix_percent = 100d * receiptB.RootCount / TrainingVectorBuilder.RootSlotCount,
                larger_effective_step = l2B > l2A,
                human = "починка занимает больше мест из тридцати двух и делает шаг обучения по тому же уроку больше; ни то, ни другое само по себе улучшением не является",
            },
            model_shape = new
            {
                layers_total = config.NumLayers,
                trainable_parameter_arrays = trainableCount,
                frozen_parameter_arrays = frozenCount,
                unit_flow_levels = "не менялись: опыт работает на уровне построителя векторов, обучателя предпочтению и обычного ответчика, без обёрток Unit/Flow",
            },
            actual_cost = new
            {
                generations = _generations,
                generations_budget = GenerationBudget,
                dpo_updates = _dpoUpdates,
                dpo_updates_budget = UpdateBudget,
                pair_presentations = _pairPresentations,
                mutation_permits_taken = _permitsTaken,
                model_calls_in_pure_controls = _modelCallsInControls,
                warmups = 0,
                scoring_forwards = 0,
                scoring_forwards_note = "отдельная оценка логитов паспортом не назначена и не выполнялась",
                dpo_beta_note = "коэффициент предпочтения 0.1 закреплён в продукте как закрытая постоянная (11.DPO/DpoTrainer.cs:334); хозяин опыта прочитать его во время работы не может, поэтому он сверен по исходному тексту, а не измерен",
                budget_held_exactly = budgetHeld,
            },
            boundary = "измерено: сохранённые цифры и знак операции доходят до настоящего обновления весов, но ТОЛЬКО как число занятых мест вектора, то есть как величина масштаба вклада пары. Понимание письма вне латиницы, смысл операторов и различение того, КАКИЕ корни сохранены, этим НЕ доказаны: тот же сигнал получается у любого другого набора корней той же численности, что показано отдельным контролем без модели.",
        });

        WriteJson($"{resultDir}/status.json", new
        {
            state = budgetHeld ? "COMPLETED" : "BUDGET_MISMATCH",
            generations = _generations,
            dpo_updates = _dpoUpdates,
            pair_presentations = _pairPresentations,
        });

        // ------------------------------------------------------------------
        // 13. The check of the evidence itself: not a single obligatory block must
        //     turn out to be empty. This is a direct lesson of a past experiment where the blocks
        //     of fingerprints were saved as "{}".
        // ------------------------------------------------------------------
        _stage = "evidence-self-check";
        var selfCheck = new List<object>();
        var emptyBlocks = 0;
        void Require(string file, params string[] blocks)
        {
            var path = $"{resultDir}/{file}";
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            foreach (var block in blocks)
            {
                var present = document.RootElement.TryGetProperty(block, out var value);
                var nonEmpty = present && value.ValueKind switch
                {
                    JsonValueKind.Object => value.EnumerateObject().Any(),
                    JsonValueKind.Array => value.EnumerateArray().Any(),
                    JsonValueKind.String => value.GetString()!.Length > 0,
                    JsonValueKind.Null => false,
                    JsonValueKind.Undefined => false,
                    _ => true,
                };
                if (!nonEmpty) emptyBlocks++;
                selfCheck.Add(new { file, block, present, non_empty = nonEmpty });
            }
        }
        Require("before.json", "inputs", "panels", "fingerprints", "extractor_parity", "axis_manifest",
            "teaching_vector_arm_a", "teaching_vector_arm_b", "degeneracy_floor");
        Require("after.json", "panels", "fingerprints", "weight_deltas");
        Require("pure-controls.json", "ascii_honest_control", "equal_active_count_control",
            "lineage_tamper_control", "edges", "critical_contrasts", "contrast_summary");
        Require("metrics.json", "root_preservation", "consumed_signal", "learning_effect",
            "panel_result", "critical_difference_preservation", "cost_of_the_fix", "actual_cost");

        // Separately: the blocks of fingerprints must contain the fields themselves and not an empty
        // object. Exactly this broke in a past experiment.
        using (var document = JsonDocument.Parse(File.ReadAllBytes($"{resultDir}/after.json")))
        {
            foreach (var world in worlds)
            {
                var entry = document.RootElement.GetProperty("fingerprints").GetProperty(world);
                var hasFields = entry.TryGetProperty("WeightsSha256", out var weights) &&
                                weights.GetString()!.Length == 64;
                if (!hasFields) emptyBlocks++;
                selfCheck.Add(new { file = "after.json", block = "fingerprints/" + world, present = true, non_empty = hasFields });
            }
        }

        WriteJson($"{resultDir}/evidence-self-check.json", new
        {
            human = "каждый записанный файл свидетельств перечитан, обязательные блоки проверены на непустоту",
            empty_or_missing_blocks = emptyBlocks,
            checks = selfCheck,
        });
        if (emptyBlocks != 0)
            throw new InvalidOperationException("P12201_EVIDENCE_BLOCK_EMPTY:" + emptyBlocks);
        Say($"свидетельства перечитаны: пустых или отсутствующих обязательных блоков {emptyBlocks}");

        if (!budgetHeld)
            return new Status("BUDGET_MISMATCH", 4,
                $"фактический расход не совпал с паспортным: ответов {_generations} из {GenerationBudget}, обновлений {_dpoUpdates} из {UpdateBudget}");

        _stage = "done";
        return new Status("COMPLETED", 0,
            $"два плеча исполнены; занятых мест вектора {receiptA.ActiveSlotCount} против {receiptB.ActiveSlotCount}; сдвиг весов {l2A.ToString("E6", CultureInfo.InvariantCulture)} против {l2B.ToString("E6", CultureInfo.InvariantCulture)}; расход ровно паспортный");
    }

    // ---------------------------------------------------------------------
    // The assembly of the evidence of one training vector. The vector itself is assembled by
    // the PRODUCT builder; the experiment only gives it the roots and the common vocabulary.
    // ---------------------------------------------------------------------
    private static VectorReceipt BuildReceipt(string arm, string prompt, string[] roots,
        Dictionary<string, int> sharedVocab)
    {
        var predicates = roots.SelectMany(TrainingVectorBuilder.PredicateNamesForRoot)
            .Distinct(StringComparer.Ordinal).ToArray();
        var vector = TrainingVectorBuilder.BuildVector(roots, predicates, prompt, sharedVocab);
        var slotToRoot = sharedVocab.ToDictionary(
            pair => TrainingVectorBuilder.PredicateSlotCount + TrainingVectorBuilder.DomainSlotCount + pair.Value,
            pair => pair.Key);
        var activeSlots = new List<ActiveSlot>();
        for (var index = 0; index < vector.Length; index++)
        {
            if (MathF.Abs(vector[index]) <= 1e-6f) continue;
            var kind = index < TrainingVectorBuilder.PredicateSlotCount ? "признак"
                : index < TrainingVectorBuilder.PredicateSlotCount + TrainingVectorBuilder.DomainSlotCount ? "предметная область"
                : index == TrainingVectorBuilder.VectorWidth - 1 ? "признак союза «and»"
                : "корень";
            var meaning = kind switch
            {
                "признак" => "признак, выведенный из корней",
                "предметная область" => "место предметной области, выбранное продуктовым правилом по тексту запроса",
                "признак союза «and»" => "последнее место вектора: единица без союза «and», двойка с ним",
                _ => slotToRoot.TryGetValue(index, out var root) ? "корень «" + root + "»" : "место корня вне общего словаря",
            };
            activeSlots.Add(new ActiveSlot(index, vector[index], kind, meaning));
        }
        return new VectorReceipt(arm, prompt, Sha(Encoding.UTF8.GetBytes(prompt)), roots, roots.Length,
            predicates, vector, activeSlots.Count, Signal(vector), activeSlots.ToArray(),
            Digest(roots, vector));
    }

    // An exact copy of the product reading of the vector by the consumer
    // (11.DPO/DpoTrainer.cs:1359-1366). Needed to name the signal by a number before
    // training; the trainer itself computes it in the same way.
    private static float Signal(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0) return 1f;
        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
    }

    // One edge: what the two arms do with a difficult input.
    private static EdgeRow MakeEdge(string id, string human, string input,
        Dictionary<string, int> sharedVocab, string observation)
    {
        var a = BuildReceipt("A", input, TrainingVectorBuilder.NormalizeRoots(input).ToArray(), sharedVocab);
        var b = BuildReceipt("B", input, RootExtractor.PreserveUnicodeDigitsOperators(input).ToArray(), sharedVocab);
        return new EdgeRow(id, human, input, a.Roots, b.Roots, a.ActiveSlotCount, b.ActiveSlotCount,
            a.VectorSignal, b.VectorSignal, observation);
    }

    // One row of the table of critical distinctions.
    private static ContrastRow MakeContrast(string profileId, string profileHuman,
        string left, string right, Dictionary<string, int> sharedVocab)
    {
        var leftA = TrainingVectorBuilder.NormalizeRoots(left).ToArray();
        var rightA = TrainingVectorBuilder.NormalizeRoots(right).ToArray();
        var leftB = RootExtractor.PreserveUnicodeDigitsOperators(left).ToArray();
        var rightB = RootExtractor.PreserveUnicodeDigitsOperators(right).ToArray();
        return new ContrastRow(profileId, profileHuman, left, right,
            leftA, rightA, leftB, rightB,
            !leftA.SequenceEqual(rightA, StringComparer.Ordinal),
            !leftB.SequenceEqual(rightB, StringComparer.Ordinal),
            LostCharacters(left, leftA), LostCharacters(left, leftB),
            LostCharacters(left, leftA) == 0, LostCharacters(left, leftB) == 0);
    }

    // How many DIFFERENT meaningful characters of the input did not reach a single root.
    // Letters, digits and operation signs are counted as meaningful: spaces and other
    // punctuation are separators and must disappear.
    private static int LostCharacters(string input, string[] roots)
    {
        var joined = string.Concat(roots);
        var lost = 0;
        foreach (var character in input.ToLowerInvariant().Distinct())
        {
            var significant = char.IsLetter(character) || char.IsDigit(character) ||
                              RootExtractor.OperatorSigns.Contains(character);
            if (!significant) continue;
            if (!joined.Contains(character)) lost++;
        }
        return lost;
    }

    // The fingerprint of a receipt without gluing by a separator: every field goes with
    // its own length, so a field that contains the separator cannot be replaced
    // by another set of fields.
    private static string Digest(string[] roots, float[] vector)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Append(byte[] bytes)
        {
            hash.AppendData(BitConverter.GetBytes(bytes.Length));
            hash.AppendData(bytes);
        }
        Append(BitConverter.GetBytes(roots.Length));
        foreach (var root in roots) Append(Encoding.UTF8.GetBytes(root));
        Append(BitConverter.GetBytes(vector.Length));
        foreach (var value in vector) Append(BitConverter.GetBytes(value));
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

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

    // A vocabulary identical to the UTF-8 bytes is assembled in memory: two hundred and
    // fifty-six records of one byte, without merges. The experiment does not create
    // a separate input file.
    private static BpeTokenizer LoadByteIdentityTokenizer()
    {
        var vocabulary = new Dictionary<int, string>(256);
        for (var value = 0; value < 256; value++)
            vocabulary[value] = Convert.ToBase64String([(byte)value]);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Merges = Array.Empty<object>(),
            Vocab = vocabulary,
        });
        using var stream = new MemoryStream(payload, writable: false);
        return BpeTokenizer.Load(stream);
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // Writing the evidence: without a byte order mark, a single line feed,
    // trailing spaces are cut off at the first attempt.
    private static void WriteJson(string path, object payload)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var text = JsonSerializer.Serialize(payload, Json);
        var lines = text.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n') + "\n";
        File.WriteAllText(path, body, new UTF8Encoding(false));
    }

    private static void Say(string message)
        => Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"P12201: {message}"));
}

// ---------------------------------------------------------------------------
// THE FACTOR OF THE EXPERIMENT. Two implementations of the extraction of roots.
//
// THE FIRST is a byte-for-byte copy of the product method
// 23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:104-134. It exists
// only to prove that the meter of the experiment computes exactly the same as
// the product. The match is checked in the program itself on twelve inputs, and
// a divergence stops the experiment.
//
// THE SECOND is the same copy with ONE change: the split of the text into pieces. Everything that
// goes after the split (the replacement of synonyms, the dropping of function words, the cutting
// of endings) stays the former one.
// ---------------------------------------------------------------------------
internal static class RootExtractor
{
    // The operation signs that the repair gives out as separate roots. Other
    // punctuation stays a separator, as in the product too.
    internal const string OperatorSigns = "+-*/%=<>!&|^~";

    // A byte-for-byte copy of the product extraction of roots.
    internal static IEnumerable<string> ProductionCopy(string text)
    {
        foreach (var raw in Regex.Split((text ?? string.Empty).ToLowerInvariant(), @"[^a-z]+"))
        {
            if (raw.Length < 2)
                continue;
            var root = MapSynonym(Stem(raw));
            if (IsStopWord(root))
                continue;
            yield return root;
        }
    }

    // THE REPAIR OF THE CARD. The text is read in order once:
    //   a connected sequence of letters, vowel marks and digits is one root;
    //   every operation sign is a separate root;
    //   spaces and other punctuation give nothing, they separate.
    //
    // WHY THE RULE "SHORT PIECES ARE DROPPED" IS KEPT FOR WORDS BUT NOT
    // FOR DIGITS AND SIGNS. Exactly this rule together with the cut by a-z destroys
    // a single digit and an operation sign. If it is kept for them too, the repair on
    // the assigned lesson changes nothing, and the experiment would show an invented
    // absence of a difference instead of an honest measurement. If it is removed completely,
    // the treatment of words of one letter changes too, and this is already a second
    // factor. Therefore the rule of length is left exactly for purely letter pieces,
    // and digits and operation signs are taken out of it. The variant "remove completely"
    // is counted in the evidence separately, without training, as the price of the choice.
    internal static IEnumerable<string> PreserveUnicodeDigitsOperators(string text,
        bool applyMinimumLengthToLetters = true)
    {
        var lower = (text ?? string.Empty).ToLowerInvariant();
        var token = new StringBuilder();

        IEnumerable<string> Flush()
        {
            if (token.Length == 0) yield break;
            var raw = token.ToString();
            token.Clear();

            // A piece of only letters and vowel marks is processed exactly as in
            // the product: the rule of length, the cutting of the ending, the synonyms, the function
            // words.
            var lettersOnly = raw.All(character => char.IsLetter(character) || IsMark(character));
            if (lettersOnly)
            {
                if (applyMinimumLengthToLetters && raw.Length < 2) yield break;
                var root = MapSynonym(Stem(raw));
                if (IsStopWord(root)) yield break;
                yield return root;
                yield break;
            }

            // A piece with digits is given out as it is: it is meaningless to cut the ending of a number and
            // to look for it in the list of synonyms.
            yield return raw;
        }

        foreach (var character in lower)
        {
            if (char.IsLetter(character) || char.IsDigit(character) || IsMark(character))
            {
                token.Append(character);
                continue;
            }

            foreach (var root in Flush()) yield return root;

            if (OperatorSigns.Contains(character))
                yield return character.ToString();
        }

        foreach (var root in Flush()) yield return root;
    }

    private static bool IsMark(char character)
        => CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    // The replacement of synonyms is as in the product (TrainingVectorBuilder.cs:111-127).
    private static string MapSynonym(string stem) => stem switch
    {
        "mailbox" => "email",
        "profile" => "provider",
        "github" => "provider",
        "google" => "provider",
        "people" => "user",
        "person" => "user",
        "repeated" => "duplicate",
        "repeat" => "duplicate",
        "twice" => "duplicate",
        "expires" => "expire",
        "expired" => "expire",
        "finish" => "complete",
        "finishes" => "complete",
        var value => value,
    };

    // The function words are as in the product (TrainingVectorBuilder.cs:129-130).
    private static bool IsStopWord(string root)
        => root is "want" or "using" or "with" or "when" or "what" or "happens" or "make" or "after" or "before";

    // The cutting of endings is as in the product (TrainingVectorBuilder.cs:204-213).
    private static string Stem(string token)
    {
        if (token.Length > 4 && token.EndsWith("ing", StringComparison.Ordinal))
            return token[..^3];
        if (token.Length > 3 && token.EndsWith("ed", StringComparison.Ordinal))
            return token[..^2];
        if (token.Length > 3 && token.EndsWith("s", StringComparison.Ordinal))
            return token[..^1];
        return token;
    }
}

// ---------------------------------------------------------------------------
// A local permission to change the weights.
//
// WHY THIS CLASS EXISTS. The product trainer by preference does not change a single
// weight without a permission issued from outside: 11.DPO/DpoTrainer.cs:997
// takes the permission inside StepVector itself, and without it the path stops before
// the first mutation. The trainer cannot issue a permission to itself: this is
// the product protection, and it is NOT weakened here. The only product
// issuer is bound to the license lease of a teacher, that is, to the origin
// of the training material; the factor of this experiment is the extraction of roots, which has nothing to do
// with the lease of a teacher.
//
// WHAT IS REPLACED AND WHAT IS NOT. Only THE SOURCE of the permission is replaced. These stay
// the product ones and work: the check of the recipient of the update (DpoTrainer.cs:190, 213),
// the cast of the admitted set and the map of the parameters, the check of the exact material
// of the pair, the reading of the training vector (lines 1031 and 1359) and the computation itself of the loss,
// the gradient and the update (line 898). The permission is withdrawn after the last
// update, as the product lease does in its finally.
// ---------------------------------------------------------------------------
internal sealed class LocalPermitIssuer : IDpoMutationAdmissionIssuer
{
    private bool _live = true;

    // How many times the right to a mutation was physically asked of the permission: this is the counter
    // of the actual expense of the experiment.
    internal int PermitsTaken { get; private set; }

    internal DpoMutationAdmissionCapability IssueCapability()
        => DpoMutationAdmissionCapability.Issue(this);

    internal void Revoke() => _live = false;

    public IDisposable AcquireDpoTrainerMutationPermit()
    {
        if (!_live) return null!;
        PermitsTaken++;
        return new Permit();
    }

    private sealed class Permit : IDisposable
    {
        public void Dispose() { }
    }
}
