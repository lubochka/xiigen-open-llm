// Experiment 132: the qualification of the donor. This is the execution of the corrected card
// DPO-TERMINAL-TARGET-QUALIFIED-02, assigned by the audit of all the experiments from the first to
// the hundred and twenty-ninth in place of the withdrawn experiment 43. The card was not changed.
//
// The only question the card studies: does the parent checkpoint saved in the
// repository master the LAST token of the answer, or does its
// constant mistake sit in the middle of the answer. It is known from the saved data
// of the thread on the collision of edits that after sixty acquisition lessons this
// model masters 22 answer tokens out of 23. What is NOT known is which exact
// position remains wrong. The counter "22 of 23" does not say this.
//
// The instrument does exactly this and nothing more: it acquires the text of the line by real
// native supervised training from a fresh independent load of the parent
// checkpoint, then reads EACH position of the answer separately:
// which token must stand there, which token the model puts first, whether they matched and
// which place the right token takes in the list of all the tokens of the vocabulary.
//
// The qualification by the card is strict and is checked BEFORE any comparison: the donor
// is qualified if the last token is guessed as the first place on at least two
// different lines of the material and this is not bought by a worsening of the other positions
// by more than one token. When the qualification is not passed, the comparison does not
// start at all, and in this instrument it is absent by construction.
//
// The differences from the card are recorded explicitly in the output file. The main one: the card
// says "the preparation is performed once", meaning a ban on the four
// IDENTICAL trainings of the former bridge. Here there are two producing phases, and they are not
// identical: each teaches ITS OWN line of the material from its own independent load.
// Two is the smallest number at which the condition declared by the card itself,
// "on at least two different lines", can be checked at all.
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

public static class DonorQualificationProbe
{
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";

    private const string FixturePath =
        @"C:\Users\usr01\Documents\xiigen\llm mvp\design to code session\replanning\possibleDifs\2026-10-20-learning-ingress-and-retention-review\ingress\fixtures\correction-collision.json";

    // The acquiring phase is reproduced exactly as in the thread on the collision
    // of edits: it is its state that the card names as the candidate for a donor. To change
    // the rate or the number of steps would mean to measure a different model.
    private const float AcquireLearningRate = 3e-3f;
    private const int MaxAcquireUpdates = 60;
    private const int AcquireCheckEvery = 10;

    // The order of the material lines in the prepared pairs. It is set by the pair builder
    // below and matches the order of the whole thread on the collision of edits.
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

    // The progress of the work is written to disk right after each step: without this an external
    // observer has no sign of progress, because the shell buffers the output.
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
            throw new InvalidOperationException("DQ01_PROBE_RESULT_EXISTS");
        SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(outputRoot);
        _beatPath = Path.Combine(outputRoot, "progress.log");
        Beat("probe started");

        var token = CancellationToken.None;
        var whole = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        var fixtureBytes = File.ReadAllBytes(FixturePath);
        var digest = Sha(fixtureBytes);
        var fixture = JsonSerializer.Deserialize<ProbeFixture>(fixtureBytes, ReadJson)
            ?? throw new InvalidOperationException("DQ01_PROBE_FIXTURE_UNREADABLE");
        if (fixture.Heldout is null || fixture.Heldout.Length < 2)
            throw new InvalidOperationException("DQ01_PROBE_FIXTURE_ROWS_MISSING");

        Beat("loading canonical parent checkpoint and preparing material rows");
        var donor = LoadDonor(token);
        var batches = PrepareBatches(fixture, donor.Tokenizer);
        if (batches.Count != 4) throw new InvalidOperationException("DQ01_PROBE_ROW_COUNT_MISMATCH");
        Beat("parent checkpoint readable, four material rows prepared");

        var forwards = 0;

        // ── The untrained base: what the parent checkpoint can do before the lesson ──
        var baseModel = donor.FreshModel();
        var baseRows = ReadAll(baseModel, donor.Tokenizer, batches, ref forwards);
        Beat($"base read: abs {baseRows[RowAbs].CorrectTokens}/{baseRows[RowAbs].Denominator}, " +
             $"last correct={baseRows[RowAbs].LastPositionCorrect}");

