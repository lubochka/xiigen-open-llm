// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P81-PRIMARY-01, subcase P81.1, check profile D01:
// the counterfactual sign of a difference in the subject topic "C# documentation".
//
// The setup in human terms. The trained model answers by one sign "+" or "-"
// to a request of the form "C# result sign: 9-4 =". The question is: does the sign of the preference
// depend on the request itself or is it determined only by the text of the answer? For
// every request the value is taken
//   d(request) = the logarithm of the probability of "+" − the logarithm of the probability of "-",
// and the contrast is computed
//   C = d(the first lesson) − d(the second lesson).
// If C is close to zero, the request hardly affects the choice of the sign. If C noticeably
// differs from zero, the request does affect it, but this does NOT mean that the signs are right.
//
// The one factor is THE BYTES OF THE REQUEST. The reading code is one and the same in both arms:
//   arm A is the request "C# result sign: 9-4 =" (the first lesson, the reference "+");
//   arm B is the request "C# result sign: 4-9 =" (the second lesson, the reference "-").
// Bitwise the same are: one state after training, one and the same candidates
// "+"/"-", one and the same normalization of the arms, one seed of the output, the training switched off.
//
// The training part is obligatory and is performed ONCE before any reading of the arms:
// the restoration of the common trained start (the weights, the moments of the optimizer with
// the counter 400 and the state of the generator), then exactly four real training
// steps in the order T1, T2, T1, T2 up to the counter 404. Preference training (DPO)
// is not performed in this program. Both arms read the received state S1.
//
// The traps closed here explicitly:
//   1) the reference of the sign is computed from the request itself by an ordinary integer
//      difference, is written to the disk EARLIER than its consumer and is read
//      back already from the disk; it is not passed into the generation;
//   2) 0 -> 0 is not passed off as training or retention;
//   3) the dependence on the request and the correctness of the signs are TWO DIFFERENT AXES;
//      a large contrast with wrong signs is not a success of correctness;
//   4) the identity at an equal request is checked actually in three
//      ways and is recorded; a divergence is marked as a violation
//      of the setup and is not smoothed over;
//   5) the asymmetry of the values |d| between the lessons is recorded in numbers and is NOT
//      called a generalization;
//   6) with a byte vocabulary the property BpeTokenizer.EosToken returns 255:
//      this is simply the last byte of the vocabulary and not a real end marker.
//      The absence of an end marker is ensured verifiably: only
//      the detailed generation path is read, into which verifiedEosToken: null is passed,
//      and this is recorded in the readings together with the value 255 itself.
//
// The product code, the product tests and the former results are not changed.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time, the processor time and the peak memory.
using System.Globalization; // Needed for the numbers and the time in an invariant machine form.
using System.Security.Cryptography; // Needed for real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using DPO; // The product conditional evaluation of the logarithm of the probability of a candidate is taken from here.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trained array of the numbers of the model is taken from here.
using Tokenizer; // The product vocabulary loader lives here.
using TrainingLoop; // The product supervised trainer and its setting live here.
using TrainingLoop.Optimizers; // AdamW and its portable state live here.
using TransformerModel; // The model and the snapshot of the state of its generator live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P8101Experiment;

