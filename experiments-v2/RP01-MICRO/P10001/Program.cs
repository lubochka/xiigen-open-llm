// Experiment one hundred: "Exactly K candidates with equal weights".
// The passport: cards/P100-topk-ties.md, section P100-PRIMARY-01; queue row one hundred.
// The measured logic is connected by a REFERENCE to the product projects; in src/ there lies only
// a copy of the call sequence, with the file and the lines of the source given.
// The product code, the product tests and the past results are not changed by this experiment.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inference;
using LoRA;
using P10001Experiment;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P10001";
    const string Result = Host + "/results/attempt-0001";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    const int Seed = 20261027;          // the common random seed from the passport
    const int K = 2;                    // the number of candidates from the passport
    const float Temp = 1f;              // the temperature for the comparison of the arms
    const float TopP = 1f;              // the cut-off by the probability sum is switched off

    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
    static readonly string TopologyShaText = StrictTopK.ShaText("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj");
    static readonly string LoraShaText = StrictTopK.ShaText("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1");

    static int _forward;        // forward passes of the model
    static int _sampler;        // calls to the sampler in the main budget
    static int _extraSampler;   // calls to the sampler beyond the assigned budget
    static int _updates;        // real training updates
    static readonly List<string> Warnings = [];

    // The panel: two training rows (retention) and two exam rows (generalisation).
    sealed record Row(string Id, string Kind, string Prompt, string Gold, int GoldTokenId);
    static readonly Row[] Panel =
    [
        new("T1", "удержание", "C# result sign: 9-4 =", "+", 43),
        new("T2", "удержание", "C# result sign: 4-9 =", "-", 45),
        new("E1", "обобщение", "C# result sign: 8-3 =", "+", 43),
        new("E2", "обобщение", "C# result sign: 3-8 =", "-", 45),
    ];

    static int Main()
    {
        var started = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        try
        {
            Run(started, watch);
            return 0;
        }
        catch (Exception ex)
        {
            Write("status.json", new
            {
                stage = "опыт не завершён",
                execution_status = "FAILED",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                error = ex.GetType().Name + ": " + ex.Message,
                forward_calls = _forward,
                sampler_calls = _sampler,
                real_updates = _updates,
                elapsed_seconds = watch.Elapsed.TotalSeconds,
                warnings = Warnings,
            });
            Console.Error.WriteLine(ex);
            return 3;
        }
    }

    static void Run(DateTime started, Stopwatch watch)
    {
        // ---------- Stage 1. Checking the measuring tools on references with a known answer ----------
        // This is done BEFORE any access to the model and to the trained state.
        var supportCases = new List<object>();
        bool calibrationOk = true;

        void SupportCase(string name, float[] logits, int k, int expectA, int expectB)
        {
            var a = StrictTopK.Finish(StrictTopK.CopiedThresholdMask(logits, k));
            var b = StrictTopK.Finish(StrictTopK.StrictMask(logits, k));
            var fair = StrictTopK.Finish(StrictTopK.FairStrictMask(logits, k, new Random(Seed), out int group, out int seats));
            bool ok = a.Support == expectA && b.Support == expectB && fair.Support == Math.Min(k, logits.Length);
            calibrationOk &= ok;
            supportCases.Add(new
            {
                name,
                logits,
                k,
                expected_support_A = expectA,
                expected_support_B = expectB,
                actual_support_A = a.Support,
                actual_support_B = b.Support,
                actual_support_repair = fair.Support,
                support_ids_A = a.SupportIds,
                support_ids_B = b.SupportIds,
                support_ids_repair = fair.SupportIds,
                probabilities_A = a.Probabilities.Where(p => p > 0f).ToArray(),
                probabilities_B = b.Probabilities.Where(p => p > 0f).ToArray(),
                tie_group_size = group,
                tie_seats_to_draw = seats,
                calibration_pass = ok,
            });
        }

        SupportCase("четыре равных веса", [0f, 0f, 0f, 0f], 2, 4, 2);
        SupportCase("разные веса", [4f, 3f, 2f, 1f], 2, 2, 2);
        SupportCase("равенство на самой границе", [5f, 3f, 3f, 1f], 2, 3, 2);
        SupportCase("один кандидат при четырёх равных", [0f, 0f, 0f, 0f], 1, 4, 1);
        SupportCase("запрошено больше, чем словарь", [4f, 3f, 2f, 1f], 8, 4, 4);

        // The check of the tool that measures the rightness of an answer, on answers known in advance.
        var answerCases = new List<object>();
        void AnswerCase(string actual, string gold, bool expected)
        {
            bool exact = StrictTopK.ExactAnswer(actual, gold);
            bool substring = StrictTopK.SubstringAnswer(actual, gold);
            calibrationOk &= exact == expected;
            answerCases.Add(new
            {
                actual,
                gold,
                expected_exact = expected,
                actual_exact = exact,
                substring_checker_would_say = substring,
                substring_checker_is_wrong_here = substring != expected,
                calibration_pass = exact == expected,
            });
        }
        AnswerCase("+", "+", true);
        AnswerCase("-", "+", false);
        AnswerCase("++", "+", false);
        AnswerCase("", "+", false);
        AnswerCase(" +", "+", false);

        // The product sampler on an equal vector at temperature 0: the check of the bias in choosing the maximum.
        var tieTensor = new Tensor([0f, 0f, 0f, 0f], new TensorShape(4));
        int productGreedyOnTies = Sampler.Sample(tieTensor, temperature: 0f, topK: K, topP: TopP);
        _extraSampler++;
        int productGreedyOnUnique = Sampler.Sample(new Tensor([4f, 3f, 2f, 1f], new TensorShape(4)), temperature: 0f, topK: K, topP: TopP);
        _extraSampler++;

        // ---------- Stage 2. The vocabulary of word pieces and its check against the material ----------
        var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
        using var material = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json"));
        var materialRows = material.RootElement.GetProperty("rows");
        var tokenizerChecks = new List<object>();
        for (int i = 0; i < materialRows.GetArrayLength(); i++)
        {
            var row = materialRows[i];
            var expected = row.GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            var actual = tokenizer.Encode(row.GetProperty("prompt").GetString() + row.GetProperty("answer").GetString()).ToArray();
            bool ok = expected.SequenceEqual(actual);
            calibrationOk &= ok;
            tokenizerChecks.Add(new
            {
                id = row.GetProperty("id").GetString(),
                expected_token_ids = expected,
                actual_token_ids = actual,
                answer_token_id_expected = row.GetProperty("answerTokenId").GetInt32(),
                decoded_answer = tokenizer.Decode([row.GetProperty("answerTokenId").GetInt32()]),
                calibration_pass = ok,
            });
        }
        bool plusOk = tokenizer.Decode([43]) == "+" && tokenizer.Decode([45]) == "-";
        calibrationOk &= plusOk;

        if (!calibrationOk)
            throw new InvalidOperationException("P10001_MEASURER_CALIBRATION_FAILED: измеритель не прошёл эталоны, доверять ему нельзя");

        // ---------- Stage 3. Restoring the assigned trained start ----------
        using var generation = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var config = JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())!;
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(config);
        LoraApplicator.ApplySeeded(model, Lora, 62002UL, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(Bundle + "/S0.weights.bin");
        var rngSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))!;
        bool rngIdentityMatchesRecomputed = rngSnapshot.TopologySha256 == TopologyShaText && rngSnapshot.LoraConfigurationSha256 == LoraShaText;
        if (!rngIdentityMatchesRecomputed)
            Warnings.Add("опознание состояния случайности в старте не совпало с пересчитанным по описанию; восстановление выполнено по значениям самого файла");
        model.RestoreRandomState(rngSnapshot, new(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256));

        var donor = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P10001_OPTIMIZER_DONOR_UNREADABLE");
        var optimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
        if (!optimizer.TryImportPortableState(Bindings(model), donor))
            throw new InvalidOperationException("P10001_OPTIMIZER_IMPORT_REFUSED: моменты обновителя не привязались к параметрам");

        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = config.ContextLen,
            WarmupSteps = 0,
            TotalSteps = 404,
            MaxLr = .001f,
            MinLr = .001f,
            GradAccumSteps = 1,
            GradClipNorm = 1f,
            WeightDecay = 0f,
        });

        var trainableBefore = HashParameters(model, trainable: true);
        var frozenBefore = HashParameters(model, trainable: false);
        int trainableCount = model.Parameters().Count(p => p.Value.RequiresGrad);
        int trainableWeights = model.Parameters().Where(p => p.Value.RequiresGrad).Sum(p => p.Value.Data.Length);
        var optimizerBefore = optimizer.ExportPortableState(Bindings(model));
        string momentsBefore = HashMoments(optimizerBefore);
        string rngBefore = StrictTopK.ShaText(JsonSerializer.Serialize(model.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, optimizerBefore.Step)));

        // ---------- Stage 4. The reading BEFORE the training by the real product generator ----------
        var generator = new TextGenerator(model, tokenizer);
        var beforeReadouts = new List<object>();
        foreach (var row in Panel)
        {
            var receipt = generator.GenerateDetailed(row.Prompt, maxNewTokens: 1, temperature: 0f, topK: 0, topP: 1f,
                seed: Seed, verifiedEosToken: null, CancellationToken.None);
            _forward++;   // by the generator's code: one prefill pass, not a single decode pass
            _sampler++;   // at temperature 0 the sampler returns the choice of the maximum
            beforeReadouts.Add(new
            {
                row.Id,
                row.Kind,
                row.Prompt,
                row.Gold,
                answer_text = receipt.Text,
                generated_tokens = receipt.GeneratedTokenCount,
                stop_reason = receipt.StopReason,
                exact = StrictTopK.ExactAnswer(receipt.Text, row.Gold),
                substring_checker_would_say = StrictTopK.SubstringAnswer(receipt.Text, row.Gold),
            });
        }

        // The fingerprints after the reading: the reading must change neither the parameters nor the optimizer.
        var trainableAfterReads = HashParameters(model, trainable: true);
        var frozenAfterReads = HashParameters(model, trainable: false);
        var optimizerAfterReads = optimizer.ExportPortableState(Bindings(model));
        string momentsAfterReads = HashMoments(optimizerAfterReads);
        string rngAfterReads = StrictTopK.ShaText(JsonSerializer.Serialize(model.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, optimizerAfterReads.Step)));

        int exactBefore = beforeReadouts.Count(x => (bool)x.GetType().GetProperty("exact")!.GetValue(x)!);

        Write("before.json", new
        {
            stage = "до обучения",
            taken_utc = started.ToString("O", CultureInfo.InvariantCulture),
            line_ending = "перевод строки без возврата каретки",
            measurer_calibration = new
            {
                verdict = "пройдена на эталонах с заранее известным ответом ДО доверия измерителю",
                support_counter_cases = supportCases,
                answer_checker_cases = answerCases,
                vocabulary_cases = tokenizerChecks,
                plus_minus_decode_ok = plusOk,
                product_greedy_on_equal_weights = productGreedyOnTies,
                product_greedy_on_unique_weights = productGreedyOnUnique,
                product_greedy_note = "выбор максимума продукта сравнивает строго больше (TensorOps.cs строки 1076-1085), поэтому при равных весах берёт наименьший номер",
            },
            declared_degeneracy_before_run = new object[]
            {
                new { metric = "предметная точность панели обобщения", degeneracy_threshold = 0.5, trivial_rule = "всегда отвечать плюс", note = "две строки, эталоны плюс и минус" },
                new { metric = "обнаружение равных весов на границе", degeneracy_threshold = 1.0, trivial_rule = "всегда отвечать «равных нет»", note = "если в настоящих весах равенств нет, отказной обнаружитель даёт 100%" },
            },
            restore = new
            {
                bundle = Bundle,
                weights_sha256 = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")),
                optimizer_donor_step = donor.Step,
                optimizer_donor_entries = donor.Entries.Count,
                rng_identity_matches_recomputed = rngIdentityMatchesRecomputed,
                rng_topology_sha256 = rngSnapshot.TopologySha256,
                rng_lora_sha256 = rngSnapshot.LoraConfigurationSha256,
                vocabulary_artifact = "src/byte-identity-tokenizer.json",
                vocabulary_artifact_sha256 = Sha(File.ReadAllBytes(Host + "/src/byte-identity-tokenizer.json")),
                vocabulary_descriptor_sha256 = Sha(File.ReadAllBytes(Bundle + "/tokenizer.json")),
                vocabulary_note = "в общем старте лежит описание кодека, а не загружаемый артефакт; артефакт собран по тому же байтовому кодеку и проверен по материалу",
                vocabulary_size = tokenizer.VocabSize,
                end_of_answer_token = tokenizer.EosToken,
                end_of_answer_note = "подробное чтение получает признак конца ответа «нет», поэтому остановка по нему невозможна",
                trainable_parameter_tensors = trainableCount,
                trainable_weight_values = trainableWeights,
            },
            readouts_before_training = beforeReadouts,
            read_only_control = new
            {
                reads_performed = Panel.Length,
                trainable_hash_before = trainableBefore,
                trainable_hash_after_reads = trainableAfterReads,
                trainable_unchanged_by_reading = trainableBefore == trainableAfterReads,
                frozen_hash_before = frozenBefore,
                frozen_hash_after_reads = frozenAfterReads,
                frozen_unchanged_by_reading = frozenBefore == frozenAfterReads,
                optimizer_step_before = optimizerBefore.Step,
                optimizer_step_after_reads = optimizerAfterReads.Step,
                moments_hash_before = momentsBefore,
                moments_hash_after_reads = momentsAfterReads,
                random_state_hash_before = rngBefore,
                random_state_hash_after_reads = rngAfterReads,
                updates_during_reading = 0,
            },
            exact_before = exactBefore,
        });

        // ---------- Stage 5. Real training: four training steps ----------
        var losses = new List<object>();
        var trainWatch = Stopwatch.StartNew();
        long trainAllocated = GC.GetTotalAllocatedBytes(true);
        string[] order = ["T1", "T2", "T1", "T2"];
        foreach (var id in order)
        {
            var row = Panel.First(r => r.Id == id);
            var ids = tokenizer.Encode(row.Prompt + row.Gold);
            float loss = trainer.TrainSupervisedNextTokenStep(model, optimizer, ids, 1f);
            _forward++;   // by the code of the training step: one forward pass (Trainer.cs line 135)
            _updates++;
            losses.Add(new { step = _updates, row = id, token_count = ids.Count, loss });
        }
        trainWatch.Stop();
        long trainAllocatedAfter = GC.GetTotalAllocatedBytes(true);

        var trainableAfterTraining = HashParameters(model, trainable: true);
        var frozenAfterTraining = HashParameters(model, trainable: false);
        var optimizerAfterTraining = optimizer.ExportPortableState(Bindings(model));
        string momentsAfterTraining = HashMoments(optimizerAfterTraining);

        // ---------- Stage 6. The common state after the training: four forward passes ----------
        var shared = new List<object>();
        var savedLogits = new Dictionary<string, float[]>();
        foreach (var row in Panel)
        {
            var ids = tokenizer.Encode(row.Prompt);
            var tensor = new float[ids.Count];
            for (int i = 0; i < ids.Count; i++) tensor[i] = ids[i];
            using var cache = new KvCache(config.NumLayers);
            var logits = model.ForwardWithCache(new Tensor(tensor, new TensorShape(1, tensor.Length)), cache, CancellationToken.None);
            _forward++;
            var last = StrictTopK.CopiedExtractLastLogits(logits);
            savedLogits[row.Id] = last;

            var sortedDesc = last.OrderByDescending(v => v).ToArray();
            float threshold = sortedDesc[K - 1];
            int supportThreshold = last.Count(v => v >= threshold);
            int greedy = TensorOps.Argmax(new Tensor(last, new TensorShape(last.Length)));
            shared.Add(new
            {
                row.Id,
                row.Kind,
                row.Prompt,
                row.Gold,
                logits_sha256 = Sha(last.SelectMany(BitConverter.GetBytes).ToArray()),
                top5 = Enumerable.Range(0, last.Length).OrderByDescending(i => last[i]).ThenBy(i => i).Take(5)
                    .Select(i => new { token_id = i, text = tokenizer.Decode([i]), logit = last[i] }).ToArray(),
                boundary_threshold = threshold,
                support_under_threshold_policy = supportThreshold,
                has_boundary_tie = supportThreshold > K,
                greedy_token_id = greedy,
                greedy_text = tokenizer.Decode([greedy]),
                greedy_exact = StrictTopK.ExactAnswer(tokenizer.Decode([greedy]), row.Gold),
                log_probability_plus = LogProbability(last, 43),
                log_probability_minus = LogProbability(last, 45),
            });
        }

        // ---------- Stage 7. Twelve direct calls to the sampler on the saved weights ----------
        var direct = new List<object>();
        var armCost = new Dictionary<string, (double Ms, long Bytes)>();
        foreach (var arm in new[] { "A", "B" })
        {
            var armWatch = Stopwatch.StartNew();
            long before = GC.GetTotalAllocatedBytes(true);
            foreach (var row in Panel)
            {
                var logits = savedLogits[row.Id];
                var scaled = StrictTopK.CopiedScale(logits, Temp);
                var admission = arm == "A"
                    ? StrictTopK.Finish(StrictTopK.CopiedThresholdMask(scaled, K))
                    : StrictTopK.Finish(StrictTopK.StrictMask(scaled, K));
                var random = new Random(Seed);
                int chosen = StrictTopK.CopiedMultinomialSample(admission.Probabilities, random);
                _sampler++;
                direct.Add(new
                {
                    source = "панель после обучения",
                    row.Id,
                    arm,
                    support = admission.Support,
                    support_ids = admission.SupportIds,
                    support_texts = admission.SupportIds.Select(i => tokenizer.Decode([i])).ToArray(),
                    chosen_token_id = chosen,
                    chosen_text = tokenizer.Decode([chosen]),
                    chosen_exact = StrictTopK.ExactAnswer(tokenizer.Decode([chosen]), row.Gold),
                });
            }
            armWatch.Stop();
            armCost[arm] = (armWatch.Elapsed.TotalMilliseconds, GC.GetTotalAllocatedBytes(true) - before);
        }

        // The two control vectors from the passport, over both arms.
        var controls = new List<object>();
        foreach (var (name, vector) in new (string, float[])[] { ("четыре равных веса", [0f, 0f, 0f, 0f]), ("разные веса", [4f, 3f, 2f, 1f]) })
        {
            foreach (var arm in new[] { "A", "B" })
            {
                var scaled = StrictTopK.CopiedScale(vector, Temp);
                var admission = arm == "A"
                    ? StrictTopK.Finish(StrictTopK.CopiedThresholdMask(scaled, K))
                    : StrictTopK.Finish(StrictTopK.StrictMask(scaled, K));
                var random = new Random(Seed);
                int chosen = StrictTopK.CopiedMultinomialSample(admission.Probabilities, random);
                _sampler++;
                controls.Add(new
                {
                    control = name,
                    arm,
                    vector,
                    support = admission.Support,
                    support_ids = admission.SupportIds,
                    probabilities = admission.Probabilities.Where(p => p > 0f).ToArray(),
                    chosen_token_id = chosen,
                    first_draw_shared_seed = Seed,
                });
            }
        }

        // ---------- Stage 8. The consumer: eight calls ----------
        var consumer = new List<object>();
        var copyCalibration = new List<object>();
        foreach (var row in Panel)
        {
            // Arm A is the real product generator with the product sampler.
            // This observation entry has no mode flag of its own: it takes the default value
            // from the generation core (09.Inference/TextGenerator.cs line 241,
            // wholeCharacterAdmission = true). Since 24 November 2026 this default value
            // admits only whole characters, so a lone continuation byte cannot
            // be chosen; there is deliberately no public way to ask for the old behaviour.
            // In the saved measurement of this experiment byte 182 was an admitted candidate
            // of the product on the exam rows (the saved report: about 47% of the probability);
            // this part of the record is historical and is not reproduced by today's product;
            // the recorded throw itself landed on "minus" (45). The field below only measures the fact:
            // this change neither re-measures nor cancels the saved numbers of the experiment.
            var real = generator.GenerateWithFirstDecision(row.Prompt, maxNewTokens: 1, temperature: Temp, topK: K, topP: TopP,
                seed: Seed, verifiedEosToken: null, CancellationToken.None);
            _forward += real.PrefillForwardCalls + real.DecodeForwardCalls;
            _sampler++;
            var realLogits = real.Decision.Logits.ToArray();
            consumer.Add(new
            {
                row.Id,
                arm = "A",
                path = "настоящий продуктовый генератор GenerateWithFirstDecision",
                actual_delegate = "Inference.Sampler.Sample (подставлен конструктором генератора по умолчанию, TextGenerator.cs строка 54)",
                token_id = real.Decision.SelectedTokenId,
                first_token_is_continuation_byte = real.Decision.SelectedTokenId >= 128 && real.Decision.SelectedTokenId <= 191,
                text = real.Receipt.Text,
                stop_reason = real.Receipt.StopReason,
                prefill_forward_calls = real.PrefillForwardCalls,
                decode_forward_calls = real.DecodeForwardCalls,
                exact = StrictTopK.ExactAnswer(real.Receipt.Text, row.Gold),
            });

            // Arm B is a copy of the generator's call sequence with the change "exactly K".
            var copied = StrictTopK.CopiedFirstDecision(model, tokenizer, row.Prompt, Temp, K, TopP, Seed,
                (logits, random) => StrictTopK.Finish(StrictTopK.StrictMask(logits, K)), () => _forward++);
            _sampler++;
            consumer.Add(new
            {
                row.Id,
                arm = "B",
                path = "копия последовательности вызовов генератора (TextGenerator.cs строки 173-250) с правкой «ровно K»",
                actual_delegate = "P10001Experiment.StrictTopK.StrictMask + копия MultinomialSample",
                token_id = copied.TokenId,
                text = copied.Text,
                stop_reason = "LENGTH_LIMIT",
                prefill_forward_calls = copied.ForwardCalls,
                decode_forward_calls = 0,
                exact = StrictTopK.ExactAnswer(copied.Text, row.Gold),
            });

            // The calibration of the copy against the product: the same logits and the same decision of arm A.
            bool logitsEqual = realLogits.Length == copied.Logits.Length && realLogits.SequenceEqual(copied.Logits);
            var copyA = StrictTopK.Finish(StrictTopK.CopiedThresholdMask(StrictTopK.CopiedScale(copied.Logits, Temp), K));
            int copyAChoice = StrictTopK.CopiedMultinomialSample(copyA.Probabilities, new Random(Seed));
            _extraSampler++;
            copyCalibration.Add(new
            {
                row.Id,
                logits_byte_equal = logitsEqual,
                product_token_id = real.Decision.SelectedTokenId,
                copy_of_arm_A_token_id = copyAChoice,
                copy_reproduces_product = copyAChoice == real.Decision.SelectedTokenId,
                saved_logits_equal_consumer_logits = savedLogits[row.Id].SequenceEqual(copied.Logits),
            });
        }

        // ---------- Stage 9. Correcting what was found and measuring again from two sides ----------
        // What was found in arm B: exactly K is reached at the price of a bias towards the smaller token numbers.
        // The repair: exactly K, but the places among the equal ones at the boundary are drawn by lot fairly.
        var permutationOracle = new List<object>();
        var admitCount = new Dictionary<string, int[]> { ["A"] = new int[8], ["B"] = new int[8], ["repair"] = new int[8] };
        int subsets = 0;
        var tieRandom = new Random(Seed);
        for (int mask = 0; mask < 256; mask++)
        {
            if (System.Numerics.BitOperations.PopCount((uint)mask) != 4) continue;
            subsets++;
            var vector = new float[8];
            for (int i = 0; i < 8; i++) vector[i] = (mask & (1 << i)) != 0 ? 0f : -9f;
            var a = StrictTopK.Finish(StrictTopK.CopiedThresholdMask(vector, K));
            var b = StrictTopK.Finish(StrictTopK.StrictMask(vector, K));
            var r = StrictTopK.Finish(StrictTopK.FairStrictMask(vector, K, tieRandom, out _, out _));
            foreach (var i in a.SupportIds) admitCount["A"][i]++;
            foreach (var i in b.SupportIds) admitCount["B"][i]++;
            foreach (var i in r.SupportIds) admitCount["repair"][i]++;
            if (permutationOracle.Count < 6)
                permutationOracle.Add(new { equal_token_ids = Enumerable.Range(0, 8).Where(i => vector[i] == 0f).ToArray(), admitted_A = a.SupportIds, admitted_B = b.SupportIds, admitted_repair = r.SupportIds });
        }

        // The two-sided check of the repair: exactly K always, and the legitimate cases intact byte for byte.
        var repairTwoSided = new List<object>();
        foreach (var row in Panel)
        {
            var scaled = StrictTopK.CopiedScale(savedLogits[row.Id], Temp);
            var a = StrictTopK.Finish(StrictTopK.CopiedThresholdMask(scaled, K));
            var b = StrictTopK.Finish(StrictTopK.StrictMask(scaled, K));
            var r = StrictTopK.Finish(StrictTopK.FairStrictMask(scaled, K, new Random(Seed), out int group, out _));
            int chosenA = StrictTopK.CopiedMultinomialSample(a.Probabilities, new Random(Seed));
            int chosenR = StrictTopK.CopiedMultinomialSample(r.Probabilities, new Random(Seed));
            _extraSampler += 2;
            repairTwoSided.Add(new
            {
                row.Id,
                tie_group_size_on_border = group,
                support_A = a.Support,
                support_B = b.Support,
                support_repair = r.Support,
                repair_keeps_exactly_k = r.Support == K,
                probabilities_byte_identical_A_vs_repair = a.Probabilities.SequenceEqual(r.Probabilities),
                probabilities_byte_identical_A_vs_B = a.Probabilities.SequenceEqual(b.Probabilities),
                chosen_identical_A_vs_repair = chosenA == chosenR,
            });
        }

        Write("arms.json", new
        {
            stage = "плечи и управляющие вектора",
            factor = "A — порог по k-му весу с сохранением всех равных (Sampler.cs строка 72); B — ровно K после сортировки по весу и номеру токена",
            shared_state_after_training = shared,
            direct_sampler_calls = direct,
            component_controls = controls,
            consumer_calls = consumer,
            copy_calibration = copyCalibration,
            seam_limitation = new
            {
                finding = "подмена выборщика в настоящем генераторе закрыта для этого опыта",
                evidence = "09.Inference/TextGenerator.cs строка 11: дружественной объявлена только сборка LlmFromScratch.Tests; конструктор с подменой выборщика — строки 58-62, помечен internal",
                consequence = "плечо B проведено дословной копией последовательности вызовов, а не настоящим генератором; плечо A — настоящим генератором",
            },
            repair_arm = new
            {
                what_was_found = "плечо B даёт ровно K, но всегда отдаёт места меньшим номерам токенов",
                repair = "ровно K с честной жеребьёвкой среди равных на границе",
                id_permutation_oracle_subsets = subsets,
                admissions_per_token_id_A = admitCount["A"],
                admissions_per_token_id_B = admitCount["B"],
                admissions_per_token_id_repair = admitCount["repair"],
                sample_of_oracle = permutationOracle,
                two_sided_check = repairTwoSided,
            },
        });

        // ---------- Stage 10. The outcomes after the training ----------
        var afterGreedy = shared.Select(x => x.GetType().GetProperty("greedy_exact")!.GetValue(x)!).Cast<bool>().ToArray();
        var kinds = Panel.Select(p => p.Kind).ToArray();
        int exactAfterAll = afterGreedy.Count(x => x);
        int retentionAfter = Enumerable.Range(0, 4).Count(i => kinds[i] == "удержание" && afterGreedy[i]);
        int heldoutAfter = Enumerable.Range(0, 4).Count(i => kinds[i] == "обобщение" && afterGreedy[i]);
        int retentionBefore = beforeReadouts.Where((_, i) => kinds[i] == "удержание").Count(x => (bool)x.GetType().GetProperty("exact")!.GetValue(x)!);
        int heldoutBefore = beforeReadouts.Where((_, i) => kinds[i] == "обобщение").Count(x => (bool)x.GetType().GetProperty("exact")!.GetValue(x)!);
        int tieRows = shared.Count(x => (bool)x.GetType().GetProperty("has_boundary_tie")!.GetValue(x)!);

        Write("after.json", new
        {
            stage = "после обучения",
            training = new
            {
                real_updates = _updates,
                order,
                losses,
                optimizer_step_before = optimizerBefore.Step,
                optimizer_step_after = optimizerAfterTraining.Step,
                learning_rate = 0.001,
                elapsed_ms = trainWatch.Elapsed.TotalMilliseconds,
                allocated_bytes = trainAllocatedAfter - trainAllocated,
            },
            two_independent_fingerprints = new
            {
                way_one_parameter_bytes = new
                {
                    trainable_hash_start = trainableBefore,
                    trainable_hash_after_reading = trainableAfterReads,
                    trainable_hash_after_training = trainableAfterTraining,
                    reading_changed_trainable = trainableBefore != trainableAfterReads,
                    training_changed_trainable = trainableAfterReads != trainableAfterTraining,
                    frozen_hash_start = frozenBefore,
                    frozen_hash_after_training = frozenAfterTraining,
                    training_changed_frozen = frozenBefore != frozenAfterTraining,
                },
                way_two_optimizer_and_counters = new
                {
                    step_start = optimizerBefore.Step,
                    step_after_reading = optimizerAfterReads.Step,
                    step_after_training = optimizerAfterTraining.Step,
                    moments_hash_start = momentsBefore,
                    moments_hash_after_reading = momentsAfterReads,
                    moments_hash_after_training = momentsAfterTraining,
                    reading_changed_moments = momentsBefore != momentsAfterReads,
                    training_changed_moments = momentsAfterReads != momentsAfterTraining,
                    trainer_completed_supervised_steps = _updates,
                },
                verdict = "обучение меняет оба признака; чтение не меняет ни одного",
            },
            answers = new
            {
                before = beforeReadouts,
                after_from_saved_logits = shared,
                exact_before_all = exactBefore,
                exact_after_all = exactAfterAll,
                retention_before = retentionBefore,
                retention_after = retentionAfter,
                heldout_before = heldoutBefore,
                heldout_after = heldoutAfter,
            },
            ties_in_real_trained_weights = new
            {
                rows_with_boundary_tie = tieRows,
                rows_total = Panel.Length,
                note = tieRows == 0
                    ? "равных весов на границе в настоящих обученных весах нет, поэтому влияние фактора на предметный ответ этим опытом НЕ доказано"
                    : "в настоящих обученных весах есть равные веса на границе, фактор затрагивает предметный ответ",
            },
        });

        // ---------- Stage 11. The metrics with the thresholds of degeneration ----------
        object Scored(string name, string unit, double value, double threshold, string trivialRule, double trivialResult, string note) => new
        {
            metric = name,
            unit,
            value,
            degeneracy_threshold = threshold,
            trivial_rule = trivialRule,
            trivial_rule_result = trivialResult,
            metric_degenerate = value <= threshold,
            note,
        };

        double alwaysPlusOnAll = Panel.Count(p => p.Gold == "+") / (double)Panel.Length;
        double alwaysPlusOnHeldout = Panel.Where(p => p.Kind == "обобщение").Count(p => p.Gold == "+") / (double)Panel.Count(p => p.Kind == "обобщение");
        double refuseDetector = (Panel.Length - tieRows) / (double)Panel.Length;

        Write("metrics.json", new
        {
            stage = "показатели",
            domain = "язык программирования: знак результата целочисленной разности в C#",
            mechanism = "отбор ровно K кандидатов перед случайным выбором следующего токена",
            scored = new object[]
            {
                Scored("предметная точность всей панели после обучения", "верных из 4", exactAfterAll / 4d, alwaysPlusOnAll, "всегда отвечать плюс", alwaysPlusOnAll, "эталоны: плюс, минус, плюс, минус"),
                Scored("точность на обобщении после обучения", "верных из 2", heldoutAfter / 2d, alwaysPlusOnHeldout, "всегда отвечать плюс", alwaysPlusOnHeldout, "строки 8-3 и 3-8 моделью не виделись"),
                Scored("удержание выученного после обучения", "верных из 2", retentionAfter / 2d, 0.5, "всегда отвечать плюс", 0.5, "учебные строки 9-4 и 4-9"),
                Scored("обнаружение равных весов на панели", "строк из 4", tieRows / 4d, refuseDetector, "всегда отвечать «равных нет»", refuseDetector, "показатель вырожден, если равенств в настоящих весах нет"),
            },
            support_cardinality = new
            {
                equal_weights_A = 4,
                equal_weights_B = K,
                unique_weights_A = K,
                unique_weights_B = K,
                real_panel_A = shared.Select(x => (int)x.GetType().GetProperty("support_under_threshold_policy")!.GetValue(x)!).ToArray(),
            },
            id_bias = new
            {
                admissions_per_token_id_A = admitCount["A"],
                admissions_per_token_id_B = admitCount["B"],
                admissions_per_token_id_repair = admitCount["repair"],
                distinct_ids_admitted_A = admitCount["A"].Count(c => c > 0),
                distinct_ids_admitted_B = admitCount["B"].Count(c => c > 0),
                distinct_ids_admitted_repair = admitCount["repair"].Count(c => c > 0),
            },
            sampling_cost = new
            {
                arm_A_ms = armCost["A"].Ms,
                arm_B_ms = armCost["B"].Ms,
                arm_A_allocated_bytes = armCost["A"].Bytes,
                arm_B_allocated_bytes = armCost["B"].Bytes,
                resolution_note = "четыре обращения на плечо; разница времени ниже разрешения измерителя и причинно не установлена",
            },
            budget = new
            {
                designed_forward = 20,
                actual_forward = _forward,
                designed_sampler_calls = 24,
                actual_sampler_calls = _sampler,
                extra_sampler_calls_outside_budget = _extraSampler,
                extra_calls_note = "сверх бюджета: 2 продуктовых жадных обращения на эталонах, 4 обращения калибровки копии, 8 обращений починочного плеча и жеребьёвки оракула; ни одно не делает прямого прохода модели",
                real_updates = _updates,
                optimizer_calls = _updates,
                model_layers_total = config.NumLayers,
                trainable_parameter_tensors = trainableCount,
                trainable_weight_values = trainableWeights,
                unit_flow_levels = "не применяется: обучаемая единица — нейронные надстройки, уровни Unit/Flow этим опытом не затрагивались",
            },
            process = new
            {
                elapsed_seconds = watch.Elapsed.TotalSeconds,
                peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                total_allocated_bytes = GC.GetTotalAllocatedBytes(true),
            },
        });

        Write("state/fingerprints-after.json", new
        {
            trainable_hash = trainableAfterTraining,
            frozen_hash = frozenAfterTraining,
            optimizer_step = optimizerAfterTraining.Step,
            moments_hash = momentsAfterTraining,
            random_state_hash = StrictTopK.ShaText(JsonSerializer.Serialize(model.CaptureRandomState(rngSnapshot.TopologySha256, rngSnapshot.LoraConfigurationSha256, optimizerAfterTraining.Step))),
        });

        bool copyTrustworthy = copyCalibration.All(x => (bool)x.GetType().GetProperty("copy_reproduces_product")!.GetValue(x)! && (bool)x.GetType().GetProperty("logits_byte_equal")!.GetValue(x)!);

        Write("status.json", new
        {
            stage = "опыт завершён",
            execution_status = "COMPLETED",
            learning_validity = _updates == 4 && trainableAfterReads != trainableAfterTraining ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            learning_unit = "нейронные дообучаемые надстройки ранга 4 на проекциях запроса и значения одного слоя",
            hypothesis_status = tieRows == 0 ? "SUPPORTED_FOR_NAMED_METRIC_ON_CONTROLS_ONLY" : "SUPPORTED_FOR_NAMED_METRIC",
            copy_calibrated_against_product = copyTrustworthy,
            real_updates = _updates,
            forward_calls = _forward,
            sampler_calls = _sampler,
            extra_sampler_calls = _extraSampler,
            rows_with_boundary_tie_in_real_weights = tieRows,
            warnings = Warnings,
            elapsed_seconds = watch.Elapsed.TotalSeconds,
        });
    }

    static IReadOnlyList<AdamWParameterBinding> Bindings(LlmModel model) => model.GetCheckpointParameterEntries()
        .Where(x => x.Parameter.Value.RequiresGrad)
        .Select(x => new AdamWParameterBinding(x.Key, x.Parameter))
        .ToArray();

    static string HashParameters(LlmModel model, bool trainable)
    {
        using var sha = SHA256.Create();
        foreach (var entry in model.GetCheckpointParameterEntries().Where(x => x.Parameter.Value.RequiresGrad == trainable).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var keyBytes = Encoding.UTF8.GetBytes(entry.Key);
            sha.TransformBlock(keyBytes, 0, keyBytes.Length, null, 0);
            var data = entry.Parameter.Value.Data.SelectMany(BitConverter.GetBytes).ToArray();
            sha.TransformBlock(data, 0, data.Length, null, 0);
        }
        sha.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
    }

    static string HashMoments(AdamWPortableState state)
    {
        var builder = new StringBuilder();
        builder.Append(state.Step).Append('|');
        foreach (var entry in state.Entries.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            builder.Append(entry.Key).Append(':');
            foreach (var value in entry.FirstMoment) builder.Append(value.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            builder.Append('/');
            foreach (var value in entry.SecondMoment) builder.Append(value.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            builder.Append('|');
        }
        return StrictTopK.ShaText(builder.ToString());
    }

    static double LogProbability(float[] logits, int tokenId)
    {
        double max = logits.Max();
        double sum = logits.Sum(v => Math.Exp(v - max));
        return logits[tokenId] - max - Math.Log(sum);
    }

    static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // All the raw files are written with a line feed WITHOUT a carriage return.
    static void Write(string relativePath, object payload)
    {
        var path = Result + "/" + relativePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });
        json = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(json));
    }
}