        // ── Two producing phases, each on its own line of the material ──────────
        var producerAbs = RunProducer(
            RowAbs, fixture.Prompt, fixture.Chosen,
            donor, batches, outputRoot, ref forwards);
        var producerSign = RunProducer(
            RowSign, fixture.Heldout[1].Prompt, fixture.Heldout[1].Chosen,
            donor, batches, outputRoot, ref forwards);

        var producers = new[] { producerAbs, producerSign };

        // ── The qualification by the condition declared by the card ──────────────
        // The last token is guessed as the first place on at least two different lines
        // of the material, and on these lines no more than one position in all is wrong.
        var lastTokenCorrectRows = producers.Count(p => p.OwnRowAfter.LastPositionCorrect);
        var cleanLastTokenRows = producers.Count(p =>
            p.OwnRowAfter.LastPositionCorrect &&
            p.OwnRowAfter.Denominator - p.OwnRowAfter.CorrectTokens <= 1);
        var qualified = lastTokenCorrectRows >= 2 && cleanLastTokenRows >= 2;

        // The main question of the card: where the constant mistake sits on the acquired
        // line, in the last position or in the middle of the answer.
        var persistentErrorPlacement = producers.Select(p => new
        {
            row = p.RowKey,
            rowName = p.RowName,
            correctTokens = p.OwnRowAfter.CorrectTokens,
            denominator = p.OwnRowAfter.Denominator,
            wrongPositionCount = p.OwnRowAfter.Denominator - p.OwnRowAfter.CorrectTokens,
            wrongPositionsFromEnd = p.OwnRowAfter.WrongPositionsFromEnd,
            lastPositionCorrect = p.OwnRowAfter.LastPositionCorrect,
            persistentErrorIsLastPosition =
                p.OwnRowAfter.WrongPositionsFromEnd.Length > 0 &&
                p.OwnRowAfter.WrongPositionsFromEnd.Contains(0),
            persistentErrorIsOnlyInTheMiddle =
                p.OwnRowAfter.WrongPositionsFromEnd.Length > 0 &&
                !p.OwnRowAfter.WrongPositionsFromEnd.Contains(0)
        }).ToArray();

        whole.Stop();
        process.Refresh();
        Beat("both producer phases done, writing result");