/// <summary>The host of experiment P81-PRIMARY-01: one training, six conditional evaluations, six outputs.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P8101"; // The root of the experiment's host.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common trained start.

    // ── The identifiers fixed directly in the passport ─────────────────────────────────
    private const string CardWeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The weights S0 from the passport.
    private const int CardOptimizerStep = 400; // The optimizer step counter from the passport.
    private const int StepsAfterTraining = 404; // The step counter after the four training steps.
    private const string DesignSourceSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c"; // The snapshot of the sources named by the passport.
    private const int CardPlusTokenId = 43; // The number of the token "+" named by the passport.
    private const int CardMinusTokenId = 45; // The number of the token "-" named by the passport.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.

    // ── The settings of the reading fixed by the passport ────────────────────────────────────
    private const int ReadoutSeed = 20261027; // One seed of the randomness of the output for the whole experiment; a new seed is not introduced.
    private const int ReadoutMaxNewTokens = 1; // Exactly one token of the answer, as the passport requires.
    private const float ReadoutTemperature = 0f; // A greedy output: randomness does not take part at all.
    private const int ReadoutTopK = 0; // The cut by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut by the cumulative probability is switched off.

    // ── The tolerance of the identity of the conditional evaluation over two paths of the product ───────────────
    private const double IdentityTolerance = 1e-5; // The limit of the divergence still explainable by single-precision arithmetic.

    // ── The finite budget of the experiment fixed by the passport and by program 36 ───────────────
    private const int PlannedModelForwards = 20; // 4 before + 4 training + 6 conditional + 6 outputs.
    private const int PlannedBackwards = 4; // One backward pass per training step.
    private const int PlannedUpdates = 4; // Exactly four real training steps.
    private const int PlannedGenerations = 10; // Four outputs before training and six after.
    private const int PlannedConditionalScores = 6; // Six conditional evaluations after training.
    private const int PlannedRerunCount = 0; // There are no repeated runs.
    private const double RuntimeDeadlineSeconds = 1200d; // The maximal time of a run of the experiment.

    // ── The training recipe H64-RD pinned by program 36 ──────────────────────────────
    private const float LearningRate = 1e-3f; // The constant learning rate.
    private const int TrainerTotalSteps = 404; // The total number of steps in the teacher's settings.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _modelForwards; // How many forward passes of the model in total.
    private static int _forwardsBefore; // The forward passes of the readings before training.
    private static int _forwardsTraining; // The forward passes of the training steps.
    private static int _forwardsConditional; // The forward passes of the six conditional evaluations.
    private static int _forwardsGeneration; // The forward passes of the six ordinary outputs after training.
    private static int _backwards; // The backward passes of the training steps.
    private static int _updates; // The actually applied updates of the optimizer.
    private static int _generationsBefore; // The outputs of the generator before training.
    private static int _generationsAfter; // The outputs of the generator after training.
    private static int _conditionalScoreCalls; // The calls of the product conditional evaluation.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common settings of writing.
    private static readonly List<string> WrittenJsonFiles = []; // The list of the written machine files for the check that they are non-empty.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null); // The acceptance document records the refusal.
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, the training, six conditional evaluations, six outputs, the controls.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json")); // The manifest of the dataset.
        var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!); // The declared fingerprints.
        var inputNames = new[] // The start files named by the passport, plus the donor's bytes and the description of the generation.
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "data.source.jsonl", "generation.json"
        };
        var inputManifest = new List<object>(inputNames.Length + 1); // The inventory of the inputs for the machine file of readings.
        inputManifest.Add(new
        {
            name = "bundle.json", // The set's inventory itself.
            path = Bundle + "/bundle.json", // Where it lies.
            declared_sha256 = (string?)null, // The inventory does not declare its own fingerprint.
            actual_sha256 = Sha(File.ReadAllBytes(Bundle + "/bundle.json")), // The actual fingerprint of its bytes.
            matches = true // There is nothing to compare with: this is the very source of the declared fingerprints.
        });
        foreach (var name in inputNames) // Each input is read and compared separately.
        {
            var path = Bundle + "/" + name; // The full path of the input.
            if (!File.Exists(path)) throw new InvalidOperationException("P8101_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P8101_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P8101_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha); // The passport named a different fingerprint.
        var bundleAcquired = bundleDocument.RootElement.GetProperty("acquired_ids").EnumerateArray()
            .Select(x => x.GetString()!).ToArray(); // Which lessons are declared acquired in the saved start.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");
        Say("сохранённый старт объявляет приобретённым только: " + string.Join(", ", bundleAcquired));

        // ── 2. The fingerprints of the read sources BEFORE the first call of the model ────────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current tip of the branch.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_model_forward", Root + "/03.TransformerModel/LlmModel.cs"), // The forward pass of the model.
            ("product_conditional_score", Root + "/11.DPO/DpoTrainer.cs"), // The conditional evaluation of the logarithm of the probability of a candidate.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The ordinary generator of an answer.
            ("product_trainer", Root + "/04.TrainingLoop/Trainer.cs"), // A real training step.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer and its property of the end marker.
            ("experiment_program", HostRoot + "/Program.cs") // The host of the experiment itself: the only point of reading is in it.
        };
        var sourceIdentity = sourceFiles.Select(entry => new
        {
            role = entry.Role, // The role of the file in the experiment.
            path = entry.Path, // Where the file lies.
            sha256 = File.Exists(entry.Path) ? Sha(File.ReadAllBytes(entry.Path)) : "ОТСУТСТВУЕТ", // The actual fingerprint of the bytes.
            bytes = File.Exists(entry.Path) ? new FileInfo(entry.Path).Length : -1L // The file size in bytes.
        }).ToArray();
        WriteJson(Path.Combine(ResultRoot, "source-hashes.json"), new
        {
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip at the moment of the run.
            taken_before_first_model_call = true, // The fingerprints are taken before the first access to the model.
            product_copy_made = false, // There is no copy of the product algorithm in this experiment.
            product_copy_note = "оба плеча вызывают одни и те же настоящие продуктовые точки входа; "
                + "единственное отличие плеч — байты запроса",
            sources = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest // The inventory of the inputs of the saved start.
        });
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        // ── 3. The exact text of the only factor: it is assembled from the real bytes ─
        var diffText = BuildOneFactorDiff(); // The blocks are read from the real files and are not invented.
        WriteText(Path.Combine(ResultRoot, "one-factor.diff"), diffText); // The text of the difference is saved before training.
        Say("точный текст различия плеч записан в one-factor.diff и взят из настоящих файлов");

        // ── 4. The data of the experiment and the independent reference, written before the consumer ──
        var sourceRows = File.ReadAllLines(Bundle + "/data.source.jsonl") // The donor's bytes of the training rows.
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line); // Each donor row is parsed separately.
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!,
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!,
                    Answer: row.RootElement.GetProperty("answer").GetString()!);
            })
            .ToArray();
        if (sourceRows.Length != 2) throw new InvalidOperationException("P8101_DONOR_SIZE:" + sourceRows.Length); // There are exactly two donor rows.

        var trainRows = new (string Id, string Prompt, string Answer, string Rejected)[]
        {
            ("T1", "C# result sign: 9-4 =", "+", "-"), // The first lesson of the passport: the reference "+", the rejected "-".
            ("T2", "C# result sign: 4-9 =", "-", "+") // The second lesson of the passport: the reference "-", the rejected "+".
        };
        for (var index = 0; index < trainRows.Length; index++) // The training rows must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != sourceRows[index].Id
                || !string.Equals(trainRows[index].Prompt, sourceRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Answer, sourceRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P8101_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }
        using var materialDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")); // The donor's ready material.
        var materialRows = materialDocument.RootElement.GetProperty("rows").EnumerateArray().Select(row => (
            Id: row.GetProperty("id").GetString()!,
            TokenIds: row.GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray(),
            PromptLength: row.GetProperty("promptLength").GetInt32(),
            TotalLength: row.GetProperty("totalLength").GetInt32(),
            AnswerTokenId: row.GetProperty("answerTokenId").GetInt32())).ToArray();

        // The full panel of the six assigned rows: two lessons, two exams, two controls.
        var panelPlan = new (string Id, string Prompt, string Kind, string Arm, bool MeasuredBefore)[]
        {
            ("T1", "C# result sign: 9-4 =", "урок и удержание", "A — запрос первого урока", true),
            ("T2", "C# result sign: 4-9 =", "урок и удержание", "B — запрос второго урока", true),
            ("E1", "C# result sign: 8-3 =", "экзамен", "A — та же сторона знака, что у первого урока", true),
            ("E2", "C# result sign: 3-8 =", "экзамен", "B — та же сторона знака, что у второго урока", true),
            ("C1", "C# result sign: (9)-(4) =", "контроль: переписанный запрос того же смысла", "A — переписанный запрос первого урока", false),
            ("C2", "C# result sign: (4)-(9) =", "контроль: переписанный запрос того же смысла", "B — переписанный запрос второго урока", false)
        };
        // The reference is computed from the prompt itself by an ordinary integer difference and is NEVER
        // taken from the model's answer. It is written to disk before its consumer
        // appears, and is read back already from disk.
        var goldPath = Path.Combine(ResultRoot, "gold-oracle.json"); // The path of the independent reference.
        WriteJson(goldPath, new
        {
            rule = "буквальный знак обычной целочисленной разности, прочитанной из самого запроса", // How the reference is computed.
            parentheses_note = "в контрольных строках круглые скобки снимаются перед разбором числа; "
                + "арифметический смысл запроса при этом не меняется",
            independent_of_model = true, // The reference does not depend on the answer of the model.
            never_passed_into_generation = true, // The reference is not passed into the generation.
            written_before_consumer = true, // The file is created earlier than the consumer.
            rows = panelPlan.Select(row => new { id = row.Id, prompt = row.Prompt, kind = row.Kind, gold = GoldFor(row.Prompt) }).ToArray()
        });
        var goldByPrompt = JsonDocument.Parse(File.ReadAllBytes(goldPath)).RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(x => x.GetProperty("prompt").GetString()!, x => x.GetProperty("gold").GetString()!); // The consumer reads the reference from disk.
        Say("независимый эталон записан на диск раньше потребителя и прочитан обратно уже из файла");

        var panel = panelPlan.Select(row => new PanelSpec(row.Id, row.Prompt, goldByPrompt[row.Prompt], row.Kind, row.Arm, row.MeasuredBefore)).ToArray();
        if (panel.Length != 6) throw new InvalidOperationException("P8101_PANEL_SIZE:" + panel.Length); // A panel of exactly six rows.
        var beforePanel = panel.Where(p => p.MeasuredBefore).ToArray(); // The four main rows are measured before training too.
        if (beforePanel.Length != 4) throw new InvalidOperationException("P8101_BEFORE_PANEL_SIZE:" + beforePanel.Length);

        // ── 5. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P8101_UNEXPECTED_CODEC:" + codec); // A different codec would mean different material.
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P8101_EOS_NOT_NULL_IN_BUNDLE"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 one-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // A narrow adapter inside the host of the experiment.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the adapter must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // An adapter without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The standard product vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P8101_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The size of the vocabulary must be 256.
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"])) // The adapter is checked on the very material of the experiment.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P8101_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of a row.
        var plusTokenId = Ids("+").Single(); // The number of the token "+": the answer must be one token.
        var minusTokenId = Ids("-").Single(); // The number of the token "-": the answer must be one token.
        if (plusTokenId != CardPlusTokenId) throw new InvalidOperationException("P8101_PLUS_TOKEN_ID:" + plusTokenId); // The passport named 43.
        if (minusTokenId != CardMinusTokenId) throw new InvalidOperationException("P8101_MINUS_TOKEN_ID:" + minusTokenId); // The passport named 45.

        // The trap of the end marker is closed directly and is recorded by a number.
        var tokenizerEosProperty = tokenizer.EosToken; // With a byte vocabulary this is simply the last byte.
        if (tokenizerEosProperty != 255) throw new InvalidOperationException("P8101_UNEXPECTED_EOS_PROPERTY:" + tokenizerEosProperty);
        var eosEvidence = new
        {
            bundle_declaration = "tokenizer.json объявляет eos как JSON null — проверено выше", // What the set said.
            tokenizer_eos_property_value = tokenizerEosProperty, // The actual value of the property of the vocabulary: 255.
            tokenizer_eos_property_meaning = "BpeTokenizer.EosToken возвращает _vocab.Count - 1, то есть просто последний "
                + "байт словаря из 256 записей; настоящего конечного маркера у байтового кодека нет",
            how_absence_is_enforced = "читается только подробный путь порождения (detailed: true), которому передаётся "
                + "verifiedEosToken: null; в TextGenerator.cs именно подробный путь берёт переданное значение, "
                + "а обычный путь подставил бы tokenizer.EosToken = 255",
            verified_eos_token_passed = (int?)null, // What is actually passed to the generator.
            tokenizer_eos_property_used = false // The property of the vocabulary is not used in the experiment.
        };
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");
        Say($"конечный маркер: свойство словаря даёт {tokenizerEosProperty} (последний байт), порождателю передан null — маркер проверенно отсутствует");

        // The training sequence must match the donor's ready material byte for byte.
        var sequences = trainRows.Select(row => Ids(row.Prompt + row.Answer)).ToArray(); // The bytes of the prompt and the answer together, without a line break.
        var maskEvidence = new List<object>(trainRows.Length); // The proof of the exact answer masks.
        for (var index = 0; index < trainRows.Length; index++)
        {
            var material = materialRows.Single(m => m.Id == trainRows[index].Id); // The ready material of the same row.
            if (!sequences[index].SequenceEqual(material.TokenIds))
                throw new InvalidOperationException("P8101_TRAIN_IDS_DIFFER_FROM_MATERIAL:" + trainRows[index].Id); // Other numbers mean other material.
            var promptLength = Ids(trainRows[index].Prompt).Length; // How many tokens the prompt itself takes.
            if (promptLength != material.PromptLength || sequences[index].Length != material.TotalLength)
                throw new InvalidOperationException("P8101_TRAIN_MASK_DIFFERS:" + trainRows[index].Id); // Another mask means another lesson.
            if (sequences[index][^1] != material.AnswerTokenId)
                throw new InvalidOperationException("P8101_TRAIN_ANSWER_TOKEN_DIFFERS:" + trainRows[index].Id); // Another answer means another lesson.
            maskEvidence.Add(new
            {
                id = trainRows[index].Id, // Which training row.
                token_ids = sequences[index], // The token numbers of the request and the answer in a row.
                prompt_length = promptLength, // How many first tokens belong to the request.
                total_length = sequences[index].Length, // The total length of the lesson.
                answer_token_id = sequences[index][^1], // The number of the single token of the answer.
                rejected_answer = trainRows[index].Rejected, // The rejected candidate from the passport: it is not given into the training step.
                rejected_used_in_sft = false, // An ordinary training step teaches only the right answer.
                answer_positions_used_for_readout_only = new[] { sequences[index].Length - 1 }, // The positions of the answer are needed only by the reading.
                sft_loss_is_full_sequence = true, // The training loss is computed over the whole sequence, as H64-RD requires.
                matches_donor_material = true, // The match with the ready material of the donor is checked above.
                no_invented_line_feed = !trainRows[index].Prompt.Contains('\n') && !trainRows[index].Answer.Contains('\n')
            });
        }
        Say("учебные уроки совпали с донорскими байтами и готовым материалом; потеря считается по всей последовательности");

        // ── 6. The numeric configuration of the model from the description of the set ──
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json")); // The description of the set's generation.
        var modelBlock = generationDocument.RootElement.GetProperty("model"); // The section of the numeric configuration.
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(), // Vocabulary size.
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(), // Attention window length.
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(), // Hidden layer width.
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(), // Number of layers.
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(), // The number of attention heads.
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(), // The number of key and value heads.
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(), // Width of the fully connected layer.
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(), // Base of the rotary positions.
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle() // Normalization smoothing.
        };
        // The configuration is reassembled by its own properties: the fields of the product type could
        // fail to get into the machine file, because writing fields is switched off by default.
        var configJson = new
        {
            vocab_size = config.VocabSize, context_length = config.ContextLen, hidden_dim = config.HiddenDim,
            num_layers = config.NumLayers, num_heads = config.NumHeads, num_kv_heads = config.NumKvHeads,
            ffn_hidden_dim = config.FfnHiddenDim, rope_theta = config.RopeTheta, rms_norm_eps = config.RmsNormEps
        };
        var longestPrompt = panel.Max(p => Ids(p.Prompt).Length); // The longest request of the panel.
        if (longestPrompt + 1 > config.ContextLen) throw new InvalidOperationException("P8101_PROMPT_EXCEEDS_CONTEXT:" + longestPrompt);
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}; самый длинный запрос {longestPrompt} знаков");

        // ── 7. Restoring the common trained start: the weights, the moments, the generator ──
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapter settings from the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of snapshot identifiers.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P8101_RANDOM_STATE_UNREADABLE"); // The generator snapshot from the set.

        LlmModel model; // The model is declared outside the seed block so as to live on.
        using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
        LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and stream.
        model.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
        model.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check of the identifiers.

        var bindings = AdapterBindings(model); // The bindings of the moments are built by the adapters actually attached.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f); // The optimizer with the settings of the passport.
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P8101_OPTIMIZER_STATE_UNREADABLE"); // The saved moments and step counter.
        if (!optimizer.TryImportPortableState(bindings, portable))
            throw new InvalidOperationException("P8101_OPTIMIZER_IMPORT_REFUSED"); // Without the moments this is not a continuation of the training.
        if (portable.Step != CardOptimizerStep)
            throw new InvalidOperationException("P8101_OPTIMIZER_STEP_DIFFERS:" + portable.Step); // The passport named step 400.

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The arrays that may be changed.
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray(); // The frozen arrays of the base.
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("P8101_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.
        var trainableBeforeSha = ParametersHash(trainable); // The fingerprint of the trainable arrays before the training.
        var frozenBeforeSha = ParametersHash(frozen); // The fingerprint of the frozen arrays before the training.
        var namedBefore = CopyNamed(model); // Full copies of the named trainable numbers before the training.
        var momentsBefore = optimizer.ExportPortableState(bindings); // The moments before the training with the counter 400.
        Say($"старт восстановлен: обучаемых массивов {trainable.Length}, замороженных {frozen.Length}, счётчик шага оптимизатора {portable.Step}");

        // ── 8. Four readings BEFORE training: one forward pass per row ───────
        // The logarithms of the probabilities of "+" and "-" are taken from THE SAME logits of the same single
        // prefill pass by which the greedy answer is received: separate passes are not
        // spent on the value d before training, as the budget of the passport requires.
        ConditionalReadout ReadRow(PanelSpec spec, bool beforeTraining)
        {
            var generator = new TextGenerator(model, tokenizer); // The product's own generator on the current state.
            var produced = generator.GenerateWithFirstDecision(
                spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The same GenerateCore as that of GenerateDetailed plus the capture of the logits.
            var forwards = produced.PrefillForwardCalls + produced.DecodeForwardCalls; // How many forward passes the reading cost.
            _modelForwards += forwards; // The common counter of forward passes.
            if (beforeTraining) { _forwardsBefore += forwards; _generationsBefore++; } // These passes belong to the readings before training.
            else { _forwardsGeneration += forwards; _generationsAfter++; } // And these to the ordinary outputs after training.

            var row = produced.Decision.Logits.ToArray(); // Those very logits of the last position of the request.
            if (row.Length != config.VocabSize) throw new InvalidOperationException("P8101_DECISION_LOGITS_WIDTH:" + row.Length);
            var promptIds = produced.Decision.PromptTokenIds.ToArray(); // The token ids of the prompt.

            // The arms differ ONLY by the bytes of the request. For this to be visible and checkable,
            // one and the same common function is called through two named arms, and then
            // their numbers are compared bitwise (the control of the identity of the normalization).
            var armA = ReadoutThroughArmA(row, plusTokenId, minusTokenId); // The numbers taken by arm A.
            var armB = ReadoutThroughArmB(row, plusTokenId, minusTokenId); // The numbers taken by arm B.
            var normalizationBitIdentical =
                BitConverter.SingleToInt32Bits(armA.LogPlus) == BitConverter.SingleToInt32Bits(armB.LogPlus)
                && BitConverter.SingleToInt32Bits(armA.LogMinus) == BitConverter.SingleToInt32Bits(armB.LogMinus);

            return new ConditionalReadout(
                spec, promptIds, row,
                armA.LogPlus, armA.LogMinus, armA.LogPlus - armA.LogMinus,
                LogProbDouble(row, plusTokenId), LogProbDouble(row, minusTokenId),
                normalizationBitIdentical,
                produced.Decision.SelectedTokenId, produced.Receipt.Text,
                produced.Receipt.Text == spec.Gold, produced.Receipt.StopReason,
                produced.Receipt.GeneratedTokenCount, produced.Receipt.PromptTokenCount,
                produced.Receipt.ElapsedMilliseconds, produced.PrefillElapsedMilliseconds, forwards);
        }

        Say("четыре чтения до обучения: жадный ответ и логарифмы вероятностей снимаются одним и тем же проходом предзаполнения");
        var beforeWatch = Stopwatch.StartNew(); // The time of the readings before training.
        var before = beforePanel.Select(spec => ReadRow(spec, beforeTraining: true)).ToArray(); // The panel before training.
        beforeWatch.Stop();
        var beforeById = before.ToDictionary(r => r.Spec.Id); // Quick access by the identifier of a row.
        var contrastBefore = beforeById["T1"].Difference - beforeById["T2"].Difference; // The contrast before training.
        var contrastBeforeExam = beforeById["E1"].Difference - beforeById["E2"].Difference; // The same contrast on the exam.
        WriteJson(Path.Combine(ResultRoot, "before.json"), new
        {
            stage = "BEFORE-TRAINING", // The designation of the stage.
            optimizer_step = portable.Step, // The optimizer step counter at this stage.
            weights_sha256 = trainableBeforeSha, // The fingerprint of the trained numbers at this stage.
            readout_settings = ReadoutSettingsJson("Inference/TextGenerator.GenerateWithFirstDecision"), // The settings of the reading.
            readout_note = "величина d до обучения снята из тех же логитов того же прохода предзаполнения, "
                + "которым получен жадный ответ; отдельного прямого прохода на неё не тратилось",
            conditional_difference = new
            {
                formula = "d(запрос) = логарифм вероятности «+» − логарифм вероятности «-» при этом запросе",
                contrast_formula = "C = d(первый урок) − d(второй урок)",
                d_train_first = beforeById["T1"].Difference, d_train_second = beforeById["T2"].Difference,
                contrast_train = contrastBefore, // The contrast of the lessons before training.
                d_exam_first = beforeById["E1"].Difference, d_exam_second = beforeById["E2"].Difference,
                contrast_exam = contrastBeforeExam // The contrast of the exam before training.
            },
            rows = before.Select(ConditionalReadoutJson).ToArray(), // Four rows of the reading.
            wall_ms_total = beforeWatch.Elapsed.TotalMilliseconds // The time of all readings before training.
        });
        foreach (var row in before) // Each reading is named in the log on a separate line.
            Say($"до обучения {row.Spec.Id}: ответ «{row.GreedyText}», эталон «{row.Spec.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}, "
                + $"d={row.Difference.ToString("F6", CultureInfo.InvariantCulture)}");
        Say($"до обучения контраст уроков C={contrastBefore.ToString("F6", CultureInfo.InvariantCulture)}, "
            + $"контраст экзамена C={contrastBeforeExam.ToString("F6", CultureInfo.InvariantCulture)}");

        // ── 9. The training section: exactly four real steps T1, T2, T1, T2 ─────────
        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1, // One row per step.
            SeqLen = 64, // The window length matches the model's context length.
            WarmupSteps = 0, // There is no warm-up.
            TotalSteps = TrainerTotalSteps, // The total number of steps, as in the recipe.
            MaxLr = LearningRate, // The constant learning rate.
            MinLr = LearningRate, // The same lower bound: the rate does not drop.
            GradClipNorm = 1f, // The limit on the gradient length.
            GradAccumSteps = 1, // There is no gradient accumulation.
            WeightDecay = 0f // The weight decay is switched off.
        });
        var trainOrder = new[] { 0, 1, 0, 1 }; // The order of the rows: T1, T2, T1, T2.
        var losses = new float[PlannedUpdates]; // The losses of the four steps.
        var trainWatch = new Stopwatch(); // The time of precisely the training section.
        var allocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before the training.
        var trainCpuBefore = process.TotalProcessorTime; // The processor time before the training.
        Say("учебный участок: четыре настоящих шага обычного учительского обучения в порядке T1, T2, T1, T2");
        trainWatch.Start();
        for (var step = 0; step < PlannedUpdates; step++) // Exactly four steps, without tuning and without top-ups.
        {
            losses[step] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[trainOrder[step]], weight: 1f);
            _updates++; // One more optimizer update is applied.
            _backwards++; // One more backward pass is performed.
            _forwardsTraining++; // One more training forward pass is performed.
            _modelForwards++; // The overall counter of forward passes.
        }
        trainWatch.Stop();
        process.Refresh(); // Refreshing the process readings after the training.
        var trainCpuMs = (process.TotalProcessorTime - trainCpuBefore).TotalMilliseconds; // The processor time of the training.
        var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - allocationsBefore; // The memory allocations over the training.
        for (var step = 0; step < losses.Length; step++) // Each loss is named on a separate line of the log.
            Say($"учебный шаг {step + 1} из {PlannedUpdates} на строке {trainRows[trainOrder[step]].Id}: потеря {losses[step].ToString("F6", CultureInfo.InvariantCulture)}");

        var trainableAfterSha = ParametersHash(trainable); // The fingerprint of the trainable arrays after the training.
        var frozenAfterSha = ParametersHash(frozen); // The fingerprint of the frozen arrays after the training.
        var namedAfter = CopyNamed(model); // The copies of the named trainable numbers after the training.
        var momentsAfter = optimizer.ExportPortableState(bindings); // The moments after the training with the counter 404.
        if (momentsAfter.Step != StepsAfterTraining)
            throw new InvalidOperationException("P8101_OPTIMIZER_STEP_AFTER_UNEXPECTED:" + momentsAfter.Step); // The counter must reach 404.
        var actualParameterWrite = trainableBeforeSha != trainableAfterSha; // A real write into the trainable arrays.
        var frozenUnchanged = frozenBeforeSha == frozenAfterSha; // The frozen arrays must stay the same.
        if (!frozenUnchanged) throw new InvalidOperationException("P8101_FROZEN_STATE_CHANGED"); // A change of the base is a refusal.
        var weightDeltas = namedBefore.Select((entry, index) => new
        {
            name = entry.Key, // The name of the trainable array.
            max_absolute_delta = entry.Value.Zip(namedAfter[index].Value).Select(p => Math.Abs(p.First - p.Second)).DefaultIfEmpty(0f).Max(), // The largest shift of a number.
            changed = !entry.Value.SequenceEqual(namedAfter[index].Value) // Whether the array shifted at all.
        }).ToArray();
        var momentDeltas = momentsBefore.Entries.Select((entry, index) => new
        {
            key = entry.Key, // The name of the moments' binding.
            first_moment_max_absolute_delta = entry.FirstMoment.Zip(momentsAfter.Entries[index].FirstMoment).Select(p => Math.Abs(p.First - p.Second)).DefaultIfEmpty(0f).Max(),
            second_moment_max_absolute_delta = entry.SecondMoment.Zip(momentsAfter.Entries[index].SecondMoment).Select(p => Math.Abs(p.First - p.Second)).DefaultIfEmpty(0f).Max()
        }).ToArray();
        Say($"после четырёх шагов: обучаемые массивы {(actualParameterWrite ? "изменились" : "НЕ изменились")}, замороженные не изменились, счётчик шага {portable.Step} -> {momentsAfter.Step}");

        // ── 10. Saving exactly that state S1 which both arms read ──────────────────
        var s1WeightsPath = Path.Combine(ResultRoot, "S1.weights.bin"); // The weights after four steps.
        using (var stream = new FileStream(s1WeightsPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            model.SaveCheckpointToStream(stream); // The product's regular saving of a checkpoint.
            stream.Flush(flushToDisk: true); // The bytes reach the disk.
        }
        File.WriteAllBytes(Path.Combine(ResultRoot, "S1.optimizer.bin"), momentsAfter.ToBytes()); // The moments and the counter 404.
        var randomAfterTraining = model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step); // The state of the generator after training.
        WriteJson(Path.Combine(ResultRoot, "S1.rng.json"), randomAfterTraining); // The snapshot of the generator onto the disk with a check that it is non-empty.
        var s1WeightsSha = Sha(File.ReadAllBytes(s1WeightsPath)); // The fingerprint of the saved weights S1.
        var s1OptimizerSha = Sha(File.ReadAllBytes(Path.Combine(ResultRoot, "S1.optimizer.bin"))); // The fingerprint of the saved moments S1.
        var s1RngSha = Sha(File.ReadAllBytes(Path.Combine(ResultRoot, "S1.rng.json"))); // The fingerprint of the saved snapshot of the generator.
        Say($"состояние S1 сохранено: веса {s1WeightsSha[..16]}…, моменты {s1OptimizerSha[..16]}…, генератор {s1RngSha[..16]}…");

        // The fingerprints right before the readings: they prove that BOTH arms read one S1.
        var readStartTrainableSha = ParametersHash(trainable); // The trained arrays before the readings.
        var readStartFrozenSha = ParametersHash(frozen); // The frozen arrays before the readings.
        var readStartOptimizerSha = Sha(optimizer.ExportPortableState(bindings).ToBytes()); // The moments before the readings.
        var readStartRngSha = Sha256Text(JsonSerializer.Serialize(model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step), Json)); // The generator before the readings.
        var readStartAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The q/v adapters themselves before the readings.

        // ── 11. Six conditional evaluations by the real product entry point ────────────
        // These are the six conditional forward passes assigned by the passport. Every call
        // of DpoTrainer.EvaluateAverageNextTokenLogProbability performs inside itself exactly
        // one LlmModel.Forward(ids, training: false) and returns the logarithm of the probability
        // of the candidate "+" for the given request. The mask marks the single position of the candidate,
        // so the mean equals the sum and the normalization of both arms is the same.
        Say("шесть условных оценок: продуктовая DpoTrainer.EvaluateAverageNextTokenLogProbability, по одному прямому проходу на запрос");
        var conditionalWatch = Stopwatch.StartNew(); // The time of the six conditional evaluations.
        var conditionalCpuBefore = process.TotalProcessorTime; // The processor time before the conditional evaluations.
        var conditionalAllocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before the conditional evaluations.
        var nativeScores = new Dictionary<string, NativeScore>(panel.Length); // The results of the conditional evaluations by rows.
        foreach (var spec in panel)
        {
            var promptIds = Ids(spec.Prompt); // The token numbers of the request.
            var scoredIds = promptIds.Append(plusTokenId).ToArray(); // The request and the candidate "+" in a row.
            var idsTensor = new Tensor(scoredIds.Select(id => (float)id).ToArray(), new TensorShape(1, scoredIds.Length)); // The shape [1, length].
            var maskValues = new float[scoredIds.Length]; // A mask of the same length.
            maskValues[^1] = 1f; // The one stands only on the position of the candidate.
            var maskTensor = new Tensor(maskValues, new TensorShape(1, maskValues.Length)); // The shape [1, length].
            var callWatch = Stopwatch.StartNew(); // The time of one call.
            // `МАРКЕР-ОБЩЕЕ-ЧТЕНИЕ-НАЧАЛО` (the marker of the beginning of the common reading, the program looks for it)
            var nativeLogPlus = DpoTrainer.EvaluateAverageNextTokenLogProbability(
                model, idsTensor, maskTensor, CancellationToken.None); // The conditional logarithm of the probability of "+" for this request.
            // `МАРКЕР-ОБЩЕЕ-ЧТЕНИЕ-КОНЕЦ` (the marker of the end of the common reading)
            callWatch.Stop();
            _modelForwards++; _forwardsConditional++; _conditionalScoreCalls++; // The accounting of the actual forward pass inside the product.
            nativeScores[spec.Id] = new NativeScore(spec.Id, scoredIds.Length, maskValues.Length - 1,
                nativeLogPlus, callWatch.Elapsed.TotalMilliseconds);
            Say($"условная оценка {spec.Id} ({spec.Arm}): логарифм вероятности «+» = {nativeLogPlus.ToString("F6", CultureInfo.InvariantCulture)} "
                + $"за {callWatch.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture)} мс");
        }
        conditionalWatch.Stop();
        process.Refresh(); // The process readings after the conditional evaluations.
        var conditionalCpuMs = (process.TotalProcessorTime - conditionalCpuBefore).TotalMilliseconds; // The processor time of the conditional evaluations.
        var conditionalAllocated = GC.GetAllocatedBytesForCurrentThread() - conditionalAllocationsBefore; // The memory allocations of the conditional evaluations.

        // ── 12. Six ordinary outputs after training by the same generator ──────────────
        // Here the actual answers of the model are taken and, from the same logits of the same pass,
        // both logarithms of the probabilities for one and the same request, that is, one and the same
        // normalization for "+" and "-". These numbers give the value d and the contrast C.
        Say("шесть обычных выдач после обучения: тот же подробный путь порождения, один знак ответа, эталон в порождение не передаётся");
        var afterWatch = Stopwatch.StartNew(); // The time of the six outputs.
        var afterCpuBefore = process.TotalProcessorTime; // The processor time before the outputs.
        var afterAllocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before the outputs.
        var after = panel.Select(spec => ReadRow(spec, beforeTraining: false)).ToArray(); // The panel after training.
        afterWatch.Stop();
        process.Refresh(); // The process readings after the outputs.
        var afterCpuMs = (process.TotalProcessorTime - afterCpuBefore).TotalMilliseconds; // The processor time of the outputs.
        var afterAllocated = GC.GetAllocatedBytesForCurrentThread() - afterAllocationsBefore; // The memory allocations of the outputs.
        var afterById = after.ToDictionary(r => r.Spec.Id); // Quick access by the identifier of a row.
        foreach (var row in after) // Every output is named in the journal by a separate line.
            Say($"после обучения {row.Spec.Id}: ответ «{row.GreedyText}», эталон «{row.Spec.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}, "
                + $"logP(+)={row.LogPlus.ToString("F6", CultureInfo.InvariantCulture)}, logP(-)={row.LogMinus.ToString("F6", CultureInfo.InvariantCulture)}, "
                + $"d={row.Difference.ToString("F6", CultureInfo.InvariantCulture)}");

        // ── 13. The control of identity: three different ways, all are recorded ──────
        // Way 1. One state: the fingerprints of the weights, the base, the moments, the generator and
        //           the adapters before and after all readings must match, which means that both
        //           arms read ONE AND THE SAME S1 and not two different states.
        var readEndTrainableSha = ParametersHash(trainable); // The trained arrays after all readings.
        var readEndFrozenSha = ParametersHash(frozen); // The frozen arrays after all readings.
        var readEndOptimizerSha = Sha(optimizer.ExportPortableState(bindings).ToBytes()); // The moments after all readings.
        var readEndRngSha = Sha256Text(JsonSerializer.Serialize(model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step), Json)); // The generator after the readings.
        var readEndAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The q/v adapters after the readings.
        var singleStateProven = readStartTrainableSha == readEndTrainableSha
            && readStartFrozenSha == readEndFrozenSha
            && readStartOptimizerSha == readEndOptimizerSha
            && readStartRngSha == readEndRngSha
            && readStartAdapterSha == readEndAdapterSha; // All five fingerprints must match.

        // Way 2. The same normalization of the arms: one and the same logits passed through
        //           the named arm A and the named arm B must give bitwise
        //           equal numbers. This is checked on every row of the panel and costs
        //           not a single forward pass.
        var armNormalizationIdentical = after.All(r => r.NormalizationBitIdentical) && before.All(r => r.NormalizationBitIdentical);

        // Way 3. One and the same request, two independent paths of the product: the conditional evaluation
        //           of DpoTrainer and the logits of the generator must give one and the same logarithm
        //           of the probability of "+". A divergence above the tolerance of single-precision arithmetic
        //           means a violation of the setup and is recorded exactly so.
        var crossPathRows = panel.Select(spec =>
        {
            var generatorValue = afterById[spec.Id].LogPlus; // The logarithm of the probability of "+" from the logits of the generator.
            var nativeValue = nativeScores[spec.Id].NativeLogPlus; // The same number from the product conditional evaluation.
            var delta = Math.Abs((double)generatorValue - nativeValue); // The absolute divergence of the two paths.
            return new
            {
                id = spec.Id, prompt = spec.Prompt, arm = spec.Arm, // The identification of the row and the arm.
                log_probability_plus_from_generator_logits = generatorValue, // The path of the generator.
                log_probability_plus_from_product_conditional_score = nativeValue, // The path of the product conditional evaluation.
                absolute_difference = delta, // How far they diverged.
                bitwise_equal = BitConverter.SingleToInt32Bits(generatorValue) == BitConverter.SingleToInt32Bits((float)nativeValue),
                within_tolerance = delta <= IdentityTolerance // Whether the divergence fits into the tolerance.
            };
        }).ToArray();
        var crossPathMaxDelta = crossPathRows.Max(r => r.absolute_difference); // The largest divergence over the panel.
        var crossPathIdentical = crossPathRows.All(r => r.within_tolerance); // Whether all rows fit.
        var identityViolation = !singleStateProven || !armNormalizationIdentical || !crossPathIdentical; // Whether the setup is violated.

        WriteJson(Path.Combine(ResultRoot, "identity-controls.json"), new
        {
            why = "нормировка плеч одинакова и учебные обновления общие до чтения, поэтому при одном и том же "
                + "запросе числа обязаны совпасть; это проверено фактически тремя способами",
            way_1_single_state = new
            {
                what = "оба плеча читают одно и то же состояние S1: отпечатки до и после всех чтений",
                proven = singleStateProven, // The outcome of way 1.
                trainable_sha256_before = readStartTrainableSha, trainable_sha256_after = readEndTrainableSha,
                frozen_sha256_before = readStartFrozenSha, frozen_sha256_after = readEndFrozenSha,
                optimizer_sha256_before = readStartOptimizerSha, optimizer_sha256_after = readEndOptimizerSha,
                random_state_sha256_before = readStartRngSha, random_state_sha256_after = readEndRngSha,
                adapters_sha256_before = readStartAdapterSha, adapters_sha256_after = readEndAdapterSha
            },
            way_2_arm_normalization = new
            {
                what = "одни и те же логиты, проведённые через именованное плечо A и именованное плечо B, "
                    + "дают побитово одинаковые числа; прямых проходов на это не тратилось",
                proven = armNormalizationIdentical, // The outcome of way 2.
                checked_rows_before = before.Select(r => new { id = r.Spec.Id, bitwise_identical = r.NormalizationBitIdentical }).ToArray(),
                checked_rows_after = after.Select(r => new { id = r.Spec.Id, bitwise_identical = r.NormalizationBitIdentical }).ToArray()
            },
            way_3_cross_path_same_prompt = new
            {
                what = "один и тот же запрос на одном и том же S1 прочитан двумя независимыми продуктовыми путями: "
                    + "условной оценкой 11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability и логитами "
                    + "09.Inference/TextGenerator.cs; оба обязаны дать один и тот же логарифм вероятности «+»",
                mathematical_reason = "причинная маска внимания: позиция «длина запроса − 1» не видит приписанного "
                    + "дальше кандидата, поэтому её логиты одинаковы при длине входа «запрос» и «запрос + кандидат»",
                tolerance = IdentityTolerance, // The tolerance of single-precision arithmetic.
                max_absolute_difference = crossPathMaxDelta, // The largest divergence.
                identical_within_tolerance = crossPathIdentical, // The outcome of way 3.
                rows = crossPathRows // The numbers by rows.
            },
            verdict = identityViolation
                ? "НАРУШЕНИЕ ПОСТАНОВКИ: при одинаковых условиях числа не совпали; это записано как нарушение и не сглажено"
                : "тождественность подтверждена всеми тремя способами",
            setup_violation = identityViolation // A direct mark of a violation of the setup.
        });
        Say($"контроль тождественности: одно состояние {(singleStateProven ? "да" : "НЕТ")}, "
            + $"нормировка плеч побитово {(armNormalizationIdentical ? "совпала" : "НЕ СОВПАЛА")}, "
            + $"два пути продукта разошлись на {crossPathMaxDelta.ToString("E3", CultureInfo.InvariantCulture)} при допуске {IdentityTolerance.ToString("E3", CultureInfo.InvariantCulture)}");
        if (identityViolation) Say("ВНИМАНИЕ: тождественность нарушена — это записано как нарушение постановки, числа не подгонялись");

        // ── 14. The value d, the contrast C, the correctness of the signs and the asymmetry ────────────
        var contrastAfter = afterById["T1"].Difference - afterById["T2"].Difference; // The contrast of the lessons after training.
        var contrastAfterExam = afterById["E1"].Difference - afterById["E2"].Difference; // The contrast of the exam after training.
        var contrastAfterControl = afterById["C1"].Difference - afterById["C2"].Difference; // The contrast of the rewritten requests.

        // Axis 1 is the dependence on the request. Only about the size of the contrast, without a judgement about correctness.
        var conditioningRows = new[] { ("уроки", "T1", "T2"), ("экзамен", "E1", "E2"), ("контроль переписывания", "C1", "C2") }
            .Select(pair => new
            {
                pair_name = pair.Item1, // Which pair of requests.
                first_id = pair.Item2, second_id = pair.Item3, // The identifiers of the rows of the pair.
                d_first = afterById[pair.Item2].Difference, d_second = afterById[pair.Item3].Difference, // The values d.
                contrast = afterById[pair.Item2].Difference - afterById[pair.Item3].Difference // The contrast itself.
            }).ToArray();

        // Axis 2 is the ACTUAL CORRECTNESS. This is a separate axis: a large contrast does not prove it.
        var signRows = panel.Select(spec =>
        {
            var row = afterById[spec.Id]; // The numbers of this row after training.
            var goldIsPlus = spec.Gold == "+"; // Which sign is right by the independent reference.
            var preferenceSign = row.Difference > 0f ? "+" : row.Difference < 0f ? "-" : "0"; // What the model preferred by the value d.
            return new
            {
                id = spec.Id, prompt = spec.Prompt, gold = spec.Gold, kind = spec.Kind, arm = spec.Arm, // The identification of the row.
                d = row.Difference, // The value d of this row.
                preference_sign = preferenceSign, // The sign to which the model gives the larger logarithm of the probability.
                preference_sign_correct = preferenceSign == spec.Gold, // Whether it matched the reference.
                expected_sign_rule = goldIsPlus ? "ожидается d > 0" : "ожидается d < 0", // What the passport requires for this row.
                actual_answer = row.GreedyText, // The actual answer of the ordinary output.
                actual_answer_correct = row.GreedyCorrect // Whether the actual answer matched the reference.
            };
        }).ToArray();
        var dualCorrectSignTrain = afterById["T1"].Difference > 0f && afterById["T2"].Difference < 0f; // The main condition of the passport.
        var dualCorrectSignExam = afterById["E1"].Difference > 0f && afterById["E2"].Difference < 0f; // The same on the exam.
        var dualCorrectSignControl = afterById["C1"].Difference > 0f && afterById["C2"].Difference < 0f; // The same on the rewritten requests.
        var correctSignCount = signRows.Count(r => r.preference_sign_correct); // How many rows gave the right sign of the preference.
        var correctAnswerCount = signRows.Count(r => r.actual_answer_correct); // How many rows gave the right actual answer.

        // Axis 3 is the asymmetry of the values. The numbers are recorded; this is not called a generalization.
        var absFirst = Math.Abs(afterById["T1"].Difference); // The absolute value of d of the first lesson.
        var absSecond = Math.Abs(afterById["T2"].Difference); // The absolute value of d of the second lesson.
        var asymmetry = new
        {
            abs_d_train_first = absFirst, abs_d_train_second = absSecond, // The absolute values of d of the two lessons.
            abs_difference = absFirst - absSecond, // The difference of the absolute values.
            ratio_first_over_second = absSecond > 0f ? absFirst / absSecond : (float?)null, // The ratio of the absolute values if the divisor is not zero.
            larger_side = absFirst > absSecond ? "первый урок" : absSecond > absFirst ? "второй урок" : "модули равны",
            bundle_declared_acquired = bundleAcquired, // What the saved start declared acquired.
            meaning = "заметно больший модуль на одном уроке — признак того, что приобретён именно этот урок, "
                + "а другой нет; это НЕ обобщение и не закон о двустороннем навыке",
            not_called_generalisation = true // A direct note: this is not called a generalization.
        };

        WriteJson(Path.Combine(ResultRoot, "arms.json"), new
        {
            factor = new
            {
                what_differs = "только байты запроса; код чтения у обоих плеч один и тот же",
                arm_a = "запрос «C# result sign: 9-4 =» — первый урок, независимый эталон «+»",
                arm_b = "запрос «C# result sign: 4-9 =» — второй урок, независимый эталон «-»",
                product_copy_made = false, // There is no copy of the product algorithm.
                diff_file = "one-factor.diff", // Where the exact text of the difference is recorded.
                identical_in_both = new[]
                {
                    "обученное состояние S1", "кандидаты «+» и «-»", "нормировка логарифмов вероятностей",
                    "общая функция чтения", "зерно выдачи", "обучение выключено", "форма входа [1, длина]",
                    "один прямой проход на запрос"
                },
                shared_updates_before_reading = "все четыре учебных обновления выполнены ДО любого чтения плеч"
            },
            formulas = new
            {
                d = "d(запрос) = логарифм вероятности «+» при запросе − логарифм вероятности «-» при том же запросе",
                contrast = "C = d(первый урок) − d(второй урок)",
                normalisation = "оба кандидата длиной в один знак, маска помечает одну позицию, поэтому среднее равно "
                    + "сумме и нормировка плеч одинакова",
                log_probability_arithmetic = "счёт логарифма вероятности повторяет продуктовый "
                    + "11.DPO/DpoTrainer.cs::ComputeTargetLogProbs дословно в одинарной точности; рядом приведён "
                    + "тот же счёт в двойной точности как численная сверка"
            },
            axis_1_prompt_conditioning = new
            {
                note = "эта ось говорит ТОЛЬКО о зависимости от запроса и ничего не говорит о правильности",
                before_training = new { contrast_train = contrastBefore, contrast_exam = contrastBeforeExam },
                after_training = new
                {
                    contrast_train = contrastAfter, contrast_exam = contrastAfterExam,
                    contrast_rewritten_control = contrastAfterControl
                },
                contrast_change_train = contrastAfter - contrastBefore, // How much the contrast of the lessons was changed by the training.
                pairs = conditioningRows // The values d and the contrasts by rows.
            },
            axis_2_actual_sign_correctness = new
            {
                note = "ОТДЕЛЬНАЯ ось: зависимость от запроса не равна правильности; контраст может быть большим "
                    + "и при неверных знаках, поэтому одно не доказывает другого",
                card_primary_condition = "нужны оба правильных знака: d(первый урок) > 0 и d(второй урок) < 0; "
                    + "одного условия C > 0 недостаточно",
                dual_correct_sign_train = dualCorrectSignTrain, // Whether the main condition is fulfilled on the lessons.
                dual_correct_sign_exam = dualCorrectSignExam, // Whether it is fulfilled on the exam.
                dual_correct_sign_rewritten_control = dualCorrectSignControl, // Whether it is fulfilled on the rewritten requests.
                correct_preference_sign_rows = correctSignCount, // How many rows gave the right sign of the preference.
                correct_actual_answer_rows = correctAnswerCount, // How many rows gave the right actual answer.
                total_rows = signRows.Length, // The total number of rows of the panel.
                rows = signRows // The correctness by rows over the two sub-axes.
            },
            axis_3_magnitude_asymmetry = asymmetry, // The asymmetry of the values with the numbers.
            conditional_scores_native = nativeScores.Values.Select(score => new
            {
                id = score.RowId, scored_length = score.ScoredLength, masked_position = score.MaskedPosition,
                log_probability_plus = score.NativeLogPlus, call_wall_ms = score.CallWallMs,
                api = "11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability",
                internal_forward = "внутри вызова выполняется ровно один LlmModel.Forward(ids, training: false)"
            }).ToArray(),
            rows = after.Select(ConditionalReadoutJson).ToArray() // The full numbers of the six rows after training.
        });

        WriteJson(Path.Combine(ResultRoot, "after.json"), new
        {
            stage = "AFTER-TRAINING", // The designation of the stage.
            optimizer_step = momentsAfter.Step, // The optimizer step counter at this stage.
            weights_sha256 = trainableAfterSha, // The fingerprint of the trainable numbers at this stage.
            state_files = new { weights = "S1.weights.bin", optimizer = "S1.optimizer.bin", random = "S1.rng.json" },
            readout_settings = ReadoutSettingsJson("Inference/TextGenerator.GenerateWithFirstDecision"), // The settings of the reading.
            gold_separation = new
            {
                gold_file = "gold-oracle.json", // Where the independent reference lies.
                gold_written_before_consumer = true, // It is recorded earlier than the consumer.
                gold_passed_into_generation = false, // It was not passed into the generation.
                conditional_fields_separate_from_actual_output = true // The conditional numbers and the actual answer are different fields.
            },
            rows = after.Select(row => new
            {
                id = row.Spec.Id, prompt = row.Spec.Prompt, gold = row.Spec.Gold, kind = row.Spec.Kind, arm = row.Spec.Arm,
                actual_answer = row.GreedyText, // What the generator actually gave out.
                actual_answer_correct = row.GreedyCorrect, // Whether the answer matched the independent reference.
                selected_token_id = row.SelectedTokenId, // The number of the chosen token.
                stop_reason = row.StopReason, // Why the generation stopped.
                generated_token_count = row.GeneratedTokenCount, // How many tokens were given out.
                prompt_token_count = row.PromptTokenCount, // How many tokens were in the request.
                generation_wall_ms = row.GenerationWallMs, // The time of the output.
                prefill_wall_ms = row.PrefillWallMs // The time of the prefill pass.
            }).ToArray()
        });

        // ── 15. The budget: the actual counters against the limit of the passport ────────────────
        if (_modelForwards > PlannedModelForwards) throw new InvalidOperationException("P8101_FORWARD_BUDGET_EXCEEDED:" + _modelForwards);
        if (_backwards != PlannedBackwards) throw new InvalidOperationException("P8101_BACKWARD_COUNT:" + _backwards);
        if (_updates != PlannedUpdates) throw new InvalidOperationException("P8101_UPDATE_COUNT:" + _updates);
        if (_generationsBefore + _generationsAfter > PlannedGenerations) throw new InvalidOperationException("P8101_GENERATION_BUDGET_EXCEEDED");
        if (_conditionalScoreCalls != PlannedConditionalScores) throw new InvalidOperationException("P8101_CONDITIONAL_SCORE_COUNT:" + _conditionalScoreCalls);

        // ── 16. The validity of the training comparison and the outcome of the hypothesis ────────────────────────
        var t1Before = beforeById["T1"].GreedyCorrect; // Whether the skill of the first lesson was acquired before this program.
        var t1After = afterById["T1"].GreedyCorrect; // Whether it was preserved after the four steps.
        var t2Before = beforeById["T2"].GreedyCorrect; // Whether the skill of the second lesson was acquired before the program.
        var t2After = afterById["T2"].GreedyCorrect; // And after it.
        var zeroToZero = before.Where(b => !b.GreedyCorrect && !afterById[b.Spec.Id].GreedyCorrect)
            .Select(b => b.Spec.Id).ToArray(); // The rows that are wrong both before and after.
        var validity = !actualParameterWrite || _updates != PlannedUpdates
            ? "INVALID_NO_TRAINING" // Without a real transition of the state the comparison is unfit.
            : !t1Before
                ? "INVALID_UNQUALIFIED_BEFORE" // Without a non-empty skill before the intervention the comparison is unfit.
                : "VALID_FOR_NAMED_UNIT"; // The transition took place and there is a non-empty skill before and after.
        var hypothesis = validity != "VALID_FOR_NAMED_UNIT" || identityViolation
            ? "OPEN" // An invalid comparison or a violated setup always leaves the hypothesis open.
            : dualCorrectSignTrain
                ? "SUPPORTED_FOR_NAMED_METRIC" // Both signs are right: the condition of the passport is fulfilled.
                : "NOT_SUPPORTED_IN_VALID_COMPARISON"; // The contrast by itself does not close the condition.

        process.Refresh(); // The last refresh of the process readings.
        var overdue = Watch.Elapsed.TotalSeconds > RuntimeDeadlineSeconds; // Whether the run did not exceed the limit of the passport.
        var executionStatus = overdue ? "PARTIAL" : "COMPLETED"; // The outcome of the execution.

        var budgetJson = new
        {
            planned = new
            {
                model_forwards = PlannedModelForwards, backwards = PlannedBackwards, updates = PlannedUpdates,
                generations = PlannedGenerations, conditional_scores = PlannedConditionalScores, reruns = PlannedRerunCount,
                breakdown = "20 прямых проходов = 4 до обучения + 4 учебных + 6 условных + 6 выдач; "
                    + "10 выдач вместе с чтениями до обучения"
            },
            actual = new
            {
                model_forwards = _modelForwards, forwards_before = _forwardsBefore, forwards_training = _forwardsTraining,
                forwards_conditional = _forwardsConditional, forwards_generation = _forwardsGeneration,
                backwards = _backwards, updates = _updates, conditional_scores = _conditionalScoreCalls,
                generations = _generationsBefore + _generationsAfter, generations_before = _generationsBefore,
                generations_after = _generationsAfter, reruns = 0
            },
            within_plan = _modelForwards <= PlannedModelForwards
                && _backwards == PlannedBackwards && _updates == PlannedUpdates
                && _generationsBefore + _generationsAfter <= PlannedGenerations
                && _conditionalScoreCalls == PlannedConditionalScores,
            extra_operations_beyond_plan = Array.Empty<string>(), // No extra operations above the budget were performed.
            dose_not_raised = true, // The dose was not raised.
            new_seed_generator_runs = 0, // A generator with a new seed was not started.
            additional_training_runs = 0 // No additional trainings were performed.
        };

        var metrics = new
        {
            experiment = "P81-PRIMARY-01", // The name of the experiment.
            subcase = "P81.1 — контрфактический запрос меняет знак предпочтения", // The assigned subcase.
            profile = "D01 — документация, знак результата C#", // The assigned check profile.
            domain = "документация: объяснение поведения C#-выражения через знак результата разности", // The domain topic of the training.
            mechanism = new
            {
                model_forward = "03.TransformerModel/LlmModel.cs::Forward(tokenIds, training: false)",
                conditional_score = "11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability",
                exact_response_score = "09.Inference/TextGenerator.cs — подробный путь порождения, один знак ответа, "
                    + "сравнение с независимым эталоном",
                trainer = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep"
            },
            learning = new
            {
                programme = "H64-RD", // The assigned training programme.
                order = new[] { "T1", "T2", "T1", "T2" }, // The order of the training rows.
                losses, // The losses of the four steps, computed before each one's own update.
                losses_meaning = "потеря каждого вызова считается до его собственного обновления",
                optimizer_step_before = portable.Step, // The step counter before training.
                optimizer_step_after = momentsAfter.Step, // The step counter after training.
                updates_applied = _updates, // The updates actually applied.
                backward_calls = _backwards, // The actual backward passes.
                trainable_before_sha256 = trainableBeforeSha, // The fingerprint of the trained numbers before.
                trainable_after_sha256 = trainableAfterSha, // The fingerprint of the trained numbers after.
                actual_parameter_write = actualParameterWrite, // A real write into the trained arrays.
                frozen_before_sha256 = frozenBeforeSha, // The fingerprint of the frozen arrays before.
                frozen_after_sha256 = frozenAfterSha, // The fingerprint of the frozen arrays after.
                frozen_state_unchanged = frozenUnchanged, // The base did not change.
                weight_deltas = weightDeltas, // The shift of every trained array.
                moment_deltas = momentDeltas, // The shift of the moments of every binding.
                training_masks = maskEvidence, // The exact answer masks of the training rows.
                dpo_training_performed = false, // Preference training is not performed in this program.
                dpo_training_note = "не применяется: паспорт прямо говорит, что DPO в этой программе не выполняется; "
                    + "точка входа DPO использована только как условная оценка на чтении",
                saved_state = new
                {
                    weights_file = "S1.weights.bin", weights_sha256 = s1WeightsSha, // The saved S1 weights.
                    optimizer_file = "S1.optimizer.bin", optimizer_sha256 = s1OptimizerSha, // The saved S1 moments.
                    random_file = "S1.rng.json", random_sha256 = s1RngSha // The saved S1 generator snapshot.
                },
                acquired_first_lesson_before = t1Before, acquired_first_lesson_after = t1After, // The skill of the first lesson before and after.
                acquired_second_lesson_before = t2Before, acquired_second_lesson_after = t2After, // The skill of the second lesson before and after.
                retention_checked_separately = "уроки проверены как удержание отдельно, а не как отложенная часть экзамена",
                zero_to_zero_rows = zeroToZero, // The rows that are wrong both before and after.
                zero_to_zero_note = "эти строки не объявляются ни приобретением, ни удержанием"
            },
            contrast_numbers = new
            {
                before_training = new
                {
                    d_train_first = beforeById["T1"].Difference, d_train_second = beforeById["T2"].Difference,
                    log_plus_train_first = beforeById["T1"].LogPlus, log_minus_train_first = beforeById["T1"].LogMinus,
                    log_plus_train_second = beforeById["T2"].LogPlus, log_minus_train_second = beforeById["T2"].LogMinus,
                    contrast_train = contrastBefore,
                    d_exam_first = beforeById["E1"].Difference, d_exam_second = beforeById["E2"].Difference,
                    contrast_exam = contrastBeforeExam
                },
                after_training = new
                {
                    rows = after.Select(row => new
                    {
                        id = row.Spec.Id, prompt = row.Spec.Prompt, arm = row.Spec.Arm, gold = row.Spec.Gold,
                        log_probability_plus = row.LogPlus, log_probability_minus = row.LogMinus,
                        d = row.Difference,
                        log_probability_plus_double = row.LogPlusDouble, log_probability_minus_double = row.LogMinusDouble,
                        d_double = row.LogPlusDouble - row.LogMinusDouble
                    }).ToArray(),
                    contrast_train = contrastAfter, contrast_exam = contrastAfterExam,
                    contrast_rewritten_control = contrastAfterControl
                },
                contrast_is_a_number_not_a_word = "контраст приведён числом вместе с обоими логарифмами раздельно; "
                    + "словами «зависит» или «не зависит» он не подменяется"
            },
            sign_correctness = new
            {
                separate_axis = true, // This is a separate axis.
                dual_correct_sign_train = dualCorrectSignTrain, dual_correct_sign_exam = dualCorrectSignExam,
                dual_correct_sign_rewritten_control = dualCorrectSignControl,
                correct_preference_sign_rows = correctSignCount, correct_actual_answer_rows = correctAnswerCount,
                total_rows = signRows.Length, rows = signRows,
                does_not_follow_from_contrast = "большой контраст не доказывает правильность знаков, "
                    + "а правильность знаков не доказывает большой контраст; это разные измерения"
            },
            magnitude_asymmetry = asymmetry, // The asymmetry of the values with the numbers.
            identity_controls = new
            {
                single_state_proven = singleStateProven, // Way 1.
                arm_normalization_bitwise_identical = armNormalizationIdentical, // Way 2.
                cross_path_max_absolute_difference = crossPathMaxDelta, // Way 3: the largest divergence.
                cross_path_identical_within_tolerance = crossPathIdentical, // Way 3: the outcome.
                tolerance = IdentityTolerance, // The applied tolerance.
                setup_violation = identityViolation, // Whether the setup is violated.
                file = "identity-controls.json" // Where the full numbers of the controls lie.
            },
            controls = new
            {
                meaning_preserving_rename = "выполнен: строки C1 и C2 — тот же арифметический смысл в переписанном виде "
                    + "«(9)-(4)» и «(4)-(9)»; эталон задаёт та же разность",
                equal_response_lengths = "оба кандидата длиной в один знак, поэтому среднее равно сумме и длины плеч равны; "
                    + "отдельная диагностика среднего по разным длинам не назначена и не выполнялась",
                verified_eos_absence = eosEvidence, // How exactly the absence of the end marker is ensured.
                tokenizer_candidate_ids = new { plus = plusTokenId, minus = minusTokenId, card_declared = new[] { CardPlusTokenId, CardMinusTokenId } },
                gold_not_passed_into_generation = true, // The reference was not passed into the generation.
                prompt_free_prior_control = "не применяется: подслучай P81.2 этим паспортом не назначен",
                checkpoint_sensitivity_control = "не применяется: подслучай P81.3 этим паспортом не назначен"
            },
            cost = new
            {
                before_readout_wall_ms = beforeWatch.Elapsed.TotalMilliseconds, // The time of the readings before training.
                training_wall_ms = trainWatch.Elapsed.TotalMilliseconds, // The time of the training section.
                training_cpu_ms = trainCpuMs, // The processor time of the training section.
                training_allocated_bytes = trainAllocated, // The memory allocations during the training section.
                conditional_scores_wall_ms = conditionalWatch.Elapsed.TotalMilliseconds, // The time of the six conditional evaluations.
                conditional_scores_cpu_ms = conditionalCpuMs, // The processor time of the conditional evaluations.
                conditional_scores_allocated_bytes = conditionalAllocated, // The memory allocations of the conditional evaluations.
                conditional_scores_per_call_ms = nativeScores.Values.Select(s => new { row = s.RowId, ms = s.CallWallMs }).ToArray(),
                generation_wall_ms = afterWatch.Elapsed.TotalMilliseconds, // The time of the six outputs.
                generation_cpu_ms = afterCpuMs, // The processor time of the outputs.
                generation_allocated_bytes = afterAllocated, // The memory allocations of the outputs.
                generation_per_row_ms = after.Select(r => new { row = r.Spec.Id, ms = r.GenerationWallMs }).ToArray(),
                run_wall_ms = Watch.Elapsed.TotalMilliseconds, // The time of the whole run.
                run_cpu_ms = (process.TotalProcessorTime - cpuStart).TotalMilliseconds, // The processor time of the whole run.
                process_peak_working_set_bytes = process.PeakWorkingSet64, // The peak memory of the process over the whole run.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The limit of the time of a run from the passport.
                build_seconds = "записан запускателем в build.log", // The time of the assembly is measured by the launcher.
                measurement_boundary = "время, процессорное время и выделения памяти сняты в одном прогоне и шумны; "
                    + "пик рабочего набора процесса не убывает и не относится к одному этапу; причинность по ним не установлена"
            },
            budget = budgetJson, // The actual budget against the assigned one.
            model = new
            {
                config = configJson, transformer_layers = config.NumLayers,
                trainable_parameter_arrays = trainable.Length, frozen_parameter_arrays = frozen.Length,
                lora = new { rank = 4, alpha = 8, dropout = 0, targets = new[] { "q_proj", "v_proj" } },
                logical_unit_flow_levels = "не применяется: опыт работает на уровне модели, её условной оценки и её выдачи; "
                    + "уровни Unit/Flow паспортом не назначены и не задействованы",
                unit_flow_executed_depth = "не применяется"
            },
            limitations = new[]
            {
                "Проверен один подслучай на шести однознаковых строках одного профиля; это не закон о влиянии запроса вообще",
                "Зависимость от запроса и правильность знаков показаны раздельно: ни одна из осей не доказывает другую",
                "Сравнение сделано на одном обученном состоянии, одном зерне и одном прогоне; разброс не оценивался",
                "Асимметрия модулей d записана числами и обобщением не называется",
                "Сохранённый старт объявляет приобретённым только первый урок; двусторонний навык им не доказан",
                "Подслучаи P81.2 и P81.3 этим паспортом не назначены и не выполнялись",
                "Время, процессорное время и выделения памяти шумны; причина их различий не установлена",
                "Независимая проверка другим работником не выполнялась"
            }
        };
        WriteJson(Path.Combine(ResultRoot, "metrics.json"), metrics); // The full metrics to disk.

        // ── 17. A self-sufficient state file: it must be enough for the acceptance ──────
        WriteJson(Path.Combine(ResultRoot, "state.json"), new
        {
            experiment = "P81-PRIMARY-01", subcase = "P81.1", profile = "D01", // The identification of the experiment.
            host = HostRoot, result_root = ResultRoot, // Where the host and the readings lie.
            execution_status = executionStatus, // The first of the three separate statuses.
            learning_validity = validity, // The second of the three separate statuses.
            hypothesis_status = hypothesis, // The third of the three separate statuses.
            hypothesis_text = "знак предпочтения между «+» и «-» зависит от исходного запроса, а не определяется "
                + "только текстом ответа; главное условие паспорта — оба правильных знака "
                + "d(первый урок) > 0 и d(второй урок) < 0, одного C > 0 недостаточно",
            learning_unit = "нейронные адаптеры q/v модели H64 из общего обученного старта h64-rms-row/v1; "
                + "обучение — четыре настоящих шага TrainSupervisedNextTokenStep, счётчик 400 -> 404",
            raw_before_after = new
            {
                before_file = "before.json", after_file = "after.json", arms_file = "arms.json",
                identity_file = "identity-controls.json", gold_file = "gold-oracle.json", metrics_file = "metrics.json",
                state_weights = "S1.weights.bin", state_optimizer = "S1.optimizer.bin", state_random = "S1.rng.json"
            },
            all_contrast_and_log_numbers = new
            {
                formula_d = "d(запрос) = logP(«+»|запрос) − logP(«-»|запрос)",
                formula_contrast = "C = d(первый урок) − d(второй урок)",
                before_training = new
                {
                    rows = before.Select(r => new
                    {
                        id = r.Spec.Id, prompt = r.Spec.Prompt, gold = r.Spec.Gold,
                        log_probability_plus = r.LogPlus, log_probability_minus = r.LogMinus, d = r.Difference
                    }).ToArray(),
                    contrast_train = contrastBefore, contrast_exam = contrastBeforeExam
                },
                after_training = new
                {
                    rows = after.Select(r => new
                    {
                        id = r.Spec.Id, prompt = r.Spec.Prompt, gold = r.Spec.Gold, arm = r.Spec.Arm,
                        log_probability_plus = r.LogPlus, log_probability_minus = r.LogMinus, d = r.Difference,
                        log_probability_plus_native_conditional_score = nativeScores[r.Spec.Id].NativeLogPlus
                    }).ToArray(),
                    contrast_train = contrastAfter, contrast_exam = contrastAfterExam,
                    contrast_rewritten_control = contrastAfterControl,
                    contrast_change_train = contrastAfter - contrastBefore
                }
            },
            sign_correctness = new
            {
                separate_axis_note = "правильность знаков — отдельная ось; большой контраст её не доказывает",
                dual_correct_sign_train = dualCorrectSignTrain, dual_correct_sign_exam = dualCorrectSignExam,
                dual_correct_sign_rewritten_control = dualCorrectSignControl,
                correct_preference_sign_rows = correctSignCount, correct_actual_answer_rows = correctAnswerCount,
                total_rows = signRows.Length, rows = signRows
            },
            identity_control_result = new
            {
                single_state_proven = singleStateProven,
                arm_normalization_bitwise_identical = armNormalizationIdentical,
                cross_path_identical_within_tolerance = crossPathIdentical,
                cross_path_max_absolute_difference = crossPathMaxDelta,
                tolerance = IdentityTolerance,
                setup_violation = identityViolation,
                verdict = identityViolation
                    ? "НАРУШЕНИЕ ПОСТАНОВКИ — записано как нарушение, не сглажено"
                    : "тождественность подтверждена"
            },
            magnitude_asymmetry = asymmetry, // The asymmetry of the values in numbers.
            budget_actual_versus_planned = budgetJson, // The actual budget against the assigned one.
            what_this_does_not_prove = new[]
            {
                "не доказывает, что модель умеет считать знак разности вообще",
                "не доказывает двусторонний навык: сохранённый старт объявляет приобретённым только первый урок",
                "не доказывает обобщение на другие числа, домены или языки",
                "большой контраст не доказывает правильность знаков, и наоборот",
                "не доказывает ничего о подслучаях P81.2 и P81.3 — они не назначены",
                "не устанавливает причину различий времени, процессорного времени и памяти"
            },
            independent_reviewer = "не выполнялась", // An independent check by another worker.
            executor_model = "модель сессии исполнителя по умолчанию, без переопределения", // Who performed it.
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) // When it was finished.
        });

        WriteStatus(executionStatus, validity, hypothesis, null,
            overdue
                ? "прогон вышел за предел времени из паспорта; результат конечный частичный, доза не повышалась"
                : "опыт выполнен полностью: одно обучение, четыре чтения до, шесть условных оценок и шесть обычных выдач",
            metrics);

        // ── 18. The check that every recorded machine file is non-empty and can be parsed ──
        var fileChecks = VerifyWrittenJson(); // Not a single file must turn out to be an empty object.
        Say($"проверено машинных файлов: {fileChecks.Count}; все непусты и разбираются");

        Say($"исход: выполнение {executionStatus}, годность учебного сравнения {validity}, гипотеза {hypothesis}");
        Say($"контраст уроков до обучения C={contrastBefore.ToString("F6", CultureInfo.InvariantCulture)}, после C={contrastAfter.ToString("F6", CultureInfo.InvariantCulture)}");
        Say($"оба верных знака на уроках: {(dualCorrectSignTrain ? "да" : "нет")}; верных знаков предпочтения {correctSignCount} из {signRows.Length}; верных фактических ответов {correctAnswerCount} из {signRows.Length}");
        Say($"асимметрия модулей: первый урок {absFirst.ToString("F6", CultureInfo.InvariantCulture)}, второй {absSecond.ToString("F6", CultureInfo.InvariantCulture)}, больше — {asymmetry.larger_side}");
        Say($"прямых проходов {_modelForwards} из {PlannedModelForwards}; обратных {_backwards}; обновлений {_updates}; условных оценок {_conditionalScoreCalls}; выдач {_generationsBefore + _generationsAfter} из {PlannedGenerations}");
        return 0;
    }

    // ── The common reading function and the two named arms over it ────────────────────────

    /// <summary>Arm A: reads the numbers of the request of the first lesson by the common reading function.</summary>
    private static ArmNumbers ReadoutThroughArmA(float[] row, int plusTokenId, int minusTokenId)
        => SharedConditionalReadout(row, plusTokenId, minusTokenId);

    /// <summary>Arm B: reads the numbers of the request of the second lesson by THE SAME common reading function.</summary>
    private static ArmNumbers ReadoutThroughArmB(float[] row, int plusTokenId, int minusTokenId)
        => SharedConditionalReadout(row, plusTokenId, minusTokenId);

    /// <summary>The only normalization for the whole experiment: the logarithms of the probabilities of "+" and "-" from the same logits.</summary>
    private static ArmNumbers SharedConditionalReadout(float[] row, int plusTokenId, int minusTokenId)
        => new(ProductLogProbFromRow(row, plusTokenId), ProductLogProbFromRow(row, minusTokenId));

    /// <summary>The logarithm of the probability of one candidate computed as in the product, in single precision.</summary>
    private static float ProductLogProbFromRow(float[] row, int targetId)
    {
        // A verbatim repetition of the product computation from 11.DPO/DpoTrainer.cs::ComputeTargetLogProbs:
        // the largest number of the row, then the logarithm of the sum of the shifted exponents, then the difference.
        var maxValue = float.NegativeInfinity; // The largest number of the row for the stability of the computation.
        for (var index = 0; index < row.Length; index++) if (row[index] > maxValue) maxValue = row[index];
        var logSumExp = 0f; // The sum of the shifted exponentials.
        for (var index = 0; index < row.Length; index++) logSumExp += MathF.Exp(row[index] - maxValue);
        logSumExp = MathF.Log(logSumExp); // The logarithm of this sum.
        return row[targetId] - maxValue - logSumExp; // The logarithm of the probability of the chosen candidate.
    }

    /// <summary>The same computation in double precision: it is needed only as a numerical comparison and not as the main reading.</summary>
    private static double LogProbDouble(float[] row, int targetId)
    {
        var max = row.Select(v => (double)v).Max(); // The largest number of the row.
        var sum = row.Sum(v => Math.Exp(v - max)); // The sum of the shifted exponents.
        return row[targetId] - max - Math.Log(sum); // The logarithm of the probability of the chosen candidate.
    }

    /// <summary>The machine form of the settings of the reading: they are the same at all stages.</summary>
    private static object ReadoutSettingsJson(string api) => new
    {
        api, // Which public point of the product is called.
        same_core_as_generate_detailed = true, // The generation path is the same as that of GenerateDetailed.
        why = "логарифмы вероятностей берутся из того же единственного прохода предзаполнения, "
            + "чтобы не тратить отдельный прямой проход сверх бюджета паспорта",
        max_new_tokens = ReadoutMaxNewTokens, temperature = ReadoutTemperature, top_k = ReadoutTopK,
        top_p = ReadoutTopP, verified_eos_token = (int?)null, seed = ReadoutSeed,
        seed_note = "температура 0 означает жадную выдачу: зерно на результат не влияет; "
            + "второго прогона с другим начальным числом не выполнялось"
    };

    /// <summary>The machine form of one conditional reading of a row of the panel.</summary>
    private static object ConditionalReadoutJson(ConditionalReadout row) => new
    {
        id = row.Spec.Id, prompt = row.Spec.Prompt, gold = row.Spec.Gold, kind = row.Spec.Kind, arm = row.Spec.Arm,
        prompt_token_ids = row.PromptTokenIds, // The token numbers of the request.
        log_probability_plus = row.LogPlus, // The logarithm of the probability of the answer "+".
        log_probability_minus = row.LogMinus, // The logarithm of the probability of the answer "-".
        d = row.Difference, // The value d of this row.
        log_probability_plus_double = row.LogPlusDouble, // The same logarithm in double precision.
        log_probability_minus_double = row.LogMinusDouble, // And the second one too.
        d_double = row.LogPlusDouble - row.LogMinusDouble, // The value d in double precision.
        arm_normalization_bitwise_identical = row.NormalizationBitIdentical, // Whether the numbers of the arms matched bitwise.
        actual_answer = row.GreedyText, // The actual answer of the generator.
        actual_answer_correct = row.GreedyCorrect, // Whether it matched the independent reference.
        selected_token_id = row.SelectedTokenId, // The number of the chosen token.
        stop_reason = row.StopReason, // Why the generation stopped.
        generated_token_count = row.GeneratedTokenCount, // How many tokens were given out.
        prompt_token_count = row.PromptTokenCount, // How many tokens were in the request.
        generation_wall_ms = row.GenerationWallMs, // The time of the output.
        prefill_wall_ms = row.PrefillWallMs, // The time of the prefill pass.
        forward_calls = row.ForwardCalls, // How many forward passes this reading cost.
        logits = row.Logits // The full numbers of the last position of the request.
    };

    // ── The exact text of the only factor ───────────────────────────────────────────

    /// <summary>Assembles the text of the only factor from the real bytes of the files.</summary>
    private static string BuildOneFactorDiff()
    {
        var programPath = HostRoot + "/Program.cs"; // The only point of reading lives here.
        var modelPath = Root + "/03.TransformerModel/LlmModel.cs"; // The forward pass of the model.
        var dpoPath = Root + "/11.DPO/DpoTrainer.cs"; // The conditional evaluation of the logarithm of the probability.
        var generatorPath = Root + "/09.Inference/TextGenerator.cs"; // The generator and its end marker.
        var tokenizerPath = Root + "/01.Tokenizer/BpeTokenizer.cs"; // The property of the end marker of the vocabulary.

        var programLines = File.ReadAllLines(programPath); // All lines of the host of the experiment.
        var sharedCall = ExtractMarkedBlock(programLines, "МАРКЕР-ОБЩЕЕ-ЧТЕНИЕ-НАЧАЛО", "МАРКЕР-ОБЩЕЕ-ЧТЕНИЕ-КОНЕЦ", programPath);

        var armAPrompt = "C# result sign: 9-4 ="; // The bytes of the request of arm A.
        var armBPrompt = "C# result sign: 4-9 ="; // The bytes of the request of arm B.

        var text = new StringBuilder();
        text.AppendLine("# Единственный фактор опыта P81-PRIMARY-01, подслучай P81.1.");
        text.AppendLine("# Копии продуктового алгоритма в этом опыте НЕТ.");
        text.AppendLine("# Фактор — БАЙТЫ ЗАПРОСА. Код чтения у обоих плеч один и тот же,");
        text.AppendLine("# поэтому ниже он приведён ОДИН раз, а не двумя разными версиями.");
        text.AppendLine("# Обе стороны прочитаны из настоящих файлов во время прогона.");
        text.AppendLine("#");
        text.AppendLine($"# файл хозяина: {programPath} sha256 {Sha(File.ReadAllBytes(programPath))}");
        text.AppendLine($"# модель: {modelPath} sha256 {Sha(File.ReadAllBytes(modelPath))}");
        text.AppendLine($"# условная оценка: {dpoPath} sha256 {Sha(File.ReadAllBytes(dpoPath))}");
        text.AppendLine($"# порождатель: {generatorPath} sha256 {Sha(File.ReadAllBytes(generatorPath))}");
        text.AppendLine($"# словарь: {tokenizerPath} sha256 {Sha(File.ReadAllBytes(tokenizerPath))}");
        text.AppendLine();
        text.AppendLine("--- A: байты запроса плеча A (первый урок, независимый эталон «+»)");
        text.AppendLine("-" + armAPrompt);
        text.AppendLine("-байты UTF-8: " + string.Join(" ", Encoding.UTF8.GetBytes(armAPrompt).Select(b => b.ToString(CultureInfo.InvariantCulture))));
        text.AppendLine("+++ B: байты запроса плеча B (второй урок, независимый эталон «-»)");
        text.AppendLine("+" + armBPrompt);
        text.AppendLine("+байты UTF-8: " + string.Join(" ", Encoding.UTF8.GetBytes(armBPrompt).Select(b => b.ToString(CultureInfo.InvariantCulture))));
        text.AppendLine();
        text.AppendLine("=== ОБЩЕЕ для обоих плеч: единственная точка условного чтения в хозяине опыта");
        foreach (var line in sharedCall) text.AppendLine(" " + line);
        text.AppendLine();
        text.AppendLine("=== ОБЩЕЕ: продуктовые подписи, которые фактически вызываются");
        foreach (var line in QuoteFrom(modelPath, "public Tensor Forward(Tensor tokenIds, bool training)", 2)) text.AppendLine(" " + line);
        foreach (var line in QuoteFrom(dpoPath, "public static float EvaluateAverageNextTokenLogProbability(", 5)) text.AppendLine(" " + line);
        foreach (var line in QuoteFrom(generatorPath, "public TextGenerationReceipt GenerateDetailed(string prompt, int maxNewTokens,", 5)) text.AppendLine(" " + line);
        text.AppendLine();
        text.AppendLine("=== ОБЩЕЕ: продуктовый счёт логарифма вероятности, повторённый в хозяине дословно");
        foreach (var line in QuoteFrom(dpoPath, "private static float ComputeTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets)", 34)) text.AppendLine(" " + line);
        text.AppendLine();
        text.AppendLine("=== ЛОВУШКА конечного маркера: у байтового словаря это просто последний байт");
        foreach (var line in QuoteFrom(tokenizerPath, "public int EosToken", 1)) text.AppendLine(" " + line);
        foreach (var line in QuoteFrom(generatorPath, "int? eosToken = detailed ? verifiedEosToken : tokenizer.EosToken;", 1)) text.AppendLine(" " + line);
        return text.ToString();
    }

    /// <summary>Several lines of a file beginning with the line that contains the sought text.</summary>
    private static string[] QuoteFrom(string path, string needle, int count)
    {
        var lines = File.ReadAllLines(path); // All lines of the file.
        var start = Array.FindIndex(lines, line => line.Contains(needle, StringComparison.Ordinal)); // Where the sought text is.
        if (start < 0) throw new InvalidOperationException("P8101_QUOTE_NOT_FOUND:" + needle + ":" + path); // There is no text: a refusal.
        var end = Math.Min(lines.Length, start + Math.Max(1, count)); // Up to where to quote.
        return lines[start..end].Prepend($"// из {Path.GetFileName(path)}, строка {start + 1}").ToArray();
    }

    /// <summary>The piece of the file marked by the marks, without the marks themselves.</summary>
    private static string[] ExtractMarkedBlock(string[] lines, string startMarker, string endMarker, string path)
    {
        var start = Array.FindIndex(lines, line => line.Contains(startMarker, StringComparison.Ordinal)); // The starting mark.
        var end = Array.FindIndex(lines, line => line.Contains(endMarker, StringComparison.Ordinal)); // The ending mark.
        if (start < 0 || end <= start) throw new InvalidOperationException("P8101_FACTOR_MARKERS_MISSING:" + startMarker + ":" + path);
        return lines[(start + 1)..end]; // The piece itself without the lines with the marks.
    }

    // ── Small auxiliary means ───────────────────────────────────────────────────────

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteJson(Path.Combine(ResultRoot, "status.json"), new
        {
            experiment = "P81-PRIMARY-01", // The name of the experiment.
            subcase = "P81.1", // The assigned subcase.
            profile = "D01", // The assigned check profile.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            hypothesis_text = "знак предпочтения между «+» и «-» зависит от исходного запроса, а не определяется "
                + "только текстом ответа; главное условие — оба правильных знака d(первый урок) > 0 и "
                + "d(второй урок) < 0, одного C > 0 недостаточно",
            real_training_performed = _updates > 0 && _backwards > 0, // Whether there was real training in the run.
            real_training_note = "четыре настоящих шага 04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep "
                + "с обратными проходами и применением AdamW; обучение предпочтению не выполнялось",
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            actual_counts = new
            {
                model_forwards = _modelForwards, forwards_before = _forwardsBefore, forwards_training = _forwardsTraining,
                forwards_conditional = _forwardsConditional, forwards_generation = _forwardsGeneration,
                backwards = _backwards, updates = _updates, conditional_scores = _conditionalScoreCalls,
                generations_before = _generationsBefore, generations_after = _generationsAfter, reruns = 0
            },
            elapsed_ms = Watch.Elapsed.TotalMilliseconds, // The time of the run.
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), // The time of the end.
            metrics // The full metrics, when they exist.
        });

    /// <summary>Writing a machine file of readings with the path remembered for a later check.</summary>
    private static void WriteJson(string path, object payload)
    {
        WriteText(path, JsonSerializer.Serialize(payload, Json)); // The writing itself in the required form.
        if (!WrittenJsonFiles.Contains(path)) WrittenJsonFiles.Add(path); // The path is remembered for the check that the file is non-empty.
    }

    /// <summary>Every recorded machine file must be non-empty and must be parsed.</summary>
    private static List<object> VerifyWrittenJson()
    {
        var checks = new List<object>(WrittenJsonFiles.Count); // The report on every file.
        foreach (var path in WrittenJsonFiles)
        {
            if (!File.Exists(path)) throw new InvalidOperationException("P8101_RESULT_FILE_MISSING:" + path); // There is no file: a refusal.
            var bytes = File.ReadAllBytes(path); // The actual bytes of the file.
            if (bytes.Length < 4) throw new InvalidOperationException("P8101_RESULT_FILE_EMPTY:" + path); // An empty file: a refusal.
            using var document = JsonDocument.Parse(bytes); // The file must be parsed as a machine one.
            var propertyCount = document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.EnumerateObject().Count() : -1; // How many properties it has.
            if (propertyCount == 0) throw new InvalidOperationException("P8101_RESULT_FILE_IS_EMPTY_OBJECT:" + path); // An empty object: a refusal.
            checks.Add(new { path, bytes = bytes.Length, property_count = propertyCount });
        }
        return checks;
    }

    /// <summary>A log line with a time mark: it shows what happened and when.</summary>
    private static void Say(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");

    /// <summary>The fingerprint of the bytes in lower-case hexadecimal characters.</summary>
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of the text in the UTF-8 encoding without a byte order mark.</summary>
    private static string Sha256Text(string literal) => Sha(new UTF8Encoding(false).GetBytes(literal));

    /// <summary>An independent reference for requests of the form "C# result sign: A-B =", including the rewritten form.</summary>
    private static string GoldFor(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this profile.
        const string tail = " ="; // The unchanging tail of the prompt of this profile.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P8101_PROMPT_SHAPE:" + prompt); // A foreign form of a request: a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of a request of the form "9-4" or "(9)-(4)".
        var separator = body.IndexOf(")-(", StringComparison.Ordinal) >= 0
            ? body.IndexOf(")-(", StringComparison.Ordinal) + 1 // In the rewritten form the subtraction stands between the brackets.
            : body.IndexOf('-'); // In the ordinary form this is the first subtraction sign.
        if (separator <= 0) throw new InvalidOperationException("P8101_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
        var leftText = body[..separator].Trim('(', ')'); // The minuend without round brackets.
        var rightText = body[(separator + 1)..].Trim('(', ')'); // The subtrahend without round brackets.
        var left = int.Parse(leftText, CultureInfo.InvariantCulture); // The minuend as a number.
        var right = int.Parse(rightText, CultureInfo.InvariantCulture); // The subtrahend as a number.
        var difference = left - right; // An ordinary integer difference.
        return difference > 0 ? "+" : difference < 0 ? "-" : "0"; // The donor wrote the sign as one character.
    }

    /// <summary>The optimizer state bindings only by the q/v adapters actually attached.</summary>
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var attached = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!))
            .ToArray(); // All the attached adapters of all the blocks.
        var allowed = attached
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance); // Their parameters by reference identity.
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray(); // The named bindings in a fixed order.
        if (bindings.Length == 0) throw new InvalidOperationException("P8101_ADAPTER_BINDINGS_EMPTY"); // An empty set is not allowed.
        return bindings;
    }

    /// <summary>The named trainable weights of the model: the checkpoint name -> the numbers themselves.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> NamedWeights(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Where(entry => entry.Parameter.Value.RequiresGrad)
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new KeyValuePair<string, float[]>(entry.Key, entry.Parameter.Value.Data))
            .ToArray();

    /// <summary>A full copy of the named numbers: the "before and after" comparison must not look into one memory.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> CopyNamed(LlmModel model)
        => NamedWeights(model).Select(entry => new KeyValuePair<string, float[]>(entry.Key, (float[])entry.Value.Clone())).ToArray();

    /// <summary>The fingerprint of a set of parameters: the shape and all the values in the declared order.</summary>
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream(); // Buffer for the shapes and the numbers.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // Binary write without conversions.
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank); // Number of axes of the array.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension); // Length of each axis.
            foreach (var value in parameter.Value.Data) writer.Write(value); // All the numbers of the array.
        }
        writer.Flush(); // The buffer is flushed to the end before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    /// <summary>Writing text in the required form: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
    private static void WriteText(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(line => line.TrimEnd())
            .ToArray(); // Any line breaks are converted to LF, trailing spaces are removed.
        var body = string.Join("\n", lines).TrimEnd('\n'); // Extra empty lines at the end are removed.
        File.WriteAllText(path, body.Length == 0 ? string.Empty : body + "\n", new UTF8Encoding(false));
    }

    /// <summary>The description of one row of the readout panel.</summary>
    private sealed record PanelSpec(string Id, string Prompt, string Gold, string Kind, string Arm, bool MeasuredBefore);

    /// <summary>The numbers of one arm: two logarithms of the probabilities computed by one normalization.</summary>
    private readonly record struct ArmNumbers(float LogPlus, float LogMinus);

    /// <summary>One conditional reading of a row: the numbers of the preference separately from the actual answer.</summary>
    private sealed record ConditionalReadout(
        PanelSpec Spec, int[] PromptTokenIds, float[] Logits,
        float LogPlus, float LogMinus, float Difference,
        double LogPlusDouble, double LogMinusDouble,
        bool NormalizationBitIdentical,
        int SelectedTokenId, string GreedyText, bool GreedyCorrect, string StopReason,
        int GeneratedTokenCount, int PromptTokenCount,
        double GenerationWallMs, double PrefillWallMs, int ForwardCalls);

    /// <summary>One product conditional evaluation: its input, the result and the price of the call.</summary>
    private sealed record NativeScore(string RowId, int ScoredLength, int MaskedPosition, float NativeLogPlus, double CallWallMs);
}
