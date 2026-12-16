// Experiment 133: is the divergence of the separator sufficient to explain the only
// miss of the trained model. This is the execution of the card SEPARATOR-FORMAT-MISMATCH-01,
// written before the run and not changed after the run.
//
// What is known before this run. Experiment 132 measured: after sixty lessons
// of acquisition the parent checkpoint puts 22 tokens of the answer out of 23
// in first place on the repairing line Abs and 20 out of 21 on the damaged line Sign.
// In both cases exactly one and the same position is wrong, the very first position
// of the answer: token 408 (`st`) is required, the model puts token 10 (a line feed).
// Reading the code showed a divergence of formats: training joins the prompt and the answer
// by a line feed, and the prepared pair joins them end to end without a separator.
// What the reading did NOT prove: that correcting the separator will remove the wrong position.
//
// The only factor under study here is the format of joining the MEASURED
// sequence. The training, the material, the checkpoint, the number of lessons and
// the learning rate stay the same as in experiment 132. One and the same trained
// model is read in two ways: in the panel format (end to end, as in experiment 132) and
// in the training format (prompt + "\n" + chosen). Both readings are taken from ONE
// state of the weights in one run, so the difference between them cannot
// be explained by different training.
//
// The order of actions of the acquiring phase is reproduced to the last step the same way
// as in experiment 132, and saving the weights stands at exactly the same point. All new
// readings are performed AFTER the save, so that the built-in check of the byte-for-byte
// match of the trained states stays meaningful.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using ModelServer;
using TensorCore.Core;
using TrainableRouter.Training;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;

namespace ContinuousLearning;

public static class SeparatorFormatProbe
{
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";

    private const string FixturePath =
        @"C:\Users\usr01\Documents\xiigen\llm mvp\design to code session\replanning\possibleDifs\2026-10-20-learning-ingress-and-retention-review\ingress\fixtures\correction-collision.json";

    // The acquiring phase is reproduced the same as in experiment 132 and in the whole thread about
    // the collision of corrections. Changing the rate or the number of steps would mean measuring
    // another model and destroying the built-in check of the byte-for-byte match.
    private const float AcquireLearningRate = 3e-3f;
    private const int MaxAcquireUpdates = 60;
    private const int AcquireCheckEvery = 10;

    // The separator by which the acquiring phase joins the prompt and the answer. This
    // is the factor under study: the panel joins the same texts without it.
    private const string TrainingSeparator = "\n";

    private const int RowAbs = 0;
    private const int RowMagnitude = 1;
    private const int RowSign = 2;
    private const int RowNegate = 3;

    private const string FarHeldoutPrompt = "// file: Negate.cs";
    private const string FarHeldoutChosen = "static int Negate(int n)=>-n;";
    private const string FarHeldoutRejected = "static int Negate(int n)=>n;";

    private static readonly string[] RowKeys = { "abs", "magnitude", "sign", "negate" };

    private static readonly string[] RowNames =
    {
        "чинящая строка Abs",
        "ближайшая посторонняя строка Magnitude",
        "повреждаемая строка Sign",
        "дальняя чужая строка Negate"
    };

    // The expectations of the built-in checks, written out from the saved result of experiment
    // 132 BEFORE this run. If the instrument does not reproduce them, the readings of the factor
    // are not read.
    private static readonly ExpectedPanel[] ExpectedPanelReadings =
    {
        new("abs", 22, 23, new[] { 22 }, 1,
            "59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f", 47_899_519L),
        new("sign", 20, 21, new[] { 20 }, 1,
            "af714d961cc8d2cdc22a245afe3202e71564e9c5ac5f50dd09a8f7af4db426e4", 47_899_519L)
    };

    // The course of the work is written to disk right after every step: the shell buffers
    // the output, and without this an external observer has no sign of progress.
    private static string? _beatPath;