        WriteNew(Path.Combine(outputRoot, "donor-qualification.json"), new
        {
            instrument = "DQ01-DONOR-QUALIFICATION",
            card = "DPO-TERMINAL-TARGET-QUALIFIED-02",
            experiment132 = new
            {
                question = "Осваивает ли сохранённая в репозитории родительская контрольная точка последний знак ответа, или её постоянная ошибка сидит в середине ответа",
                whereTheQuestionCameFrom = "аудит всех опытов 1-129 снял прежний опыт 43 как некорректно поставленный: фактор сдвинутого входа ни при какой длине не меняет, какая настоящая цель получает градиент, поэтому согласованное сравнение двух плеч по обучению последнего знака невозможно по устройству. Открытым осталось другое: способна ли вообще модель этого семейства выучить последний знак",
                whyThisCandidate = "это единственная модель семейства, про которую по сохранённым данным известно, что она осваивает ответные знаки: 22 из 23 после шестидесяти уроков приобретения. Чего по сохранённым данным не известно — какая именно позиция остаётся неверной",
                singleFactor = "ни одного: это измерительный опыт, а не сравнение. Сравнение по карточке не стартует до пройденной квалификации",
                qualificationRule = "донор квалифицирован, если последний знак угадан как первое место хотя бы на двух разных строках материала и это не достигнуто ухудшением остальных позиций более чем на один знак",
                declaredPrediction = "донор НЕ квалифицируется: постоянная ошибка 22 из 23 сидит именно в последней позиции. Точечная оценка: последний знак не угадан ни на одной строке; ранг правильного последнего знака остаётся выше десяти",
                predictionBasis = "последний знак ответа — единственная позиция, у которой нет правого контекста; в прежней модели опыта 43 именно он дал ранг 100 и 41 при полке потерь. Семейство общее: тот же словарь, та же архитектура, те же адаптеры низкого ранга",
                rivalPredictionOne = "донор квалифицируется: последний знак угадан на обеих строках, а постоянная ошибка сидит в середине. Тогда квалифицированный старт в этом семействе достижим",
                rivalPredictionTwo = "квалификация частичная: последний знак угадан ровно на одной строке. Тогда потолок зависит от материала, а не от модели",
                rivalPredictionThree = "донор несовместим: словарь, длина контекста или устройство материала не позволяют поставить вопрос без изменения конфигурации",
                negativeOutcomeIsAllowed = "отрицательный исход объявлен допустимым и полезным: он закрывает вопрос ответом «известных способных моделей нет», и тогда выбор конфигурации — продуктовое решение владельца, а не правка внутри карточки",
                honestTrackRecord = "это первый прогон по перепоставленной карточке; прежний опыт 43 снят как некорректно поставленный, его результаты сохранены как историческое свидетельство",
                declaredDeviationsFromCard = new[]
                {
                    "две производящие фазы вместо одной: карточка запрещает четыре ОДИНАКОВЫХ обучения прежнего моста, а здесь каждая фаза учит СВОЮ строку материала из своей независимой загрузки. Две — наименьшее число, при котором объявленное самой карточкой условие «хотя бы на двух разных строках» вообще проверяемо",
                    $"скорость обучения приобретающей фазы {AcquireLearningRate} и до {MaxAcquireUpdates} обновлений с ранней остановкой по усвоению: это в точности приобретающая фаза нити о столкновении правок, то есть именно то состояние, которое карточка называет кандидатом",
                    "сравнение не выполняется ни при каком исходе квалификации: карточка назначает только квалификационный опыт"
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
                explanation = "родительская контрольная точка без единого урока: столько знаков ответа она ставит первым местом сама по себе",
                rows = baseRows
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
                progress = p.Progress,
                ownRowAfter = p.OwnRowAfter,
                allRowsAfter = p.AllRowsAfter
            }).ToArray(),
            declaredMeasureOne_persistentErrorPlacement = persistentErrorPlacement,
            declaredMeasureTwo_lastTokenGoldRank = producers.Select(p => new
            {
                row = p.RowKey,
                rowName = p.RowName,
                beforeAcquisition = baseRows[RowIndexOf(p.RowKey)].LastPositionGoldRank,
                afterAcquisition = p.OwnRowAfter.LastPositionGoldRank
            }).ToArray(),
            declaredMeasureThree_lastTokenIsFirstPlace = producers.Select(p => new
            {
                row = p.RowKey,
                rowName = p.RowName,
                beforeAcquisition = baseRows[RowIndexOf(p.RowKey)].LastPositionCorrect,
                afterAcquisition = p.OwnRowAfter.LastPositionCorrect
            }).ToArray(),
            declaredMeasureFour_correctAnswerTokens = producers.Select(p => new
            {
                row = p.RowKey,
                rowName = p.RowName,
                beforeAcquisition = baseRows[RowIndexOf(p.RowKey)].CorrectTokens,
                afterAcquisition = p.OwnRowAfter.CorrectTokens,
                denominator = p.OwnRowAfter.Denominator
            }).ToArray(),
            declaredMeasureFive_fullCost = new
            {
                producerSftUpdates = producers.Sum(p => p.UpdatesUsed),
                consumerLessons = 0,
                preferenceSteps = 0,
                scoringForwards = forwards,
                generateCalls = 0,
                externalTeacherCalls = 0
            },
            qualification = new
            {
                rule = "последний знак как первое место хотя бы на двух разных строках материала, и не более одной неверной позиции всего на этих строках",
                producerRowsMeasured = producers.Length,
                lastTokenCorrectRows,
                cleanLastTokenRows,
                qualified,
                comparisonStarted = false,
                verdict = qualified
                    ? "DONOR_QUALIFIED: последний знак освоен на двух разных строках; квалифицированный старт в этом семействе достижим"
                    : "DONOR_NOT_QUALIFIED: последний знак не освоен на двух разных строках; по карточке сравнение не стартует, и это объявленный допустимый исход",
                whatThisClosesWhenNotQualified = "вопрос «есть ли в семействе модель, способная выучить последний знак» закрывается ответом «известных нет»; следующий шаг — продуктовое решение владельца о конфигурации, а не ещё один прогон"
            },
            limitations = new[]
            {
                "Это квалификационный опыт, а не сравнение: он не отвечает, какой обучающий фактор лучше работает на последней позиции",
                "Две производящие строки — это две строки; вывод о семействе опирается на общий словарь, общую архитектуру и общие адаптеры, а не на полный перебор материала",
                "Увеличение скрытого размера, ранга адаптеров, скорости обучения и размораживание выходной головы здесь не назначались и не проверялись",
                "Все показания сняты с принудительной подачей правильного префикса; свободная генерация не измерялась",
                "Ранг правильного знака считается по сырым значениям на выходе модели, без температуры и без отсечения",
                "Диагностический инструмент; продуктовый код не изменён и ничего не принято в каноническое дерево"
            },
            wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
            wholeRunSeconds = whole.Elapsed.TotalSeconds
        });

