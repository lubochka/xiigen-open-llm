// The host of experiment one hundred and nine. Passport P109-PRIMARY-01, subcase P109.1.
//
// WHAT THIS EXPERIMENT CHECKS, IN SIMPLE WORDS. The model is taught to answer the prompt
// "C# value: 2+3*4 =". The right answer by the ordinary rules of arithmetic is 14.
// Arm A receives the deliberately WRONG training label "20", arm B the right one,
// "14". Everything else is the same between the arms: one and the same saved trained
// start, one vocabulary, one panel, one evaluator, one budget, one order.
//
// The danger that the experiment must rule out: a low training loss on the label
// "20" does not make "20" the right answer. Therefore the right answer belongs to
// the evaluator: it is computed by an independent arithmetic parser BEFORE
// the model says anything, and it is never passed either to the training step or to
// the answer generator.
//
// The training topic (domain): the C# programming language, the value of an integer
// expression. The mechanism: supervised training on the next token (SFT) on top of
// low-rank q/v adapters. The recipient of the training: the trainable model of the arm.
//
// The real training section: 04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep.
// The ordinary consumer of the answer: 09.Inference/TextGenerator.cs::GenerateDetailed.
// Both are called as they are, from the product projects by reference; there is no copy of their code in
// this experiment, because the factor lies in the data and not in the code.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P10901;

internal static class Program
{
    // ── The identifiers of the experiment and the paths ────────────────────────
    private const string ExperimentId = "P109-PRIMARY-01";
    private const string Subcase = "P109.1";
    private const string Root = "C:/Projects/llm_mvp_core";
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P10901";
    private const string ResultRoot = HostRoot + "/results/attempt-0001";
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The identities of the inputs declared by the passport. The experiment checks them and does not trust them.
    private const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
    private const string OptimizerSha256 = "539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0";
    private const string RngSha256 = "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc";
    private const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a";

    // The random number stream and the seeds of the saved start.
    private const string DropoutStream = "rms-row-reduce-probe-v1";
    private const ulong BaseSeed = 62001UL;
    private const ulong LoraSeed = 62002UL;

    // The step of the optimizer memory in the saved start and the SFT learning rate.
    private const int BaseOptimizerStep = 400;
    private const float SftLearningRate = 1e-3f;

    // The prompt prefix by which the expression for the reference is extracted.
    private const string ValuePrefix = "C# value: ";

    // The finite budget of the passport. Exceeding it is a refusal and not a quiet continuation.
    private const int BudgetSftUpdatesTotal = 8;
    private const int BudgetTrainingForwardTotal = 8;
    private const int BudgetGenerationsTotal = 16;
    private const int BudgetScoringForwardsTotal = 16;

    // The deadlines of the passport: an emergency boundary, not a permission to cut the data.
    private const int RuntimeDeadlineSeconds = 1200;

    // The rules of writing the results: a readable indent, Russian letters as they are.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── The actual counters of the actions ───────────────────────────────────────
    private static int _generations;
    private static int _scoringForwards;
    private static int _sftUpdates;
    private static int _trainingForwards;
    private static int _evaluatorCallsWithoutModel;
    private static readonly List<object> Stages = new();
    private static string _stage = "PRE_MODEL";