    private static void Beat(string message)
    {
        if (_beatPath is null) return;
        var line = $"{DateTimeOffset.Now:HH:mm:ss} {message}{Environment.NewLine}";
        using var stream = new FileStream(_beatPath, FileMode.Append, FileAccess.Write, FileShare.Read);
        var bytes = System.Text.Encoding.UTF8.GetBytes(line);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private static readonly JsonSerializerOptions ReadJson = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public static void Run(string outputRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputRoot);
        if (Directory.Exists(outputRoot) || File.Exists(outputRoot))
            throw new InvalidOperationException("SEP01_PROBE_RESULT_EXISTS");
        SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(outputRoot);
        _beatPath = Path.Combine(outputRoot, "progress.log");
        Beat("probe started");

        var token = CancellationToken.None;
        var whole = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        var fixtureBytes = File.ReadAllBytes(FixturePath);
        var digest = Sha(fixtureBytes);
        var fixture = JsonSerializer.Deserialize<ProbeFixture>(fixtureBytes, ReadJson)
            ?? throw new InvalidOperationException("SEP01_PROBE_FIXTURE_UNREADABLE");
        if (fixture.Heldout is null || fixture.Heldout.Length < 2)
            throw new InvalidOperationException("SEP01_PROBE_FIXTURE_ROWS_MISSING");

        Beat("loading canonical parent checkpoint and preparing material rows");
        var donor = LoadDonor(token);
        var batches = PrepareBatches(fixture, donor.Tokenizer);
        if (batches.Count != 4) throw new InvalidOperationException("SEP01_PROBE_ROW_COUNT_MISMATCH");
        Beat("parent checkpoint readable, four material rows prepared");

        var forwards = 0;

        // ── The untrained base in the panel format: the same reference point as in 132 ──
        var baseModel = donor.FreshModel();
        var baseRows = ReadAll(baseModel, donor.Tokenizer, batches, ref forwards);
        Beat($"base read: abs {baseRows[RowAbs].CorrectTokens}/{baseRows[RowAbs].Denominator}");

        // ── Two producing phases: the order inside each matches experiment 132 ──
        var producerAbs = RunProducer(
            RowAbs, fixture.Prompt, fixture.Chosen,
            donor, batches, outputRoot, ref forwards);
        var producerSign = RunProducer(
            RowSign, fixture.Heldout[1].Prompt, fixture.Heldout[1].Chosen,
            donor, batches, outputRoot, ref forwards);

        var producers = new[] { producerAbs, producerSign };

        // ── Built-in check 1: the match with experiment 132 in the panel format ─────
        var panelChecks = producers.Select(p =>
        {
            var expected = ExpectedPanelReadings.Single(e => e.Row == p.RowKey);
            var actual = p.PanelAfter;
            return new
            {
                row = p.RowKey,
                rowName = p.RowName,
                expectedCorrectTokens = expected.CorrectTokens,
                actualCorrectTokens = actual.CorrectTokens,
                expectedDenominator = expected.Denominator,
                actualDenominator = actual.Denominator,
                expectedWrongPositionsFromEnd = expected.WrongPositionsFromEnd,
                actualWrongPositionsFromEnd = actual.WrongPositionsFromEnd,
                expectedLastPositionGoldRank = expected.LastPositionGoldRank,
                actualLastPositionGoldRank = actual.LastPositionGoldRank,
                matches =
                    actual.CorrectTokens == expected.CorrectTokens &&
                    actual.Denominator == expected.Denominator &&
                    actual.LastPositionGoldRank == expected.LastPositionGoldRank &&
                    actual.WrongPositionsFromEnd.SequenceEqual(expected.WrongPositionsFromEnd)
            };
        }).ToArray();

        // ── Built-in check 2: the byte-for-byte match of the trained states ─────
        var stateChecks = producers.Select(p =>
        {
            var expected = ExpectedPanelReadings.Single(e => e.Row == p.RowKey);
            return new
            {
                row = p.RowKey,
                rowName = p.RowName,
                expectedSha256 = expected.StateSha256,
                actualSha256 = p.StateSha256,
                expectedBytes = expected.StateBytes,
                actualBytes = p.StateBytes,
                matches = string.Equals(p.StateSha256, expected.StateSha256, StringComparison.Ordinal) &&
                          p.StateBytes == expected.StateBytes
            };
        }).ToArray();

        // ── Built-in checks 3 and 4: keeping the prefix and the match of the targets ───
        var formatChecks = producers.Select(p => new
        {
            row = p.RowKey,
            rowName = p.RowName,
            promptWithSeparatorTokenCount = p.Training.PromptWithSeparatorTokenCount,
            fullSequenceTokenCount = p.Training.FullSequenceTokenCount,
            prefixPreserved = p.Training.PrefixPreserved,
            responseTargetsIdenticalToPanel = p.Training.ResponseTargetsIdenticalToPanel,
            panelResponseTokenIds = p.Training.PanelResponseTokenIds,
            trainingResponseTokenIds = p.Training.TrainingResponseTokenIds,
            comparable = p.Training.PrefixPreserved && p.Training.ResponseTargetsIdenticalToPanel
        }).ToArray();

        var allBuiltInChecksClean =
            panelChecks.All(c => c.matches) &&
            stateChecks.All(c => c.matches) &&
            formatChecks.All(c => c.comparable);

        // ── Yardsticks declared in advance: the comparison of the two formats ────────────────
        var formatComparison = producers.Select(p => new
        {
            row = p.RowKey,
            rowName = p.RowName,
            panel = new
            {
                correctTokens = p.PanelAfter.CorrectTokens,
                denominator = p.PanelAfter.Denominator,
                wrongPositionsFromEnd = p.PanelAfter.WrongPositionsFromEnd,
                firstAnswerPositionGoldRank = p.PanelAfter.Positions[0].GoldRank,
                firstAnswerPositionRequiredText = p.PanelAfter.Positions[0].TargetText,
                firstAnswerPositionModelText = p.PanelAfter.Positions[0].ArgmaxText,
                lastAnswerPositionGoldRank = p.PanelAfter.LastPositionGoldRank,
                lastAnswerPositionCorrect = p.PanelAfter.LastPositionCorrect
            },
            trainingFormat = new
            {
                correctTokens = p.Training.Readout.CorrectTokens,
                denominator = p.Training.Readout.Denominator,
                wrongPositionsFromEnd = p.Training.Readout.WrongPositionsFromEnd,
                firstAnswerPositionGoldRank = p.Training.Readout.Positions[0].GoldRank,
                firstAnswerPositionRequiredText = p.Training.Readout.Positions[0].TargetText,
                firstAnswerPositionModelText = p.Training.Readout.Positions[0].ArgmaxText,
                lastAnswerPositionGoldRank = p.Training.Readout.LastPositionGoldRank,
                lastAnswerPositionCorrect = p.Training.Readout.LastPositionCorrect
            },
            trainingFormatIsFullyCorrect = p.Training.Readout.AllCorrect,
            correctTokenDelta = p.Training.Readout.CorrectTokens - p.PanelAfter.CorrectTokens
        }).ToArray();

        // ── The outcome by the rule declared by the card ────────────────────────────
        var bothFormatsComparable = formatChecks.All(c => c.comparable);
        var bothRowsFullyCorrectInTrainingFormat = producers.All(p => p.Training.Readout.AllCorrect);
        var panelUnchanged = panelChecks.All(c => c.matches);
        var explanationSufficient =
            bothFormatsComparable && bothRowsFullyCorrectInTrainingFormat && panelUnchanged;

        whole.Stop();
        process.Refresh();
        Beat("both producer phases done, writing result");

        WriteNew(Path.Combine(outputRoot, "separator-format.json"), new
        {
            instrument = "SEP01-SEPARATOR-FORMAT-MISMATCH",
            card = "SEPARATOR-FORMAT-MISMATCH-01",
            experiment133 = new
            {
                question = "Достаточно ли расхождения разделителя между обучением и измерением, чтобы объяснить единственную неверную позицию обученной модели",
                whereTheQuestionCameFrom = "поправка к опыту 132: чтение кода доказало, что обучение склеивает запрос и ответ переводом строки, а подготовленная пара склеивает их встык без разделителя; достаточность этого объяснения осталась неизмеренной",
                singleFactor = "формат склейки измеряемой последовательности: формат панели (встык) против формата обучения (prompt + перевод строки + ответ). Обучение, материал, контрольная точка, число уроков и скорость обучения не меняются",
                whyOneRunIsEnoughForTheComparison = "оба чтения снимаются с одного и того же состояния весов в одном прогоне, поэтому разница между ними не может объясняться разным обучением",
                declaredPrediction = "расхождения разделителя достаточно: в формате обучения обе строки дают полное совпадение, неверных позиций ноль; в формате панели обе строки остаются как в опыте 132; место правильного знака в первой позиции ответа в формате обучения равно 1 на обеих строках",
                predictionBasis = "в формате обучения первая позиция ответа видит слева ровно тот контекст, на котором её шестьдесят раз учили; все остальные позиции в обоих форматах видят одинаковый верный префикс и уже верны",
                rivalPredictionOne = "объяснение частичное: первая позиция становится верной, но ломается другая, ранее верная позиция",
                rivalPredictionTwo = "объяснение не подтверждается: первая позиция остаётся неверной и в формате обучения",
                rivalPredictionThree = "формат обучения хуже: верных знаков меньше, чем в формате панели",
                rivalPredictionFour = "сравнение невозможно: словарь склеивает знак через границу запроса и ответа, и два формата сравнивают разные целевые последовательности",
                honestTrackRecord = "в опыте 131 не сбылось ни одного из пяти объявленных предсказаний; в опыте 132 главное предсказание опровергнуто целиком, один соперник сбылся наполовину",
                declaredDeviationsFromCard = new[]
                {
                    "нет: приобретающая фаза, материал, число уроков и скорость обучения взяты из опыта 132 без изменений, а все новые чтения выполняются после сохранения весов"
                }
            },
            fixture = new { path = FixturePath, sha256 = digest },
            donorIdentity = new
            {
                manifestSha256 = B0ManifestSha256,
                weightsSha256 = B0WeightsSha256,
                checkpointParameterEntries = 55,
                baseParameters = 39,
                verified = true
            },
            baseUntrained = new
            {
                explanation = "родительская контрольная точка без единого урока, формат панели: точка отсчёта, совпадающая с опытом 132",
                rows = baseRows
            },
            builtInCheckOne_panelMatchesExperiment132 = panelChecks,
            builtInCheckTwo_trainedStateBytesMatchExperiment132 = stateChecks,
            builtInChecksThreeAndFour_formatComparability = formatChecks,
            allBuiltInChecksClean,
            declaredMeasure_formatComparison = formatComparison,
            declaredMeasure_fullCost = new
            {
                producerSftUpdates = producers.Sum(p => p.UpdatesUsed),
                consumerLessons = 0,
                preferenceSteps = 0,
                scoringForwards = forwards,
                generateCalls = 0,
                externalTeacherCalls = 0
            },
            producers = producers.Select(p => new
            {
                row = p.RowKey,
                rowName = p.RowName,
                updatesUsed = p.UpdatesUsed,
                firstLoss = p.FirstLoss,
                lastLoss = p.LastLoss,
                wallMs = p.WallMs,
                statePath = p.StatePath,
                stateSha256 = p.StateSha256,
                stateBytes = p.StateBytes,
                progress = p.Progress,
                panelAfter = p.PanelAfter,
                panelAllRowsAfter = p.PanelAllRowsAfter,
                trainingFormatAfter = p.Training.Readout,
                trainingFormatDetail = new
                {
                    separator = "перевод строки",
                    promptWithSeparatorTokenCount = p.Training.PromptWithSeparatorTokenCount,
                    fullSequenceTokenCount = p.Training.FullSequenceTokenCount,
                    prefixPreserved = p.Training.PrefixPreserved,
                    responseTargetsIdenticalToPanel = p.Training.ResponseTargetsIdenticalToPanel
                }
            }).ToArray(),
            verdict = new
            {
                bothFormatsComparable,
                panelUnchangedFromExperiment132 = panelUnchanged,
                bothRowsFullyCorrectInTrainingFormat,
                explanationSufficient,
                text = !bothFormatsComparable
                    ? "COMPARISON_NOT_POSSIBLE: словарь склеивает знак через границу запроса и ответа, два формата сравнивают разные целевые последовательности"
                    : explanationSufficient
                        ? "SEPARATOR_EXPLAINS_THE_MISS: в своём формате обученная модель воспроизводит ответ целиком; 22 из 23 — предел измерения в чужом для обучения формате, а не предел модели"
                        : "SEPARATOR_DOES_NOT_FULLY_EXPLAIN_THE_MISS: исправление разделителя не привело обе строки к полному совпадению; у промаха есть и другая причина"
            },
            limitations = new[]
            {
                "Это опыт об измерении, а не об обучении: ни один вес не изменён сверх той же приобретающей фазы, что в опыте 132",
                "Все показания сняты с принудительной подачей правильного префикса; свободная генерация не измерялась ни в одном формате",
                "Две строки — это две строки; вывод не распространяется на весь материал без отдельной проверки",
                "Опыт не назначает исправление продуктового кода: какой формат правилен для подготовленной пары — отдельное решение",
                "Прежние сравнения плеч нити не пересчитываются: разрыв форматов одинаков во всех плечах и сокращается при сравнении",
                "Ранг правильного знака считается по сырым значениям на выходе модели, без температуры и без отсечения",
                "Диагностический инструмент; продуктовый код не изменён, карточки и результаты других опытов не менялись"
            },
            wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
            wholeRunSeconds = whole.Elapsed.TotalSeconds
        });

        Console.WriteLine(
            $"PROBE_OK comparable={bothFormatsComparable} panelUnchanged={panelUnchanged} " +
            $"explanationSufficient={explanationSufficient} " +
            $"abs panel {producerAbs.PanelAfter.CorrectTokens}/{producerAbs.PanelAfter.Denominator} " +
            $"training {producerAbs.Training.Readout.CorrectTokens}/{producerAbs.Training.Readout.Denominator} " +
            $"sign panel {producerSign.PanelAfter.CorrectTokens}/{producerSign.PanelAfter.Denominator} " +
            $"training {producerSign.Training.Readout.CorrectTokens}/{producerSign.Training.Readout.Denominator} " +
            $"forwards={forwards}");
    }