        Console.WriteLine(
            $"PROBE_OK qualified={qualified} lastTokenCorrectRows={lastTokenCorrectRows}/2 " +
            $"abs {producerAbs.OwnRowAfter.CorrectTokens}/{producerAbs.OwnRowAfter.Denominator} lastOk={producerAbs.OwnRowAfter.LastPositionCorrect} " +
            $"sign {producerSign.OwnRowAfter.CorrectTokens}/{producerSign.OwnRowAfter.Denominator} lastOk={producerSign.OwnRowAfter.LastPositionCorrect} " +
            $"forwards={forwards}");
    }

    // One producing phase: a fresh independent load of the parent
    // checkpoint, then supervised training on its own line of the material.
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
        var ids = donor.Tokenizer.Encode(prompt + "\n" + chosen);

        var losses = new List<float>();
        var progress = new List<object>();
        var used = 0;
        var watch = Stopwatch.StartNew();

        for (var i = 0; i < MaxAcquireUpdates; i++)
        {
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, ids, 1f));
            used++;
            if ((i + 1) % AcquireCheckEvery != 0) continue;

            // A bounded stop by the same declared criterion of learning
            // as in the thread on the collision of edits.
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
                 $"correct={own.CorrectTokens}/{own.Denominator} lastOk={own.LastPositionCorrect} " +
                 $"lastRank={own.LastPositionGoldRank}");
            if (own.AllCorrect) break;
        }

        watch.Stop();
        var statePath = Path.Combine(outputRoot, $"producer-{rowKey}.bin");
        model.SaveCheckpoint(statePath);
        Beat($"producer {rowKey} finished after {used} updates, state saved");

        var allAfter = ReadAll(model, donor.Tokenizer, batches, ref forwards);
        return new Producer(
            rowKey, rowName, used, losses[0], losses[^1], watch.Elapsed.TotalMilliseconds,
            statePath, progress.ToArray(), allAfter[rowIndex], allAfter);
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

    // Reading one line of the material by positions: this is the whole novelty of the instrument.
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
        // The required answer and what the model puts in the first place at each position:
        // when the correct prefix is forced, this shows directly
        // where exactly it diverges from the sample.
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
            // A failure of the decoding is visible in the report and not hidden: this is diagnostics.
            return "<не расшифровано: " + exception.GetType().Name + ">";
        }
    }

    // The parsing of the model's output at each position of the answer: which token must stand there,
    // which token the model puts first and which place the right token takes.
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

        if (targets.Count == 0) throw new InvalidOperationException("DQ01_PROBE_NO_RESPONSE_TARGETS");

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

    // The loading of the candidate for a donor: the same parent checkpoint,
    // the same identity check as in the whole thread on the collision of edits.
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
                throw new InvalidOperationException("DQ01_PROBE_SAVED_ROOT_IDENTITY_MISMATCH");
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

    private sealed record Producer(
        string RowKey,
        string RowName,
        int UpdatesUsed,
        float FirstLoss,
        float LastLoss,
        double WallMs,
        string StatePath,
        object[] Progress,
        RowReadout OwnRowAfter,
        RowReadout[] AllRowsAfter);

    private sealed record ProbeFixture(
        string Prompt,
        string Chosen,
        string Rejected,
        string CurrentIndexedSource,
        string CorrectedSource,
        ProbeHeldout[]? Heldout);

    private sealed record ProbeHeldout(string Id, string Prompt, string Chosen, string Rejected);
}