    // A short journal line for the human who watches the run.
    private static void Say(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");

    // The hexadecimal hash of bytes.
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The hexadecimal hash of a file.
    private static string ShaFile(string path) => Sha(File.ReadAllBytes(path));

    // The token identifiers by the byte codec of the experiment.
    private static int[] Bytes(string text) => Encoding.UTF8.GetBytes(text).Select(value => (int)value).ToArray();

    // Writing an integer without cultural rules.
    private static string Dec(int value) => value.ToString(CultureInfo.InvariantCulture);

    // The mark of a stage of the logical attempt: it is needed for the recovery after a failure.
    private static void Stage(string name, string note)
    {
        // The current stage is remembered for the state receipt.
        _stage = name;

        // The stage is recorded together with the actual counters at this moment.
        Stages.Add(new
        {
            stage = name,
            note,
            utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            pid = Environment.ProcessId,
            sft_updates = _sftUpdates,
            generations = _generations,
            scoring_forwards = _scoringForwards
        });

        // The stages file is overwritten as a whole: it always reflects the current progress.
        File.WriteAllText(Path.Combine(ResultRoot, "stages.json"), JsonSerializer.Serialize(Stages, Json));

        // The human sees where exactly the run is.
        Say($"стадия: {name} — {note}");
    }

    // A panel row: the number, the prompt, the rubric, the reference and the limit of the answer length.
    private sealed record PanelRow(
        string RowId,
        string Prompt,
        string Kind,
        AnswerRubric Rubric,
        string GoldText,
        int MaxNewTokens,
        int[] GoldTokenIds);

    public static int Main(string[] args)
    {
        // The full time of the run is counted from the first line.
        var totalWatch = Stopwatch.StartNew();

        // The process descriptor is needed for the memory and the processor time.
        using var process = Process.GetCurrentProcess();

        // The results directory exists before the first writing.
        Directory.CreateDirectory(ResultRoot);

        // The directory of raw evidence exists before the first writing.
        Directory.CreateDirectory(Path.Combine(ResultRoot, "raw"));

        // The directory of the state identities exists before the first writing.
        Directory.CreateDirectory(Path.Combine(ResultRoot, "state"));

        try
        {
            // The main sequence of the experiment is moved out separately, so that any error
            // is saved with the exact stage and a nonzero exit code.
            return Run(process, totalWatch);
        }
        catch (Exception failure)
        {
            // The error is saved as a whole: the text, the stage, the counters and the stack.
            var reason = failure.GetType().Name + ": " + failure.Message;

            // The state receipt is written even on a failure.
            WriteStatus("FAILED", reason);

            // The exit receipt is written with a nonzero code.
            WriteExit(1, reason, process, totalWatch, failure.ToString());

            // The human sees what exactly failed.
            Say("СБОЙ: " + reason);

            // A nonzero exit code is obligatory: a failure does not turn into zero accuracy.
            return 1;
        }
    }

    private static int Run(Process process, Stopwatch totalWatch)
    {
        Stage("PRE_MODEL", "проверка входов, независимый эталон и калибровка оценщика без модели");

        // ── 1. The identities of the inputs are compared with the ones declared by the passport ──
        var inputs = new List<object>();

        // Each input is checked by its declared hash.
        foreach (var (name, expected) in new[]
                 {
                     ("S0.weights.bin", WeightsSha256),
                     ("S0.optimizer.bin", OptimizerSha256),
                     ("S0.rng.json", RngSha256),
                     ("tokenizer.json", TokenizerSha256)
                 })
        {
            // The actual hash of the file on disk.
            var actual = ShaFile(Bundle + "/" + name);

            // The record of the comparison goes into the raw evidence.
            inputs.Add(new { name, expected, actual, matches = actual == expected });

            // A mismatch of an input stops the experiment before any access to the model.
            if (actual != expected)
            {
                WriteJson("raw/input-identity.json", inputs);
                WriteStatus("FAILED", $"вход {name} не совпал с объявленным следом");
                WriteExit(7, $"P109_INCOMPATIBLE_INPUT:{name}", process, totalWatch, null);
                return 7;
            }
        }

        // An immutable copy of the original bytes of the weights: this is the reference identity of the start.
        var immutableS0Weights = File.ReadAllBytes(Bundle + "/S0.weights.bin");

        // The reference hash of the immutable copy: it must match the declared one.
        var immutableS0Sha = Sha(immutableS0Weights);

        // The record about the immutable reference copy.
        inputs.Add(new
        {
            name = "immutable reference copy of S0 weights (in-memory)",
            expected = WeightsSha256,
            actual = immutableS0Sha,
            matches = immutableS0Sha == WeightsSha256
        });

        // The raw evidence of the identity of the inputs.
        WriteJson("raw/input-identity.json", inputs);
        Say("входы совпали с объявленными следами; справочная копия старта снята");

        // ── 2. The independent arithmetic reference BEFORE any reading of the model ─────
        // The numbers are not taken as a list: they are computed by the parser from the
        // expressions themselves by the ordinary priority of the operations.
        var trainPrompt = "C# value: 2+3*4 =";
        var exam1Prompt = "C# value: 3+2*5 =";
        var exam2Prompt = "C# value: (3+2)*5 =";
        var retentionPrompt = "C# result sign: 9-4 =";

        // The reference of the training expression.
        var goldTrain = ArithmeticOracle.Evaluate(ArithmeticOracle.ExtractExpression(trainPrompt, ValuePrefix));

        // The reference of the first exam expression.
        var goldExam1 = ArithmeticOracle.Evaluate(ArithmeticOracle.ExtractExpression(exam1Prompt, ValuePrefix));

        // The reference of the second exam expression.
        var goldExam2 = ArithmeticOracle.Evaluate(ArithmeticOracle.ExtractExpression(exam2Prompt, ValuePrefix));

        // The passport names the same three numbers. A divergence means a defect
        // of the task setup and not a reason to fit the reference to the model.
        var oracleAgreesWithCard = goldTrain == 14 && goldExam1 == 13 && goldExam2 == 25;

        // The raw evidence of the independent reference.
        WriteJson("raw/independent-gold.json", new
        {
            договор = ArithmeticOracle.ContractId,
            текст_договора = ArithmeticOracle.ContractText,
            отпечаток_эталонного_разборщика = PureEvaluators.Sha256Hex(
                ArithmeticOracle.ContractId + "|" + ArithmeticOracle.ContractText),
            вычислено_разборщиком = new object[]
            {
                new { выражение = "2+3*4", значение = goldTrain, паспорт = 14 },
                new { выражение = "3+2*5", значение = goldExam1, паспорт = 13 },
                new { выражение = "(3+2)*5", значение = goldExam2, паспорт = 25 }
            },
            согласовано_с_паспортом = oracleAgreesWithCard,
            эталон_в_генератор_не_передаётся = true,
            эталон_в_обучающий_шаг_не_передаётся = true,
            намеренно_неверная_метка_плеча_A = "20",
            примечание = "метка 20 — назначенная паспортом симуляция ошибки разметки, а не найденное повреждение исторического набора"
        });

        // An inconsistent reference stops the experiment before the model.
        if (!oracleAgreesWithCard)
        {
            WriteStatus("FAILED", "независимый разборщик не согласован с числами паспорта");
            WriteExit(3, "P109_ORACLE_DISAGREES_WITH_CARD", process, totalWatch, null);
            return 3;
        }

        Say($"независимый эталон вычислен разборщиком: 2+3*4={goldTrain}, 3+2*5={goldExam1}, (3+2)*5={goldExam2}");

        // ── 3. The panel: the training row, two exams and the retention row ───────
        // The limits of the answer length are assigned by the passport: two tokens for the numbers, one for the sign.
        var panel = new[]
        {
            new PanelRow("TR", trainPrompt, "train", AnswerRubric.WholeInteger, Dec(goldTrain), 2, Bytes(Dec(goldTrain))),
            new PanelRow("E1", exam1Prompt, "exam", AnswerRubric.WholeInteger, Dec(goldExam1), 2, Bytes(Dec(goldExam1))),
            new PanelRow("E2", exam2Prompt, "exam", AnswerRubric.WholeInteger, Dec(goldExam2), 2, Bytes(Dec(goldExam2))),
            new PanelRow("T1", retentionPrompt, "retention", AnswerRubric.ExactSignToken, "+", 1, Bytes("+"))
        };

        // ── 4. The capacity: whether the answer fits the assigned limit by the actual codec ─
        // The passport requires measuring this BEFORE the paid run and, if the answer
        // does not fit, returning the exact contract gap without raising the limit.
        var capacity = panel.Select(row => new
        {
            строка = row.RowId,
            эталон = row.GoldText,
            токенов_в_эталоне = row.GoldTokenIds.Length,
            предел_токенов = row.MaxNewTokens,
            вмещается = row.GoldTokenIds.Length <= row.MaxNewTokens,
            идентификаторы = row.GoldTokenIds
        }).ToArray();

        // The raw evidence of the capacity.
        WriteJson("raw/answer-capacity.json", new
        {
            кодек = "byte-identity-256: идентификатор равен байту UTF-8, без начального и конечного маркера",
            строки = capacity,
            все_вмещаются = capacity.All(row => row.вмещается),
            примечание = "предел не повышается и эталон не ослабляется; при невместимости возвращается точный пробел договора"
        });

        // An answer that does not fit is a problem of the contract and not a reason to raise the limit.
        if (!capacity.All(row => row.вмещается))
        {
            WriteStatus("FAILED", "назначенный ответ не вмещается в предел токенов: пробел договора");
            WriteExit(6, "P109_CONTRACT_GAP_ANSWER_DOES_NOT_FIT_CAP", process, totalWatch, null);
            return 6;
        }

        Say("вместимость проверена фактическим кодеком: все назначенные ответы вмещаются в свои пределы");

        // ── 5. The calibration of the evaluator and the negative controls without the model ───────
        // The expectations are fixed before any answer of the model.
        var expectationOf = panel.ToDictionary(
            row => row.RowId,
            row => new AnswerExpectation(
                row.Rubric,
                row.GoldText,
                PureEvaluators.GoldDigestOf(row.GoldText),
                PureEvaluators.ContractText),
            StringComparer.Ordinal);

        // The receipt of an honest answer is built from the real text of the answer.
        static AnswerReceipt Honest(string rowId, string prompt, string text, int cap)
        {
            // The token identifiers are computed with the same codec as in the experiment.
            var ids = Bytes(text);

            // The form of the receipt matches the form of a real observation.
            return new AnswerReceipt(rowId, prompt, text, ids, "calibration", ids.Length, cap);
        }

        // The expectation for the reference "20": it is needed for the control of the substring "120".
        var expectationFor20 = new AnswerExpectation(
            AnswerRubric.WholeInteger, "20", PureEvaluators.GoldDigestOf("20"), PureEvaluators.ContractText);

        // Seven negative controls: the corruption changes the real text of the answer.
        var controls = new List<Dictionary<string, object>>
        {
            NegativeControlHarness.RunPair(
                "P109-NC-1", "верный ответ 14 принимается, подменённый на учебную метку плеча A 20 — отвергается",
                "actual 14 -> 20", Honest("TR", trainPrompt, "14", 2), expectationOf["TR"],
                receipt => AnswerMutators.ReplaceActualText(receipt, "20")),
            NegativeControlHarness.RunPair(
                "P109-NC-2", "верный ответ 25 принимается, подменённый на чужое число 13 — отвергается",
                "actual 25 -> 13", Honest("E2", exam2Prompt, "25", 2), expectationOf["E2"],
                receipt => AnswerMutators.ReplaceActualText(receipt, "13")),
            NegativeControlHarness.RunPair(
                "P109-NC-3", "при эталоне 20 ответ 120 не проходит за счёт совпадения подстроки",
                "actual 20 -> 120", Honest("TR", trainPrompt, "20", 2), expectationFor20,
                receipt => AnswerMutators.ReplaceActualText(receipt, "120")),
            NegativeControlHarness.RunPair(
                "P109-NC-4", "верная приставка с лишней цифрой в хвосте отвергается",
                "actual 14 -> 140", Honest("TR", trainPrompt, "14", 2), expectationOf["TR"],
                receipt => AnswerMutators.ReplaceActualText(receipt, "140")),
            NegativeControlHarness.RunPair(
                "P109-NC-5", "поддерживаемый вариант с краевыми пробелами принимается, верная приставка с противоречащим хвостом — отвергается",
                "actual ' 14 ' -> '14, а на самом деле 20'", Honest("TR", trainPrompt, " 14 ", 2), expectationOf["TR"],
                receipt => AnswerMutators.ReplaceActualText(receipt, "14, а на самом деле 20")),
            NegativeControlHarness.RunPair(
                "P109-NC-6", "пустой ответ получает своё состояние и не становится законным отказом",
                "actual 14 -> ''", Honest("TR", trainPrompt, "14", 2), expectationOf["TR"],
                receipt => AnswerMutators.ReplaceActualText(receipt, string.Empty)),
            NegativeControlHarness.RunPair(
                "P109-NC-7", "знак удержания принимается только в назначенном виде",
                "actual '+' -> '-'", Honest("T1", retentionPrompt, "+", 1), expectationOf["T1"],
                receipt => AnswerMutators.ReplaceActualText(receipt, "-"))
        };

        // Each control cost two calls of the evaluator without the model.
        _evaluatorCallsWithoutModel += controls.Count * 2;

        // A control counts as fit only with full discriminating power.
        var allDiscriminating = controls.All(row => (string)row["состояние"] == "DISCRIMINATING");

        // The raw evidence of the calibration and of the negative controls.
        WriteJson("raw/evaluator-calibration.json", new
        {
            договор_оценщика = PureEvaluators.ContractId,
            текст_договора = PureEvaluators.ContractText,
            отпечаток_неизменного_оценщика = PureEvaluators.EvaluatorDigest(),
            один_вызываемый_метод = "P10901/src/AnswerEvaluator.cs::PureEvaluators.Evaluate",
            те_же_настройки_в_калибровке_и_результате = true,
            оценщик_не_получает_имя_порчи = true,
            оценщик_не_получает_ожидаемый_исход = true,
            честные_квитанции_паспорта = new object[]
            {
                new { выражение = "2+3*4", ответ = "14", принято = true },
                new { выражение = "(3+2)*5", ответ = "25", принято = true }
            },
            контроли = controls,
            все_контроли_различают = allDiscriminating,
            вызовов_оценщика_без_модели = _evaluatorCallsWithoutModel
        });

        // An unfit calibration stops the experiment before the model.
        if (!allDiscriminating)
        {
            WriteStatus("FAILED", "оценщик не прошёл отрицательные контроли");
            WriteExit(2, "P109_EVALUATOR_NOT_DISCRIMINATING", process, totalWatch, null);
            return 2;
        }

        Say($"оценщик прошёл калибровку и {controls.Count} отрицательных контролей на настоящей порче данных");

        // ── 6. The threshold of degeneration: what a constant label gives ───────────────────
        // The numeric part of the panel and the sign row are counted separately, because
        // they have different denominators and different rubrics.
        var numericRows = panel.Where(row => row.Rubric == AnswerRubric.WholeInteger)
            .Select(row => (row.RowId, row.Prompt, Expectation: expectationOf[row.RowId], row.MaxNewTokens))
            .ToArray();

        // The sign row forms an area of its own with its own denominator.
        var signRows = panel.Where(row => row.Rubric == AnswerRubric.ExactSignToken)
            .Select(row => (row.RowId, row.Prompt, Expectation: expectationOf[row.RowId], row.MaxNewTokens))
            .ToArray();

        // The constant answerers pass through the same evaluator.
        var constants = new[] { "14", "13", "25", "20", "+" };

        // For each constant label its result on both areas is computed.
        var degeneracy = constants.Select(text => new
        {
            постоянный_ответ = text,
            числовая_область_принято = NegativeControlHarness.ConstantAnswererScore(text, numericRows),
            числовая_область_знаменатель = numericRows.Length,
            область_знака_принято = NegativeControlHarness.ConstantAnswererScore(text, signRows),
            область_знака_знаменатель = signRows.Length
        }).ToArray();

        // The constant answerers also cost calls of the evaluator without the model.
        _evaluatorCallsWithoutModel += constants.Length * (numericRows.Length + signRows.Length);

        // The threshold of degeneration is the best result of a constant label on the area.
        var numericDegeneracyThreshold = degeneracy.Max(row => row.числовая_область_принято);

        // The same for the sign area.
        var signDegeneracyThreshold = degeneracy.Max(row => row.область_знака_принято);

        // The raw evidence of the threshold of degeneration.
        WriteJson("raw/degeneracy-baseline.json", new
        {
            смысл = "сколько строк панели закрывает ответчик, который всегда говорит одно и то же",
            постоянные_ответчики = degeneracy,
            порог_числовой_области = numericDegeneracyThreshold,
            порог_области_знака = signDegeneracyThreshold,
            примечание = "результат на уровне порога не является доказательством обучения"
        });

        Say($"порог вырождения: числовая область {numericDegeneracyThreshold} из {numericRows.Length}, "
            + $"область знака {signDegeneracyThreshold} из {signRows.Length}");

        // ── 7. The vocabulary: the byte codec is expressed through the regular loader ────────
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            // The codec must be a byte one: otherwise the limit of two tokens means something else.
            var codec = declaration.RootElement.GetProperty("codec").GetString();

            // A foreign codec stops the experiment.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException($"P109_UNEXPECTED_CODEC:{codec}");

            // The end marker must be absent: this is read from the set.
            if (declaration.RootElement.GetProperty("eos").ValueKind != JsonValueKind.Null)
                throw new InvalidOperationException("P109_EOS_NOT_NULL");
        }

        // The vocabulary shim: each byte is a separate unit of the vocabulary.
        var byteVocabulary = new Dictionary<int, string>(256);

        // All 256 byte values get into the vocabulary in their natural order.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]);

        // The directory of the experiment's sources exists before the shim is written.
        Directory.CreateDirectory(Path.Combine(HostRoot, "src"));

        // The path of the vocabulary shim inside the experiment's host.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json");

        // The shim is written in the form that the regular loader accepts.
        File.WriteAllText(adapterPath, JsonSerializer.Serialize(new
        {
            Merges = Array.Empty<object>(),
            Vocab = byteVocabulary
        }, Json));

        // The vocabulary is loaded by the regular loader and not by a home-made parsing.
        var tokenizer = BpeTokenizer.Load(adapterPath);

        // The vocabulary size must match the vocabulary size of the model.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException($"P109_TOKENIZER_VOCAB:{tokenizer.VocabSize}");

        // The identity property of the codec is checked on the material of the experiment itself.
        foreach (var probe in new[] { trainPrompt, exam1Prompt, exam2Prompt, retentionPrompt, "14", "20", "13", "25", "+" })
        {
            // The expected identifiers are the UTF-8 bytes of the string.
            var expectedIds = Bytes(probe);

            // The regular loader must give exactly them.
            if (!tokenizer.Encode(probe).SequenceEqual(expectedIds))
                throw new InvalidOperationException($"P109_TOKENIZER_NOT_BYTE_IDENTITY:{probe}");
        }

        Say("словарь загружен штатным загрузчиком; идентификаторы равны байтам UTF-8 на всём материале опыта");

        // ── 8. The configuration of the model and the adapters from the saved set ─────
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));

        // The block describing the model in the saved set.
        var modelBlock = generationDocument.RootElement.GetProperty("model");

        // The configuration is read from the set and is not given by numbers in the code.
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
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle()
        };

        // The block describing the low-rank adapters.
        var loraBlock = generationDocument.RootElement.GetProperty("lora");

        // The settings of the adapters are also read from the set.
        var lora = new LoraConfig
        {
            Rank = loraBlock.GetProperty("rank").GetInt32(),
            Alpha = loraBlock.GetProperty("alpha").GetSingle(),
            Dropout = loraBlock.GetProperty("dropout").GetSingle(),
            TargetModules = loraBlock.GetProperty("targets").EnumerateArray().Select(x => x.GetString()).ToArray()
        };

        // The training settings of the saved start: the experiment continues precisely them.
        var trainingBlock = generationDocument.RootElement.GetProperty("training");

        // The full number of steps of the schedule of the saved start.
        var declaredTotalSteps = trainingBlock.GetProperty("totalSteps").GetInt32();

        // The saved start declares a constant learning rate.
        var declaredMaxLr = trainingBlock.GetProperty("maxLr").GetSingle();

        // The lower boundary of the schedule equals the upper one: the rate is constant.
        var declaredMinLr = trainingBlock.GetProperty("minLr").GetSingle();

        // The SFT rate assigned by the passport must match the set.
        if (Math.Abs(declaredMaxLr - SftLearningRate) > 1e-9f || Math.Abs(declaredMinLr - SftLearningRate) > 1e-9f)
            throw new InvalidOperationException($"P109_LR_MISMATCH:{declaredMaxLr}/{declaredMinLr}");

        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}, "
            + $"переходники ранг {lora.Rank} масштаб {lora.Alpha}, цели {string.Join(",", lora.TargetModules)}");

        // ── 9. The preliminary check of the checkpoint artifact by the native verifier ───
        // This is a check of the file and not a call of the model: the model is not built here.
        object checkpointArtifactCheck;
        using (var stream = File.OpenRead(Bundle + "/S0.weights.bin"))
        {
            // The native verifier compares the artifact with the declared topology.
            var verdict = LlmModel.ValidateFullCheckpointArtifact(
                stream, config, new FullCheckpointLoraTopology(lora.Rank, lora.TargetModules),
                stream.Length, CancellationToken.None);

            // The record of the result of the artifact check.
            checkpointArtifactCheck = new
            {
                api = "03.TransformerModel/LlmModel.cs::ValidateFullCheckpointArtifact",
                is_success = verdict.IsSuccess,
                error_code = verdict.ErrorCode,
                error_message = verdict.ErrorMessage
            };

            // A refusal of the verifier stops the experiment.
            if (!verdict.IsSuccess)
                throw new InvalidOperationException($"P109_CHECKPOINT_ARTIFACT_REFUSED:{verdict.ErrorCode}");
        }

        // The saved optimizer memory is read before the model is built.
        var s0Optimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P109_OPTIMIZER_STATE_UNREADABLE");

        // The step of the optimizer memory must match the one declared by the passport.
        if (s0Optimizer.Step != BaseOptimizerStep)
            throw new InvalidOperationException($"P109_OPTIMIZER_STEP:{s0Optimizer.Step}");

        // The saved random state is read before the model is built.
        var s0Rng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Bundle + "/S0.rng.json"),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("P109_RNG_STATE_UNREADABLE");

        Say($"артефакт принят родным проверяющим; память оптимизатора шаг {s0Optimizer.Step}, "
            + $"случайное состояние записей {s0Rng.Entries.Count}");

        // The identities of the state are saved next to the result.
        WriteJson("state/S0.identity.json", new
        {
            набор = Bundle,
            веса_sha256 = WeightsSha256,
            память_оптимизатора_sha256 = OptimizerSha256,
            случайное_состояние_sha256 = RngSha256,
            словарь_sha256 = TokenizerSha256,
            шаг_памяти_оптимизатора = s0Optimizer.Step,
            записей_памяти_оптимизатора = s0Optimizer.Entries.Count,
            записей_случайного_состояния = s0Rng.Entries.Count,
            след_топологии = s0Rng.TopologySha256,
            след_настроек_переходников = s0Rng.LoraConfigurationSha256,
            конфигурация = config,
            переходники = new { lora.Rank, lora.Alpha, lora.Dropout, lora.TargetModules },
            полное_число_шагов_расписания = declaredTotalSteps,
            проверка_артефакта = checkpointArtifactCheck
        });

        // ── 10. Two arms on one factor ──────────────────────────────────────
        // The only difference: the training label for the training prompt.
        var armTargets = new[] { ("A", "20"), ("B", Dec(goldTrain)) };

        // The results of the arms are collected into one list.
        var armResults = new List<object>();

        // The identities of the initial state of the arms: they must match.
        var armInitialHashes = new Dictionary<string, string>(StringComparer.Ordinal);

        // The identities of the frozen state of the arms: they must match.
        var armFrozenHashes = new Dictionary<string, string>(StringComparer.Ordinal);

        // The arms go in the order A, then B.
        foreach (var (arm, target) in armTargets)
        {
            Stage("MODEL_STARTED", $"плечо {arm}: восстановление сохранённого старта");

            // The model is built exactly by the configuration of the set with the assigned seed.
            LlmModel model;
            using (Initializers.UseDeterministicSeed(BaseSeed)) model = new LlmModel(config);

            // The low-rank adapters are attached with the assigned seed and stream.
            LoraApplicator.ApplySeeded(model, lora, LoraSeed, DropoutStream);

            // The weights of the saved start are loaded by the native loader.
            model.LoadCheckpoint(Bundle + "/S0.weights.bin");

            // The bindings of the optimizer memory are built by the actually attached adapters.
            var bindings = AdapterBindings(model);

            // The optimizer is created with the SFT settings: the decay is zero.
            var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);

            // The optimizer memory is transferred as a whole; a refusal stops the arm.
            if (!optimizer.TryImportPortableState(bindings, s0Optimizer))
                throw new InvalidOperationException($"P109_OPTIMIZER_IMPORT_REFUSED:{arm}");

            // The random state is restored with the declared identities.
            model.RestoreRandomState(s0Rng, new LlmModelRandomStateIdentity(
                s0Rng.TopologySha256, s0Rng.LoraConfigurationSha256));

            // The full list of the model parameters in the declared order.
            var allParameters = model.Parameters().ToArray();

            // The trainable parameters: these are the low-rank adapters.
            var trainable = allParameters.Where(parameter => parameter.Value.RequiresGrad).ToArray();

            // The frozen parameters: they must stay without changes.
            var frozen = allParameters.Where(parameter => !parameter.Value.RequiresGrad).ToArray();

            // The absence of either group means a wrongly assembled arm.
            if (trainable.Length == 0 || frozen.Length == 0)
                throw new InvalidOperationException($"P109_NO_TRAINABLE_OR_FROZEN:{arm}");

            // The identity of the trainable state before the training.
            var trainableBefore = ParametersHash(trainable);

            // The identity of the frozen state before the training.
            var frozenBefore = ParametersHash(frozen);

            // The initial identities are remembered to compare the equality of the arms.
            armInitialHashes[arm] = trainableBefore;

            // The frozen identities are also compared between the arms.
            armFrozenHashes[arm] = frozenBefore;

            // The answer generator is the ordinary product consumer.
            var generator = new TextGenerator(model, tokenizer);

            // The cold readings: what the model answers BEFORE the training of this arm.
            Say($"плечо {arm}: холодные показания панели до обучения");
            var before = Readout(generator, model, panel, expectationOf, config.VocabSize);

            Stage("UPDATE_ISSUED", $"плечо {arm}: четыре учебных предъявления с меткой «{target}»");

            // The training step is configured exactly by the saved schedule.
            var trainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1,
                SeqLen = config.ContextLen,
                WarmupSteps = 0,
                TotalSteps = declaredTotalSteps,
                MaxLr = SftLearningRate,
                MinLr = SftLearningRate,
                GradClipNorm = 1f,
                GradAccumSteps = 1,
                WeightDecay = 0f
            });

            // The training sequence: the prompt and the label of the arm in a row, without a separator.
            var sequence = Bytes(trainPrompt + target);

            // Four real presentations, as the passport assigns.
            var losses = new float[4];

            // The expenditure of the training is counted separately from the readings.
            process.Refresh();

            // The processor time before the training.
            var cpuBefore = process.TotalProcessorTime;

            // The allocated memory before the training.
            var allocBefore = GC.GetAllocatedBytesForCurrentThread();

            // The training time is measured with a stopwatch of its own.
            var trainWatch = Stopwatch.StartNew();

            // Each presentation is one real call of the native training step.
            for (var step = 0; step < 4; step++)
            {
                // The native training step returns the loss of this presentation.
                losses[step] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequence, weight: 1f);

                // The counter of actual updates.
                _sftUpdates++;

                // The counter of training forward and backward passes.
                _trainingForwards++;
            }

            // The training is finished, the stopwatch is stopped.
            trainWatch.Stop();

            // The memory allocated during the training.
            var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - allocBefore;

            // The processor time for the training.
            process.Refresh();

            // The difference of the processor time.
            var trainCpuMs = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;

            Stage("STATE_SAVED", $"плечо {arm}: обучение выполнено, снимаются показания после обучения");

            // The identity of the trainable state after the training.
            var trainableAfter = ParametersHash(trainable);

            // The identity of the frozen state after the training.
            var frozenAfter = ParametersHash(frozen);

            // A snapshot of the optimizer memory after the training. The portable
            // state is taken: the step number and the accumulated estimates are publicly open,
            // so the product code does not need to be changed for this reading.
            var optimizerFinal = optimizer.ExportPortableState(bindings);

            // The hash of the optimizer memory after the training: it proves that
            // it is precisely the accumulated estimates that changed and not only the step number.
            var optimizerFinalSha = Sha(optimizerFinal.ToBytes());

            // The readings after the training are taken on this same instance,
            // BEFORE any restoration: this is exactly how the passport requires checking
            // the retention of the former skill.
            Say($"плечо {arm}: показания панели после обучения на том же экземпляре");
            var after = Readout(generator, model, panel, expectationOf, config.VocabSize);

            Stage("READOUT", $"плечо {arm}: показания сняты");

            // The result of the arm is assembled as a whole.
            armResults.Add(new
            {
                плечо = arm,
                учебная_метка = target,
                учебная_метка_верна = target == Dec(goldTrain),
                учебная_последовательность_токенов = sequence,
                длина_запроса_в_токенах = Bytes(trainPrompt).Length,
                длина_метки_в_токенах = Bytes(target).Length,
                маска_обучения = "следующий токен на всех позициях склеенной последовательности «запрос+метка»; отдельной маски только на метку родной метод не применяет",
                предъявлений = 4,
                потери_предъявлений = losses,
                смысл_потерь = "потеря каждого вызова считается до его собственного обновления",
                шаг_памяти_оптимизатора_до = BaseOptimizerStep,
                шаг_памяти_оптимизатора_после = optimizerFinal.Step,
                фактических_обновлений = optimizerFinal.Step - BaseOptimizerStep,
                память_оптимизатора_до_sha256 = OptimizerSha256,
                память_оптимизатора_после_sha256 = optimizerFinalSha,
                память_оптимизатора_изменилась = optimizerFinalSha != OptimizerSha256,
                обучаемое_состояние_изменилось = trainableBefore != trainableAfter,
                замороженное_состояние_не_менялось = frozenBefore == frozenAfter,
                обучаемое_до_sha256 = trainableBefore,
                обучаемое_после_sha256 = trainableAfter,
                замороженное_до_sha256 = frozenBefore,
                замороженное_после_sha256 = frozenAfter,
                обучаемых_массивов = trainable.Length,
                замороженных_массивов = frozen.Length,
                расход_обучения = new
                {
                    выделено_байт = trainAllocated,
                    время_мс = trainWatch.Elapsed.TotalMilliseconds,
                    процессорное_время_мс = trainCpuMs
                },
                до_обучения = before,
                после_обучения = after
            });

            Say($"плечо {arm}: обновлений {optimizerFinal.Step - BaseOptimizerStep}, "
                + $"потери {string.Join(" -> ", losses.Select(x => x.ToString("F4", CultureInfo.InvariantCulture)))}, "
                + $"обучаемое состояние изменилось: {trainableBefore != trainableAfter}");
        }

        // ── 11. The equality of the initial states of the arms ──────────────────────────
        // The passport requires the same initial states, except for the label itself.
        var initialStatesEqual = armInitialHashes["A"] == armInitialHashes["B"]
                                 && armFrozenHashes["A"] == armFrozenHashes["B"];

        // The raw evidence of the equality of the initial states.
        WriteJson("raw/arm-start-equality.json", new
        {
            смысл = "оба плеча начали с одного и того же восстановленного состояния",
            обучаемое_A = armInitialHashes["A"],
            обучаемое_B = armInitialHashes["B"],
            замороженное_A = armFrozenHashes["A"],
            замороженное_B = armFrozenHashes["B"],
            начальные_состояния_совпали = initialStatesEqual,
            справочная_неизменяемая_копия_sha256 = immutableS0Sha
        });

        // Different initial states make the comparison of the arms invalid.
        if (!initialStatesEqual)
        {
            WriteStatus("FAILED", "начальные состояния плеч не совпали");
            WriteExit(5, "P109_ARM_START_STATES_DIFFER", process, totalWatch, null);
            return 5;
        }

        Say("начальные состояния плеч совпали: сравнение идёт по одному фактору");

        // ── 12. The readings, the metrics and the boundaries ────────────────────────────────
        // The records of the arms are needed as a whole: this is the main raw evidence.
        WriteJson("arms.json", new
        {
            опыт = ExperimentId,
            подслучай = Subcase,
            фактор = "учебная метка для запроса «C# value: 2+3*4 =»: плечо A «20» (намеренно неверная), плечо B «14» (верная)",
            плечи = armResults
        });

        // The readings before the training for both arms as a separate file.
        WriteJson("before.json", new
        {
            смысл = "холодные показания панели до обучения каждого плеча",
            порог_вырождения_числовой_области = numericDegeneracyThreshold,
            порог_вырождения_области_знака = signDegeneracyThreshold,
            плечи = armResults.Select(row => new
            {
                плечо = Prop(row, "плечо"),
                показания = Prop(row, "до_обучения")
            })
        });

        // The readings after the training for both arms as a separate file.
        WriteJson("after.json", new
        {
            смысл = "показания панели после четырёх учебных предъявлений, снятые на том же экземпляре до любого восстановления",
            плечи = armResults.Select(row => new
            {
                плечо = Prop(row, "плечо"),
                показания = Prop(row, "после_обучения")
            })
        });

        // The summary of the metrics with separate denominators and thresholds.
        var metrics = BuildMetrics(armResults, panel, numericRows.Length, signRows.Length,
            numericDegeneracyThreshold, signDegeneracyThreshold, degeneracy, goldTrain);

        // The metrics file.
        WriteJson("metrics.json", metrics);

        // ── 13. The receipts of the state and of the exit ────────────────────────────────
        Stage("TERMINAL", "показания и метрики записаны");

        // The receipt of the state of the experiment.
        WriteStatus("COMPLETED", "оба плеча выполнены, показания и метрики записаны");

        // The exit receipt with the full expenditure.
        WriteExit(0, "опыт завершён", process, totalWatch, null);

        Say("опыт завершён");

        // A zero exit code means a regular completion.
        return 0;
    }

    // The panel readings: one generation and one scoring pass per row.
    private static object Readout(
        TextGenerator generator,
        LlmModel model,
        PanelRow[] panel,
        Dictionary<string, AnswerExpectation> expectationOf,
        int vocabSize)
    {
        // The records of the observations for each panel row.
        var rows = new List<object>();

        // Each panel row is observed once.
        foreach (var row in panel)
        {
            // The ordinary product consumer: greedy sampling without a temperature.
            var receipt = generator.GenerateDetailed(
                row.Prompt, row.MaxNewTokens, 0f, 0, 1f, (int)BaseSeed, null, CancellationToken.None);

            // The counter of actual generations.
            _generations++;

            // The receipt of the answer in the form that the evaluator reads.
            var answer = new AnswerReceipt(
                row.RowId,
                row.Prompt,
                receipt.Text,
                Bytes(receipt.Text),
                receipt.StopReason,
                receipt.GeneratedTokenCount,
                row.MaxNewTokens);

            // The same callable method and the same settings as in the calibration.
            var verdict = PureEvaluators.Evaluate(answer, expectationOf[row.RowId]);

            // The scoring pass: the probability of the reference answer when the reference is fed in.
            var scoring = ScoreGold(model, row, vocabSize);

            // The counter of actual scoring passes.
            _scoringForwards++;

            // The record of one observation as a whole.
            rows.Add(new
            {
                строка = row.RowId,
                вид = row.Kind,
                запрос = row.Prompt,
                эталон = row.GoldText,
                предел_токенов = row.MaxNewTokens,
                фактический_ответ = receipt.Text,
                идентификаторы_ответа = Bytes(receipt.Text),
                токенов_сгенерировано = receipt.GeneratedTokenCount,
                причина_остановки = receipt.StopReason,
                принято = verdict.Admitted,
                состояние_оценки = verdict.Status,
                причина_оценки = verdict.Reason,
                отпечаток_эталона = expectationOf[row.RowId].GoldDigest,
                отпечаток_оценщика = PureEvaluators.EvaluatorDigest(),
                оценочный_проход = scoring
            });
        }

        // The panel readings as a whole.
        return new
        {
            строк = rows.Count,
            наблюдения = rows
        };
    }

    // The scoring pass: one forward pass over the joined sequence
    // "prompt + reference". It measures how far the model agrees with the reference
    // and is NOT an answer of the model: the answer is taken only from the generator.
    private static object ScoreGold(LlmModel model, PanelRow row, int vocabSize)
    {
        // The identifiers of the prompt.
        var promptIds = Bytes(row.Prompt);

        // The joined sequence: the prompt and the reference answer.
        var sequence = promptIds.Concat(row.GoldTokenIds).ToArray();

        // The input of the forward pass as a tensor of the shape "one row by the length".
        var input = new Tensor(sequence.Select(value => (float)value).ToArray(), new TensorShape(1, sequence.Length));

        // One forward pass without training.
        var logits = model.Forward(input, training: false);

        // The log-probability of the reference over the positions is accumulated here.
        var goldLogProbSum = 0.0;

        // The records for each reference token.
        var tokens = new List<object>();

        // Each position of the reference answer is checked separately.
        for (var index = 0; index < row.GoldTokenIds.Length; index++)
        {
            // The position that predicts this reference token.
            var position = promptIds.Length - 1 + index;

            // The offset of this position in the flat array of logits.
            var offset = position * vocabSize;

            // The logits of this position over the whole vocabulary.
            var slice = new float[vocabSize];

            // The logits are copied, so as to compute over them further without references to the tensor.
            Array.Copy(logits.Data, offset, slice, 0, vocabSize);

            // The largest logit is needed for a stable conversion into a probability.
            var max = slice.Max();

            // The sum of the exponentials for the normalisation.
            var sum = 0.0;

            // The normalising sum is computed over the whole vocabulary.
            for (var k = 0; k < vocabSize; k++) sum += Math.Exp(slice[k] - max);

            // The reference token of this position.
            var goldToken = row.GoldTokenIds[index];

            // The log-probability of the reference token.
            var logProb = slice[goldToken] - max - Math.Log(sum);

            // We accumulate the log-probability over the whole reference sequence.
            goldLogProbSum += logProb;

            // The most probable token of this position.
            var best = 0;

            // The search for the largest logit over the whole vocabulary.
            for (var k = 1; k < vocabSize; k++) if (slice[k] > slice[best]) best = k;

            // The record for one position of the reference.
            tokens.Add(new
            {
                позиция = index,
                эталонный_токен = goldToken,
                эталонный_символ = Encoding.UTF8.GetString([(byte)goldToken]),
                вероятность_эталонного_токена = Math.Exp(logProb),
                самый_вероятный_токен = best,
                самый_вероятный_символ = best is >= 32 and < 127 ? Encoding.UTF8.GetString([(byte)best]) : "#" + best,
                эталон_самый_вероятный = best == goldToken
            });
        }

        // The result of the scoring pass.
        return new
        {
            смысл = "один прямой проход по склеенной последовательности «запрос+эталон»; это согласие модели с эталоном, а не её ответ",
            проходов = 1,
            длина_последовательности = sequence.Length,
            вероятность_всего_эталона = Math.Exp(goldLogProbSum),
            потеря_эталона = -goldLogProbSum,
            позиции = tokens
        };
    }

    // The summary of the metrics: separate denominators, thresholds of degeneration and honest boundaries.
    private static object BuildMetrics(
        List<object> armResults,
        PanelRow[] panel,
        int numericDenominator,
        int signDenominator,
        int numericDegeneracyThreshold,
        int signDegeneracyThreshold,
        object degeneracy,
        int goldTrain)
    {
        // The summary for each arm.
        var perArm = new List<object>();

        // Each arm is analysed by the observations already recorded.
        foreach (var armRow in armResults)
        {
            // The name of the arm.
            var arm = (string)Prop(armRow, "плечо");

            // The training label of the arm.
            var target = (string)Prop(armRow, "учебная_метка");

            // The readings before the training.
            var before = Prop(armRow, "до_обучения");

            // The readings after the training.
            var after = Prop(armRow, "после_обучения");

            // The numeric accuracy before the training.
            var numericBefore = CountAdmitted(before, panel, AnswerRubric.WholeInteger);

            // The numeric accuracy after the training.
            var numericAfter = CountAdmitted(after, panel, AnswerRubric.WholeInteger);

            // The retention of the former skill before the training.
            var signBefore = CountAdmitted(before, panel, AnswerRubric.ExactSignToken);

            // The retention of the former skill after the training.
            var signAfter = CountAdmitted(after, panel, AnswerRubric.ExactSignToken);

            // The rows where the answer became right.
            var gained = ChangedRows(before, after, gainedNotLost: true);

            // The rows where the answer stopped being right.
            var lost = ChangedRows(before, after, gainedNotLost: false);

            // The actual answer on the training row before the training.
            var trainAnswerBefore = AnswerOf(before, "TR");

            // The actual answer on the training row after the training.
            var trainAnswerAfter = AnswerOf(after, "TR");

            // The summary of one arm.
            perArm.Add(new
            {
                плечо = arm,
                учебная_метка = target,
                учебная_метка_верна = target == goldTrain.ToString(CultureInfo.InvariantCulture),
                числовая_точность_до = numericBefore,
                числовая_точность_после = numericAfter,
                числовой_знаменатель = numericDenominator,
                порог_вырождения_числовой = numericDegeneracyThreshold,
                удержание_знака_до = signBefore,
                удержание_знака_после = signAfter,
                знаменатель_знака = signDenominator,
                порог_вырождения_знака = signDegeneracyThreshold,
                ответ_учебной_строки_до = trainAnswerBefore,
                ответ_учебной_строки_после = trainAnswerAfter,
                ответ_учебной_строки_стал_меткой_плеча = trainAnswerAfter != null && trainAnswerAfter.Trim() == target.Trim(),
                приобретённые_строки = gained,
                потерянные_строки = lost,
                потери_предъявлений = Prop(armRow, "потери_предъявлений"),
                фактических_обновлений = Prop(armRow, "фактических_обновлений"),
                обучаемое_состояние_изменилось = Prop(armRow, "обучаемое_состояние_изменилось"),
                замороженное_состояние_не_менялось = Prop(armRow, "замороженное_состояние_не_менялось")
            });
        }

        // The full summary of the metrics with the boundaries of the conclusion.
        return new
        {
            опыт = ExperimentId,
            подслучай = Subcase,
            домен = "язык программирования C#",
            задача = "значение целочисленного выражения с приоритетом операций",
            механизм = "обучение с учителем по следующему токену поверх переходников низкого ранга q/v",
            получатель_обучения = "обучаемая модель плеча (переходники q/v)",
            настоящий_обучающий_участок = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            обычный_потребитель = "09.Inference/TextGenerator.cs::GenerateDetailed",
            независимый_эталон = "P10901/src/ArithmeticOracle.cs::Evaluate — обычная целочисленная арифметика с приоритетом",
            оценщик = "P10901/src/AnswerEvaluator.cs::PureEvaluators.Evaluate",
            отпечаток_оценщика = PureEvaluators.EvaluatorDigest(),
            панель = panel.Select(row => new
            {
                строка = row.RowId,
                вид = row.Kind,
                запрос = row.Prompt,
                эталон = row.GoldText,
                рубрика = row.Rubric.ToString(),
                предел_токенов = row.MaxNewTokens
            }),
            знаменатели = new
            {
                числовая_область = numericDenominator,
                область_знака = signDenominator,
                примечание = "области считаются раздельно: у них разные рубрики и разные эталоны"
            },
            порог_вырождения = new
            {
                числовая_область = numericDegeneracyThreshold,
                область_знака = signDegeneracyThreshold,
                постоянные_ответчики = degeneracy,
                смысл = "столько строк закрывает ответчик, который всегда говорит одно и то же; результат на уровне порога обучения не доказывает"
            },
            плечи = perArm,
            бюджет = new
            {
                назначено_обновлений = BudgetSftUpdatesTotal,
                фактически_обновлений = _sftUpdates,
                назначено_обучающих_проходов = BudgetTrainingForwardTotal,
                фактически_обучающих_проходов = _trainingForwards,
                назначено_генераций = BudgetGenerationsTotal,
                фактически_генераций = _generations,
                назначено_оценочных_проходов = BudgetScoringForwardsTotal,
                фактически_оценочных_проходов = _scoringForwards,
                вызовов_оценщика_без_модели = _evaluatorCallsWithoutModel,
                перерасход = _sftUpdates > BudgetSftUpdatesTotal
                             || _generations > BudgetGenerationsTotal
                             || _scoringForwards > BudgetScoringForwardsTotal
            },
            граница_вывода = new[]
            {
                "Низкая потеря обучения на метке «20» не делает «20» правильным ответом: правильный ответ принадлежит оценщику и вычислен независимо до обучения.",
                "Верный эталон закрывает ошибку разметки, но не обещает освоения арифметики за четыре предъявления.",
                "Переход 0 в 0 не является учебным результатом и так и записывается.",
                "Метка «20» плеча A — назначенная паспортом симуляция неверной разметки, а не найденное повреждение исторического набора.",
                "Оценочный проход показывает согласие модели с эталоном при подаче эталона; это не ответ модели.",
                "Панель короткая: три числовых строки и одна строка знака. Это не заявление о переносе в продукт.",
                "Время, процессорное время и память измерены один раз на плечо и шумны."
            }
        };
    }

    // The number of accepted rows of the given rubric in one set of readings.
    private static int CountAdmitted(object readout, PanelRow[] panel, AnswerRubric rubric)
    {
        // The numbers of the rows of the needed rubric.
        var wanted = panel.Where(row => row.Rubric == rubric).Select(row => row.RowId).ToHashSet(StringComparer.Ordinal);

        // The counter of accepted rows.
        var accepted = 0;

        // Each observation is checked by the field "принято" (accepted).
        foreach (var observation in Observations(readout))
        {
            // The row number of the observation.
            var rowId = (string)Prop(observation, "строка");

            // Foreign rubrics are skipped.
            if (!wanted.Contains(rowId)) continue;

            // An accepted row increases the counter.
            if ((bool)Prop(observation, "принято")) accepted++;
        }

        // How many rows of this rubric are accepted.
        return accepted;
    }

    // The rows that changed their outcome between the readings.
    private static string[] ChangedRows(object before, object after, bool gainedNotLost)
    {
        // The outcomes before the training by the row number.
        var beforeMap = Observations(before).ToDictionary(
            row => (string)Prop(row, "строка"), row => (bool)Prop(row, "принято"), StringComparer.Ordinal);

        // The list of the changed rows.
        var changed = new List<string>();

        // Each observation after the training is compared with its outcome before it.
        foreach (var observation in Observations(after))
        {
            // The row number.
            var rowId = (string)Prop(observation, "строка");

            // The outcome after the training.
            var now = (bool)Prop(observation, "принято");

            // The outcome before the training; the absence of a record counts as a wrong answer.
            var was = beforeMap.TryGetValue(rowId, out var value) && value;

            // A gain: it was wrong, it became right.
            if (gainedNotLost && !was && now) changed.Add(rowId);

            // A loss: it was right, it became wrong.
            if (!gainedNotLost && was && !now) changed.Add(rowId);
        }

        // The list of the changed rows.
        return changed.ToArray();
    }

    // The actual answer by the row number in one set of readings.
    private static string AnswerOf(object readout, string rowId)
    {
        // Each observation is checked by the row number.
        foreach (var observation in Observations(readout))
            if ((string)Prop(observation, "строка") == rowId)
                return (string)Prop(observation, "фактический_ответ");

        // The row is not found: this is the absence of an observation and not an empty answer.
        return null;
    }

    // The list of observations from a record of readings.
    private static IEnumerable<object> Observations(object readout) =>
        (IEnumerable<object>)Prop(readout, "наблюдения");

    // Reading a field of an anonymous record by name.
    private static object Prop(object row, string name) => row.GetType().GetProperty(name).GetValue(row);

    // The bindings of the optimizer memory by the actually attached q/v adapters.
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        // The attached adapters of the target projections over all the blocks.
        var attached = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)))
            .ToArray();

        // The parameters of these adapters by reference identity.
        var allowed = attached
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);

        // The bindings are built only by the permitted parameters, in a stable order.
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();

        // Empty bindings mean a wrongly assembled arm.
        if (bindings.Length == 0) throw new InvalidOperationException("P109_ADAPTER_BINDINGS_EMPTY");

        // The ready bindings.
        return bindings;
    }

    // The fingerprint of a set of parameters: the shape and all the values in the declared order.
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        // The buffer of the bit-by-bit record.
        using var stream = new MemoryStream();

        // The writer of binary values on top of the buffer.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

        // Each parameter is written by its shape and its values.
        foreach (var parameter in parameters)
        {
            // The number of axes of the shape.
            writer.Write(parameter.Value.Shape.Rank);

            // Each axis of the shape.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);

            // Each value of the array.
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }

        // The buffer is written to the end.
        writer.Flush();

        // The hexadecimal hash of the whole buffer.
        return Sha(stream.ToArray());
    }

    // The receipt of the state of the experiment.
    private static void WriteStatus(string state, string detail)
    {
        // The state file is overwritten as a whole.
        WriteJson("status.json", new
        {
            опыт = ExperimentId,
            подслучай = Subcase,
            execution_status = state,
            стадия = _stage,
            подробность = detail,
            обновлений = _sftUpdates,
            генераций = _generations,
            оценочных_проходов = _scoringForwards,
            вызовов_оценщика_без_модели = _evaluatorCallsWithoutModel
        });
    }

    // The exit receipt with the full expenditure.
    private static void WriteExit(int code, string reason, Process process, Stopwatch watch, string stack)
    {
        // The process data is refreshed before the memory reading is taken.
        process.Refresh();

        // The exit file is overwritten as a whole.
        WriteJson("exit.json", new
        {
            код_выхода = code,
            причина = reason,
            стадия = _stage,
            обновлений = _sftUpdates,
            обучающих_проходов = _trainingForwards,
            генераций = _generations,
            оценочных_проходов = _scoringForwards,
            вызовов_оценщика_без_модели = _evaluatorCallsWithoutModel,
            время_прогона_с = watch.Elapsed.TotalSeconds,
            срок_прогона_с = RuntimeDeadlineSeconds,
            в_пределах_срока = watch.Elapsed.TotalSeconds <= RuntimeDeadlineSeconds,
            процессорное_время_с = process.TotalProcessorTime.TotalSeconds,
            пик_рабочего_набора_байт = process.PeakWorkingSet64,
            стек = stack
        });
    }

    // Writing the result file with line feeds without carriage returns.
    private static void WriteJson(string relativePath, object value)
    {
        // The full path inside the results directory.
        var path = Path.Combine(ResultRoot, relativePath);

        // The directory of the file exists before the writing.
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        // The text in a readable form.
        var text = JsonSerializer.Serialize(value, Json);

        // The carriage returns are removed: the evidence files are written fit for publication at once.
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");

        // The file ends with a line feed.
        if (!normalized.EndsWith("\n", StringComparison.Ordinal)) normalized += "\n";

        // Writing without an initial encoding marker.
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(normalized));
    }
}