    // One producing phase. Everything up to and including saving the weights repeats
    // experiment 132 step by step; the reading in the training format is added after the save.
    private static Producer RunProducer(
        int rowIndex, string prompt, string chosen,
        DonorContext donor, IReadOnlyList<DpoVectorBatch> batches,
        string outputRoot, ref int forwards)
    {
        var rowKey = RowKeys[rowIndex];
        var rowName = RowNames[rowIndex];
        Beat($"producer {rowKey}: fresh parent-checkpoint load");
        var model = donor.FreshModel();

        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = MaxAcquireUpdates,
            MaxLr = AcquireLearningRate, MinLr = AcquireLearningRate,
            GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0.01f
        });
        var optimizer = new AdamW(0.9f, 0.95f, 0.01f, 1e-8f);
        var ids = donor.Tokenizer.Encode(prompt + TrainingSeparator + chosen);

        var losses = new List<float>();
        var progress = new List<object>();
        var used = 0;
        var watch = Stopwatch.StartNew();

        for (var i = 0; i < MaxAcquireUpdates; i++)
        {
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, ids, 1f));
            used++;
            if ((i + 1) % AcquireCheckEvery != 0) continue;

            // The same bounded stop by mastery as in experiment 132: the criterion
            // is read in the panel format, otherwise the course of the training would change.
            var own = Read(model, donor.Tokenizer, batches[rowIndex], rowIndex, ref forwards);
            progress.Add(new
            {
                update = i + 1,
                loss = losses[^1],
                correctTokens = own.CorrectTokens,
                denominator = own.Denominator,
                lastPositionCorrect = own.LastPositionCorrect,
                lastPositionGoldRank = own.LastPositionGoldRank,
                wrongPositionsFromEnd = own.WrongPositionsFromEnd
            });
            Beat($"producer {rowKey} update {i + 1}: loss={losses[^1]:F6} " +
                 $"correct={own.CorrectTokens}/{own.Denominator} lastOk={own.LastPositionCorrect}");
            if (own.AllCorrect) break;
        }

        watch.Stop();
        var statePath = Path.Combine(outputRoot, $"producer-{rowKey}.bin");
        model.SaveCheckpoint(statePath);
        var stateBytes = new FileInfo(statePath).Length;
        var stateSha = Sha(File.ReadAllBytes(statePath));
        Beat($"producer {rowKey} finished after {used} updates, state saved, sha={stateSha[..16]}");

        // The reading in the panel format, the same as in experiment 132.
        var panelAll = ReadAll(model, donor.Tokenizer, batches, ref forwards);

        // The new reading: the same trained model in the training format.
        var training = ReadTrainingFormat(
            model, donor.Tokenizer, prompt, chosen, rowIndex, panelAll[rowIndex], ref forwards);
        Beat($"producer {rowKey} training-format read: " +
             $"correct={training.Readout.CorrectTokens}/{training.Readout.Denominator} " +
             $"comparable={training.PrefixPreserved && training.ResponseTargetsIdenticalToPanel}");

        return new Producer(
            rowKey, rowName, used, losses[0], losses[^1], watch.Elapsed.TotalMilliseconds,
            statePath, stateSha, stateBytes, progress.ToArray(),
            panelAll[rowIndex], panelAll, training);
    }

    // The reading in the training format: the sequence is joined by the same
    // separator it was trained with, and the positions after it are considered the answer ones.
    private static TrainingFormatReading ReadTrainingFormat(
        LlmModel model, BpeTokenizer tokenizer, string prompt, string chosen,
        int rowIndex, RowReadout panelAfter, ref int forwards)
    {
        var promptWithSeparator = tokenizer.Encode(prompt + TrainingSeparator);
        var full = tokenizer.Encode(prompt + TrainingSeparator + chosen);

        // Check 3: the tokens of the prompt with the separator must stay the beginning
        // of the full sequence. Otherwise the vocabulary merged a token across the boundary.
        var prefixPreserved =
            full.Count > promptWithSeparator.Count &&
            full.Take(promptWithSeparator.Count).SequenceEqual(promptWithSeparator);

        var responseStart = promptWithSeparator.Count;
        var length = full.Count;
        var idsData = new float[length];
        var maskData = new float[length];
        for (var i = 0; i < length; i++)
        {
            idsData[i] = full[i];
            // The answer mask opens exactly the positions that go after
            // the separator: exactly they are compared with the panel format.
            maskData[i] = i >= responseStart ? 1f : 0f;
        }

        var idsTensor = new Tensor(idsData, new TensorShape(1, length));
        var maskTensor = new Tensor(maskData, new TensorShape(1, length));
        var positions = SidePositions(model, tokenizer, idsTensor, maskTensor);
        forwards++;

        var correct = positions.Count(p => p.Correct);
        var wrong = positions.Where(p => !p.Correct).Select(p => p.FromEnd).ToArray();
        var required = string.Concat(positions.Select(p => p.TargetText));
        var produced = string.Concat(positions.Select(p => p.ArgmaxText));
        var readout = new RowReadout(
            RowKeys[rowIndex], RowNames[rowIndex], correct, positions.Length,
            correct == positions.Length, positions[^1].Correct, positions[^1].GoldRank, wrong,
            required, produced, positions);

        // Check 4: the set of target tokens of the answer must match the panel format
        // token for token. The difference must be only in the left context.
        var trainingTargets = positions.Select(p => p.TargetTokenId).ToArray();
        var panelTargets = panelAfter.Positions.Select(p => p.TargetTokenId).ToArray();
        var identical = trainingTargets.SequenceEqual(panelTargets);

        return new TrainingFormatReading(
            readout, promptWithSeparator.Count, full.Count,
            prefixPreserved, identical, panelTargets, trainingTargets);
    }

    private static int RowIndexOf(string rowKey) => Array.IndexOf(RowKeys, rowKey);

    private static RowReadout[] ReadAll(
        LlmModel model, BpeTokenizer tokenizer,
        IReadOnlyList<DpoVectorBatch> batches, ref int forwards)
    {
        var rows = new RowReadout[batches.Count];
        for (var index = 0; index < batches.Count; index++)
            rows[index] = Read(model, tokenizer, batches[index], index, ref forwards);
        return rows;
    }

    // The reading of one prepared pair by positions: the panel format, end to end.
    private static RowReadout Read(
        LlmModel model, BpeTokenizer tokenizer, DpoVectorBatch batch, int rowIndex, ref int forwards)
    {
        var inner = batch.Batch;
        var positions = SidePositions(
            model, tokenizer, inner.ChosenIds, inner.ChosenResponseMask ?? inner.ChosenMask);
        forwards++;
        var correct = positions.Count(p => p.Correct);
        var last = positions[^1];
        var wrong = positions.Where(p => !p.Correct).Select(p => p.FromEnd).ToArray();
        var required = string.Concat(positions.Select(p => p.TargetText));
        var produced = string.Concat(positions.Select(p => p.ArgmaxText));
        return new RowReadout(
            RowKeys[rowIndex], RowNames[rowIndex], correct, positions.Length,
            correct == positions.Length, last.Correct, last.GoldRank, wrong,
            required, produced, positions);
    }

    // The decoding of one token into visible text: without it only numbers remain in the report,
    // from which a person cannot understand what exactly failed.
    private static string Text(BpeTokenizer tokenizer, int tokenId)
    {
        try
        {
            return tokenizer.Decode(new List<int> { tokenId });
        }
        catch (Exception exception)
        {
            return "<не расшифровано: " + exception.GetType().Name + ">";
        }
    }

    // The analysis of the model output at every position opened by the mask: which token must
    // stand there, which token the model puts first and what place the right one takes.
    private static PositionScore[] SidePositions(
        LlmModel model, BpeTokenizer tokenizer, Tensor ids, Tensor mask)
    {
        var logits = model.Forward(ids, training: false);
        var t = logits.Shape.Dimensions[1];
        var v = logits.Shape.Dimensions[2];
        var targets = new List<int>();
        var argmaxes = new List<int>();
        var ranks = new List<int>();

        for (var i = 0; i < t - 1; i++)
        {
            if (mask.Data[i + 1] == 0f) continue;
            var targetId = (int)ids.Data[i + 1];

            var maxValue = float.NegativeInfinity;
            var best = 0;
            for (var j = 0; j < v; j++)
            {
                var value = logits.Data[i * v + j];
                if (value > maxValue) { maxValue = value; best = j; }
            }

            var goldLogit = logits.Data[i * v + targetId];
            var above = 0;
            for (var j = 0; j < v; j++) if (logits.Data[i * v + j] > goldLogit) above++;

            targets.Add(targetId);
            argmaxes.Add(best);
            ranks.Add(above + 1);
        }

        if (targets.Count == 0) throw new InvalidOperationException("SEP01_PROBE_NO_RESPONSE_TARGETS");

        var result = new PositionScore[targets.Count];
        for (var k = 0; k < targets.Count; k++)
            result[k] = new PositionScore(
                k, targets.Count - 1 - k,
                targets[k], Text(tokenizer, targets[k]),
                argmaxes[k], Text(tokenizer, argmaxes[k]),
                argmaxes[k] == targets[k], ranks[k]);
        return result;
    }

    private static IReadOnlyList<DpoVectorBatch> PrepareBatches(ProbeFixture fixture, BpeTokenizer tokenizer)
    {
        var preferences = new[]
        {
            Preference(fixture.Prompt, fixture.Chosen, fixture.Rejected),
            Preference(fixture.Heldout![0].Prompt, fixture.Heldout[0].Chosen, fixture.Heldout[0].Rejected),
            Preference(fixture.Heldout[1].Prompt, fixture.Heldout[1].Chosen, fixture.Heldout[1].Rejected),
            Preference(FarHeldoutPrompt, FarHeldoutChosen, FarHeldoutRejected)
        };
        return Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer));
    }

    private static LogicalDpoPreferenceExample Preference(string prompt, string chosen, string rejected) =>
        new(prompt, chosen, rejected)
        {
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
        };

    // Loading the candidate: the same parent checkpoint and the same identity
    // check as in the whole thread about the collision of corrections and in experiment 132.
    private static DonorContext LoadDonor(CancellationToken cancellationToken)
    {
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, RepositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null) throw new InvalidOperationException(verified.ErrorCode);
        var options = verified.Value;

        LlmModel Load()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null) throw new InvalidOperationException(loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.Step != 1 || parent.ParentCheckpoint is not null ||
                parent.ManifestSha256 != B0ManifestSha256 || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.DpoApplication != RepositoryOwnedModelCheckpointDpoApplication.InitialBaselineNoUpdate ||
                loaded.Value.Model.GetCheckpointParameterEntries().Count != 55 ||
                loaded.Value.Model.BaseParameters.Count != 39)
                throw new InvalidOperationException("SEP01_PROBE_SAVED_ROOT_IDENTITY_MISMATCH");
            return loaded.Value.Model;
        }

        return new DonorContext(Load, options.Tokenizer);
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is { } value
            ? value
            : throw new InvalidOperationException(result.ErrorCode + ":" + result.ErrorMessage);

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private sealed record DonorContext(Func<LlmModel> FreshModel, BpeTokenizer Tokenizer);

    private sealed record ExpectedPanel(
        string Row,
        int CorrectTokens,
        int Denominator,
        int[] WrongPositionsFromEnd,
        int LastPositionGoldRank,
        string StateSha256,
        long StateBytes);

    public sealed record PositionScore(
        int Index,
        int FromEnd,
        int TargetTokenId,
        string TargetText,
        int ArgmaxTokenId,
        string ArgmaxText,
        bool Correct,
        int GoldRank);

    public sealed record RowReadout(
        string Row,
        string RowName,
        int CorrectTokens,
        int Denominator,
        bool AllCorrect,
        bool LastPositionCorrect,
        int LastPositionGoldRank,
        int[] WrongPositionsFromEnd,
        string RequiredAnswerText,
        string ModelFirstPlaceText,
        PositionScore[] Positions);

    private sealed record TrainingFormatReading(
        RowReadout Readout,
        int PromptWithSeparatorTokenCount,
        int FullSequenceTokenCount,
        bool PrefixPreserved,
        bool ResponseTargetsIdenticalToPanel,
        int[] PanelResponseTokenIds,
        int[] TrainingResponseTokenIds);

    private sealed record Producer(
        string RowKey,
        string RowName,
        int UpdatesUsed,
        float FirstLoss,
        float LastLoss,
        double WallMs,
        string StatePath,
        string StateSha256,
        long StateBytes,
        object[] Progress,
        RowReadout PanelAfter,
        RowReadout[] PanelAllRowsAfter,
        TrainingFormatReading Training);

    private sealed record ProbeFixture(
        string Prompt,
        string Chosen,
        string Rejected,
        string CurrentIndexedSource,
        string CorrectedSource,
        ProbeHeldout[]? Heldout);

    private sealed record ProbeHeldout(string Id, string Prompt, string Chosen, string Rejected);
}
