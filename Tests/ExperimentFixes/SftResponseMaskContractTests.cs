// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of supervised training for the work "supervised training
// learns on the answer in the assigned mask mode" (work identifier Q43 /
// FIX-MS, the card docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments/23-sft-response-mask.md, experiment MS01).
//
// What is checked here, in human terms. Supervised training (SFT, Supervised
// Fine-Tuning) receives one row in which the task comes
// first and after it the right answer. What must be taught is the answer: the model
// receives the task as its input anyway, and penalising its positions means spending
// half of the step on memorising the question itself. Before the transfer the training step penalised
// all the shifted targets in a row. Now next to the former step there is a second one, to which the
// caller explicitly passes a mask: one is a position of the answer, zero is a position of
// the task.
//
// The main risk of this work and what exactly is proven. The danger is not in the formula but
// in a silent change of the default behaviour: if the new mode becomes the
// default, the loss, the gradient and the weights will change for every existing
// caller, and not one existing check will turn red, because they do not know
// about the modes. So two things are proven here at once:
//   1. the former path did not shift: its loss matches a number written out
//      independently, and the assigned mode with a mask of all ones reproduces the same
//      loss and the same weights bit for bit;
//   2. the assigned mode really excludes the task: what enters the gradient is
//      exactly the positions of the answer, at the positions of the task it equals zero, and the divisor
//      stays the number of shifted targets (124) and not the number of ones in the mask (33).
//
// About the instrument, separately. The assertion "the gradient is zero at the positions of the task" is easy
// to obtain with a broken meter that shows zero everywhere. So the very
// same way of counting must show noticeably non-zero numbers at the positions of the answer:
// this is the positive control of the instrument, and it is checked below by
// the assertion about the largest gradient. The divisor is counted separately: the numbers of
// the product are compared with an independent expectation with the divisor 124 and must
// diverge from the expectation with the divisor 33.
//
// This is NOT a measurement of benefit. The number recorded in the card, "the preference margin on
// the first set is minus 75.13 percent", was accepted by the project owner on 22 November 2026,
// is not a gate and is not measured again here: the quality of training, medians,
// a comparison of two arms and long training are not performed here. The training set is
// minimal: exactly three updates on tiny models, as assigned by the
// card (section 4, tiny companions).
namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using TensorCore.Core;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

public sealed class SftResponseMaskContractTests(ITestOutputHelper output) : IDisposable
{
    // The tiny size from the card (section 4): vocabulary 256, window 8, hidden
    // size 8, one layer, two query heads, one key and value head,
    // inner size of the network 16.
    private static readonly ModelConfig Tiny = new()
    {
        VocabSize = 256,
        ContextLen = 8,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16
    };

    // The measured set of the card: 125 tokens, that is, 124 shifted targets, of
    // which 33 are positions of the answer. It is these two numbers that are checked as the divisor and
    // as the number of penalised rows.
    private const int MeasuredTargets = 124;
    private const int MeasuredResponseTargets = 33;

    // The tolerance of comparing the product, which computes in single precision, with the independent
    // expectation computed in double precision. The same tolerance as in the neighbouring check of
    // the backward pass.
    private const double Tolerance = 1e-6;

    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"sft-response-mask-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    // ── Check 1. The former path did not shift, and a mask of all ones
    //    reproduces it; the answer mask counts over its own positions and with the same divisor.
    //    Exactly three updates: one for each independent instance.
    [Fact]
    public void DefaultStepKeepsItsNumbersAndAllOnesMaskReproducesThemWhileResponseMaskDoesNot()
    {
        Directory.CreateDirectory(_root);
        var trainingConfig = TinyTrainingConfig();

        // One and the same lesson for all the arms: four tokens, that is, three shifted
        // targets. The answer mask closes two positions of the task and leaves the last one.
        int[] lesson = [1, 2, 3, 4];
        float[] allOnes = [1f, 1f, 1f];
        float[] responseOnly = [0f, 0f, 1f];
        const float Weight = 1f;

        // Four independent instances with one and the same numbers: three arms and
        // one for reading the state before training.
        var armDefault = PlainModel(seed: 17);
        var armAllOnes = PlainModel(seed: 17);
        var armResponse = PlainModel(seed: 17);
        var reader = PlainModel(seed: 17);
        Assert.Equal(ParameterBits(armDefault), ParameterBits(armAllOnes));
        Assert.Equal(ParameterBits(armDefault), ParameterBits(armResponse));
        Assert.Equal(ParameterBits(armDefault), ParameterBits(reader));

        // The state before training is read with a separate instance by the very same
        // call that the product makes. The determinism of the pass is checked
        // right here: two identical instances must give one and the same numbers,
        // otherwise the independent expectation below would be computed from the wrong logits.
        var logitsForExpectation = reader.Forward(TokenTensor(lesson), training: true);
        var logitsControl = PlainModel(seed: 17).Forward(TokenTensor(lesson), training: true);
        Assert.Equal(
            logitsForExpectation.Data.Select(BitConverter.SingleToInt32Bits).ToArray(),
            logitsControl.Data.Select(BitConverter.SingleToInt32Bits).ToArray());

        // ── The independent expectation, computed here and not taken from the product ──
        // Row i predicts token i+1. The loss of the former path is the mean of the
        // negative logarithms of the probabilities of the right token over all three
        // rows. The loss of the answer mode is the same, but only the positions of the
        // answer contribute, while the divisor stays the former number of rows.
        var rows = lesson.Length - 1;
        Assert.Equal(3, rows);
        var negativeLogProbabilities = new double[rows];
        for (var row = 0; row < rows; row++)
        {
            var probabilities = Softmax(logitsForExpectation, row, Tiny.VocabSize);
            negativeLogProbabilities[row] = -Math.Log(probabilities[lesson[row + 1]]);
        }

        var expectedDefaultLoss = negativeLogProbabilities.Sum() / rows;
        var expectedResponseLoss = negativeLogProbabilities
            .Select((value, row) => value * responseOnly[row]).Sum() / rows;

        // ── Three updates of the product: the former path, a mask of all ones, the answer mask ──
        var lossDefault = new Trainer(trainingConfig)
            .TrainSupervisedNextTokenStep(armDefault, new AdamW(weightDecay: 0f), lesson, Weight);
        var lossAllOnes = new Trainer(trainingConfig)
            .TrainSupervisedNextTokenStepMasked(
                armAllOnes, new AdamW(weightDecay: 0f), lesson, Weight, allOnes);
        var lossResponse = new Trainer(trainingConfig)
            .TrainSupervisedNextTokenStepMasked(
                armResponse, new AdamW(weightDecay: 0f), lesson, Weight, responseOnly);

        // The former path matched the number written out independently.
        Assert.True(Math.Abs(lossDefault - expectedDefaultLoss) <= Tolerance,
            $"прежний путь дал {lossDefault:R}, независимое ожидание {expectedDefaultLoss:R}, " +
            $"расхождение {Math.Abs(lossDefault - expectedDefaultLoss):R}");

        // A mask of all ones reproduced the former path bit for bit: the new code
        // does not introduce another normalisation and does not change the order of accumulation.
        Assert.Equal(
            BitConverter.SingleToInt32Bits(lossDefault),
            BitConverter.SingleToInt32Bits(lossAllOnes));
        Assert.Equal(ParameterBits(armDefault), ParameterBits(armAllOnes));

        // The answer mask counts over its own positions and divides by the former number of rows.
        Assert.True(Math.Abs(lossResponse - expectedResponseLoss) <= Tolerance,
            $"режим ответа дал {lossResponse:R}, независимое ожидание {expectedResponseLoss:R}, " +
            $"расхождение {Math.Abs(lossResponse - expectedResponseLoss):R}");

        // The comparison was not a comparison of the same with the same: the answer mode is
        // really another step, with another loss and other weights.
        Assert.NotEqual(
            BitConverter.SingleToInt32Bits(lossDefault),
            BitConverter.SingleToInt32Bits(lossResponse));
        Assert.NotEqual(ParameterBits(armDefault), ParameterBits(armResponse));

        // And the divisor of the answer mode is three and not one: otherwise the loss would be exactly
        // three times larger.
        var lossIfDividedByOnes = negativeLogProbabilities[2];
        Assert.True(Math.Abs(lossResponse - lossIfDividedByOnes) > 100 * Tolerance,
            $"режим ответа дал {lossResponse:R}, что неотличимо от деления на число " +
            $"единиц маски ({lossIfDividedByOnes:R}): делитель перестал быть числом строк");

        output.WriteLine(
            $"урок {string.Join(",", lesson)}: сдвинутых целей {rows}, вес {Weight:R}, словарь {Tiny.VocabSize}.");
        output.WriteLine(
            $"прежний путь: потеря {lossDefault:R}, независимое ожидание {expectedDefaultLoss:R}, " +
            $"расхождение {Math.Abs(lossDefault - expectedDefaultLoss):R} при допуске {Tolerance:R}.");
        output.WriteLine(
            $"маска из одних единиц: потеря {lossAllOnes:R}, биты совпали с прежним путём " +
            $"({BitConverter.SingleToInt32Bits(lossAllOnes)}), веса после шага совпали бит в бит.");
        output.WriteLine(
            $"маска ответа [0,0,1]: потеря {lossResponse:R}, независимое ожидание {expectedResponseLoss:R}; " +
            $"при делителе по числу единиц было бы {lossIfDividedByOnes:R} — это не оно.");
        output.WriteLine(
            "обновлений ровно три, по одному на экземпляр; длинного обучения и измерения пользы здесь нет.");
        output.WriteLine(
            "записанное в карточке число запаса предпочтения минус 75,13 процента принято владельцем " +
            "22 ноября 2026, воротами не является и здесь не перемеривалось.");
    }

    // ── Check 2. The gradient on the measured set of the card: 124 shifted targets,
    //    33 positions of the answer. A pure harness, not one pass of the model.
    [Fact]
    public void ResponseMaskZeroesPromptGradientRowsAndKeepsTheShiftedTargetDenominator()
    {
        var vocabulary = Tiny.VocabSize;
        var random = new Random(17);

        // The logits are given by numbers and not by a pass of the model: this way exactly
        // the recording of the gradient and the divisor are checked, without an extra pass and without training.
        var data = new float[MeasuredTargets * vocabulary];
        for (var cell = 0; cell < data.Length; cell++)
            data[cell] = (float)((random.NextDouble() - .5) * 6);
        var targets = new int[MeasuredTargets];
        for (var row = 0; row < MeasuredTargets; row++)
            targets[row] = random.Next(vocabulary);

        // The mask of the measured set: first the positions of the task and of the separator, then
        // 33 positions of the answer up to the end of the row.
        var mask = new float[MeasuredTargets];
        var promptTargets = MeasuredTargets - MeasuredResponseTargets;
        Assert.Equal(91, promptTargets);
        for (var row = promptTargets; row < MeasuredTargets; row++) mask[row] = 1f;
        Assert.Equal((float)MeasuredResponseTargets, mask.Sum());

        const float Weight = .75f;
        // The same scale that the product passes: the weight divided by the number of shifted
        // targets. It is precisely this number that is checked as the divisor.
        var scale = Weight / MeasuredTargets;

        // ── The product's backward pass: the assigned mode ──
        var maskedLogits = new Tensor(data.ToArray(), new TensorShape(1, MeasuredTargets, vocabulary));
        MaskedBackwardLoss(maskedLogits, targets, scale, mask);
        var masked = maskedLogits.Grad!.Data.ToArray();

        // ── The product's backward pass: the former path with the same scale ──
        var plainLogits = new Tensor(data.ToArray(), new TensorShape(1, MeasuredTargets, vocabulary));
        BackwardLoss(plainLogits, targets, scale);
        var plain = plainLogits.Grad!.Data.ToArray();

        // ── The independent expectation with the divisor 124 ──
        // For a row with target y the derivative equals the difference between the distribution of the row and
        // the unit vector of the target, multiplied by the scale and by the value of the mask.
        // Below this is written out directly, in double precision.
        var expected = new double[masked.Length];
        for (var row = 0; row < MeasuredTargets; row++)
        {
            if (mask[row] == 0f) continue;
            var probabilities = Softmax(maskedLogits, row, vocabulary);
            for (var column = 0; column < vocabulary; column++)
            {
                expected[row * vocabulary + column] =
                    (probabilities[column] - (column == targets[row] ? 1d : 0d)) * scale * mask[row];
            }
        }

        var worstDeviation = 0d;
        var worstCell = -1;
        for (var cell = 0; cell < masked.Length; cell++)
        {
            var deviation = Math.Abs(masked[cell] - expected[cell]);
            if (deviation <= worstDeviation) continue;
            worstDeviation = deviation;
            worstCell = cell;
        }

        Assert.True(worstDeviation <= Tolerance,
            $"клетка {worstCell}: продукт дал {(worstCell < 0 ? 0f : masked[worstCell]):R}, " +
            $"независимое ожидание {(worstCell < 0 ? 0d : expected[worstCell]):R}, " +
            $"расхождение {worstDeviation:R}");

        // ── The positions of the task: exactly zero, every cell ──
        var promptCells = 0;
        var firstNonZeroPromptCell = -1;
        for (var row = 0; row < promptTargets; row++)
        {
            for (var column = 0; column < vocabulary; column++)
            {
                promptCells++;
                var value = masked[row * vocabulary + column];
                if (value != 0f && firstNonZeroPromptCell < 0)
                    firstNonZeroPromptCell = row * vocabulary + column;
            }
        }

        Assert.Equal(promptTargets * vocabulary, promptCells);
        Assert.True(firstNonZeroPromptCell < 0,
            $"клетка {firstNonZeroPromptCell} позиции задания (строка " +
            $"{(firstNonZeroPromptCell < 0 ? -1 : firstNonZeroPromptCell / vocabulary)}) получила " +
            $"{(firstNonZeroPromptCell < 0 ? 0f : masked[firstNonZeroPromptCell]):R} вместо нуля: " +
            "маска ответа протекла на задание");

        // ── The positive control of the instrument: by the same way of counting the positions
        //    of the answer give noticeably non-zero numbers. Without this the assertion about the zeros
        //    above cannot be told from the blindness of the meter.
        var largestResponseGradient = 0d;
        for (var row = promptTargets; row < MeasuredTargets; row++)
        {
            for (var column = 0; column < vocabulary; column++)
            {
                largestResponseGradient = Math.Max(
                    largestResponseGradient, Math.Abs(masked[row * vocabulary + column]));
            }
        }

        Assert.True(largestResponseGradient > 100 * Tolerance,
            $"градиент позиций ответа почти нулевой ({largestResponseGradient:R}): " +
            "прибор показывает нули везде, и утверждение о нулях задания ничего не значит");

        // ── The divisor stayed the number of shifted targets and not the number of ones ──
        // The shortest proof: at the positions of the answer the numbers of the assigned
        // mode match the former path cell for cell with the same scale.
        // If the divisor had become 33, they would be exactly 124/33 times larger.
        var worstKeptRowDeviation = 0d;
        for (var row = promptTargets; row < MeasuredTargets; row++)
        {
            for (var column = 0; column < vocabulary; column++)
            {
                var cell = row * vocabulary + column;
                worstKeptRowDeviation = Math.Max(
                    worstKeptRowDeviation, Math.Abs((double)masked[cell] - plain[cell]));
            }
        }

        Assert.Equal(0d, worstKeptRowDeviation);

        var denominatorRatio = (double)MeasuredTargets / MeasuredResponseTargets;
        var worstDeviationFromWrongDenominator = 0d;
        for (var row = promptTargets; row < MeasuredTargets; row++)
        {
            for (var column = 0; column < vocabulary; column++)
            {
                var cell = row * vocabulary + column;
                worstDeviationFromWrongDenominator = Math.Max(
                    worstDeviationFromWrongDenominator,
                    Math.Abs(masked[cell] - expected[cell] * denominatorRatio));
            }
        }

        Assert.True(worstDeviationFromWrongDenominator > 100 * Tolerance,
            $"числа продукта неотличимы от деления на 33 (расхождение " +
            $"{worstDeviationFromWrongDenominator:R}): проверка делителя ничего не доказывает");

        output.WriteLine(
            $"сдвинутых целей {MeasuredTargets}, позиций ответа {MeasuredResponseTargets}, " +
            $"позиций задания {promptTargets}, словарь {vocabulary}, вес {Weight:R}, масштаб {scale:R}.");
        output.WriteLine(
            $"наибольшее расхождение с независимым ожиданием {worstDeviation:R} в клетке {worstCell} " +
            $"при допуске {Tolerance:R}.");
        output.WriteLine(
            $"позиции задания: проверено клеток {promptCells}, ненулевых нет " +
            $"(первая ненулевая {firstNonZeroPromptCell}).");
        output.WriteLine(
            $"положительный контроль прибора: наибольший градиент позиций ответа " +
            $"{largestResponseGradient:R} при пороге {100 * Tolerance:R} — тот же способ счёта " +
            "показывает заметно ненулевые числа, значит нули задания настоящие.");
        output.WriteLine(
            $"делитель: на позициях ответа назначенный режим совпал с прежним путём клетка в клетку " +
            $"(расхождение {worstKeptRowDeviation:R}); расхождение с делителем 33 " +
            $"{worstDeviationFromWrongDenominator:R} при отношении {denominatorRatio:R}.");
    }

    // ── Check 3. An unfit mask is rejected before the pass of the model and without training.
    [Fact]
    public void InvalidMaskIsRefusedBeforeAnyForwardOrUpdate()
    {
        Directory.CreateDirectory(_root);
        var trainingConfig = TinyTrainingConfig();
        var model = PlainModel(seed: 17);
        var before = ParameterBits(model);
        int[] lesson = [1, 2, 3, 4];

        // An absent mask: the mode is given explicitly, so its absence does not
        // silently turn into "teach everything".
        Assert.Throws<ArgumentNullException>(() => new Trainer(trainingConfig)
            .TrainSupervisedNextTokenStepMasked(
                model, new AdamW(weightDecay: 0f), lesson, 1f, null!));
        AssertNothingMoved(model, before, "отсутствующая маска");

        // Unfit masks: shorter and longer than the number of shifted targets, a fractional
        // value, a not-a-number, an infinity and a mask of all zeros.
        var refusals = new (string Name, float[] Mask)[]
        {
            ("короче числа целей", [1f, 1f]),
            ("длиннее числа целей", [1f, 1f, 1f, 1f]),
            ("дробное значение", [0f, .5f, 1f]),
            ("не-число", [0f, float.NaN, 1f]),
            ("бесконечность", [0f, float.PositiveInfinity, 1f]),
            ("одни нули", [0f, 0f, 0f])
        };

        foreach (var (name, mask) in refusals)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Trainer(trainingConfig)
                .TrainSupervisedNextTokenStepMasked(
                    model, new AdamW(weightDecay: 0f), lesson, 1f, mask));
            AssertNothingMoved(model, before, name);
        }

        output.WriteLine(
            $"отвергнуто случаев {refusals.Length + 1}: отсутствующая маска, " +
            $"{string.Join(", ", refusals.Select(refusal => refusal.Name))}.");
        output.WriteLine(
            "после каждого отказа веса совпадают с состоянием до вызова бит в бит, " +
            "а градиенты пусты или нулевые: ни прохода, ни обновления не было.");
    }

    // ── Check 4. The contract of the mode type itself: the default is "all targets", and it is
    //    the zero value, so an unfilled field means the former training
    //    target and not training only on the answer.
    [Fact]
    public void TargetModeDefaultIsAllTargetsAndStaysTheZeroValue()
    {
        // The unfilled value of the type must be "all targets": it is precisely this
        // that saves any future caller who forgot to name the mode.
        Assert.Equal(
            ContinuousLearning.SupervisedTargetMode.AllTargets,
            default(ContinuousLearning.SupervisedTargetMode));
        // The same requirement as a number: "all targets" is zero, "only the answer" is not zero.
        Assert.Equal(0, (int)ContinuousLearning.SupervisedTargetMode.AllTargets);
        Assert.NotEqual(0, (int)ContinuousLearning.SupervisedTargetMode.ResponseTargets);

        // There are exactly two values. If someone adds a third one, this check will turn red
        // and force a decision on which label this third value puts into the fingerprint:
        // it must not silently receive the identity of the default.
        Assert.Equal(
            2,
            Enum.GetValues<ContinuousLearning.SupervisedTargetMode>().Length);

        output.WriteLine(
            "режим цели: умолчание «все цели» = 0, «только ответ» = "
            + $"{(int)ContinuousLearning.SupervisedTargetMode.ResponseTargets}; значений 2.");
    }

    // ── Check 5. The main case of compatibility: in the default mode
    //    the fingerprint of the lesson is the same as it was before the mode entered the
    //    builder at all. The expectation is written out here independently, by the order of the fields of
    //    the former fingerprint, without the target label, so this is a comparison with a number
    //    taken on the code before the change and not with a new number of the product.
    [Fact]
    public void LessonDigestInDefaultModeKeepsTheValueItHadBeforeTheModeExisted()
    {
        var lessons = TwoLessonsQ43();

        // The product's value in the default mode.
        var product = LessonBatchDigestQ43(
            lessons,
            ContinuousLearning.SupervisedTargetMode.AllTargets);
        Assert.True(product.IsSuccess, product.ErrorMessage);

        // The independent expectation of the former byte stream: the number of lessons, the name of the first
        // version and then the fields of each lesson. There is no target label in it: this is how the
        // builder computed before this change.
        Assert.Equal(
            LessonBatchDigestIndependentlyQ43(lessons, objectiveMarker: null),
            product.Value);

        // The fingerprint stays the same sixty-four characters: neither the schema
        // of the candidate record nor the length of the field changed.
        Assert.Equal(64, product.Value!.Length);

        // A repeated computation gives the same value: a repeat falls on the same
        // recorded candidate and not into a second pass of training.
        var again = LessonBatchDigestQ43(
            lessons,
            ContinuousLearning.SupervisedTargetMode.AllTargets);
        Assert.Equal(product.Value, again.Value);

        output.WriteLine(
            $"режим по умолчанию: отпечаток {product.Value} совпал с независимо "
            + "выписанным прежним потоком байт, значит прежние принятые уроки "
            + "опознаются по-прежнему.");
    }

    // ── Check 6. The fingerprint distinguishes the modes: the same lesson presented in
    //    the mode "only the answer" gives another fingerprint and cannot pass for an already
    //    accepted one. The expectation for the answer mode is also written out independently: the name of
    //    the label is written here literally and not read from the product.
    [Fact]
    public void LessonDigestSeparatesTheResponseOnlyObjectiveFromTheDefaultOne()
    {
        var lessons = TwoLessonsQ43();

        var allTargets = LessonBatchDigestQ43(
            lessons,
            ContinuousLearning.SupervisedTargetMode.AllTargets);
        var responseTargets = LessonBatchDigestQ43(
            lessons,
            ContinuousLearning.SupervisedTargetMode.ResponseTargets);
        Assert.True(allTargets.IsSuccess, allTargets.ErrorMessage);
        Assert.True(responseTargets.IsSuccess, responseTargets.ErrorMessage);

        // The main assertion: two modes are two different fingerprints.
        Assert.NotEqual(allTargets.Value, responseTargets.Value);

        // The independent expectation of the answer mode: the same stream plus its own target label
        // right after the version name.
        Assert.Equal(
            LessonBatchDigestIndependentlyQ43(
                lessons,
                ResponseTargetsObjectiveMarkerQ43),
            responseTargets.Value);

        // The answer mode is also stable under a repeat and also has sixty-four characters.
        Assert.Equal(64, responseTargets.Value!.Length);
        Assert.Equal(
            responseTargets.Value,
            LessonBatchDigestQ43(
                lessons,
                ContinuousLearning.SupervisedTargetMode.ResponseTargets).Value);

        output.WriteLine(
            $"различение режимов: «все цели» {allTargets.Value}, «только ответ» "
            + $"{responseTargets.Value} — значения разные, оба по 64 знака.");
    }

    // ── Check 7. An unnamed value of the mode is rejected and does not silently take the
    //    identity of the default: otherwise a foreign mode would receive the fingerprint of the former
    //    lesson and would be accepted as an already accepted one.
    [Fact]
    public void UnnamedTargetModeIsRefusedInsteadOfBorrowingTheDefaultIdentity()
    {
        var lessons = TwoLessonsQ43();
        var defaultDigest = LessonBatchDigestQ43(
            lessons,
            ContinuousLearning.SupervisedTargetMode.AllTargets);

        // A value that the type does not have: not one name names it.
        var unnamed = LessonBatchDigestQ43(
            lessons,
            (ContinuousLearning.SupervisedTargetMode)7);

        // A refusal and not a fingerprint: the name of the refusal is the same with which the builder
        // rejects any unfit set.
        Assert.False(unnamed.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_SUPERVISED_BATCH_INVALID", unnamed.ErrorCode);
        // And separately: this is not the default under another name.
        Assert.NotEqual(defaultDigest.Value, unnamed.Value);

        output.WriteLine(
            $"безымянный режим 7 отвергнут с именем {unnamed.ErrorCode}; "
            + "личность умолчания он не получил.");
    }

    // The name of the target label of the mode "only the answer", written out here literally. It is NOT
    // read from the product: a typo in the product must turn red here and not
    // match itself.
    private const string ResponseTargetsObjectiveMarkerQ43 =
        "xiigen.dpo-supervised-example-batch.objective.response-targets.v1";

    // Two fixed lessons with a constant capture time: the fingerprint must be
    // reproducible, so there is not a single current time here.
    private static ContinuousLearning.TrainingExample[] TwoLessonsQ43()
        =>
        [
            new(
                "как починить абсолютное значение",
                "вернуть минус значение для отрицательных",
                "BUG",
                1.0,
                new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.FromHours(3)),
                "источник-1"),
            new(
                "что делает этот план",
                "он описывает перенос режима цели",
                "PLAN",
                2.5,
                new DateTimeOffset(2026, 11, 23, 12, 0, 1, TimeSpan.FromHours(3)),
                null),
        ];

    // The product's builder of the lesson fingerprint is private, so it is called through
    // reflection, by the same technique by which this file already calls the private parts
    // of the backward pass. This way the check sees exactly the value that will go into the
    // candidate record, and the product surface is not widened for the sake of the check.
    private static readonly MethodInfo ProductLessonBatchDigestQ43 =
        typeof(ContinuousLearning.IncrementalTrainer).GetMethod(
            "BuildTrainingExampleBatchSha256",
            BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("SFT_RESPONSE_MASK_LESSON_BATCH_DIGEST_MISSING");

    private static AgentInfrastructure.OperationResult<string> LessonBatchDigestQ43(
        IReadOnlyList<ContinuousLearning.TrainingExample> examples,
        ContinuousLearning.SupervisedTargetMode targetMode)
    {
        try
        {
            return (AgentInfrastructure.OperationResult<string>)
                ProductLessonBatchDigestQ43.Invoke(null, [examples, targetMode])!;
        }
        catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
        {
            throw wrapped.InnerException;
        }
    }

    // An independent computation of the fingerprint by the described order of the fields: the number of lessons,
    // the name of the first version, then, only for the mode "only the answer", the target label, and
    // then for each lesson the request, the answer, the domain, the identity of the source, the weight and the capture
    // time with its offset. For the default mode the label is not put at all:
    // this is what the compatibility with the formerly accepted lessons consists of.
    private static string LessonBatchDigestIndependentlyQ43(
        IReadOnlyList<ContinuousLearning.TrainingExample> examples,
        string? objectiveMarker)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendNumberQ43(hash, examples.Count);
        AppendTextQ43(hash, "xiigen.dpo-supervised-example-batch.v1");
        if (objectiveMarker is not null) AppendTextQ43(hash, objectiveMarker);
        foreach (var example in examples)
        {
            AppendTextQ43(hash, example.Prompt);
            AppendTextQ43(hash, example.Response);
            AppendTextQ43(hash, example.Domain);
            AppendTextQ43(hash, example.SourceId);
            AppendLongQ43(hash, BitConverter.DoubleToInt64Bits(example.Weight));
            AppendLongQ43(hash, example.CapturedAt.Ticks);
            AppendLongQ43(hash, example.CapturedAt.Offset.Ticks);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    // The length of a string and its bytes; an absent string is marked with a length of minus one.
    private static void AppendTextQ43(IncrementalHash hash, string? value)
    {
        if (value is null)
        {
            AppendNumberQ43(hash, -1);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        AppendNumberQ43(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    // A four-byte number, least significant byte first.
    private static void AppendNumberQ43(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // An eight-byte number, least significant byte first.
    private static void AppendLongQ43(IncrementalHash hash, long value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // Not one number of the model shifted and not one gradient was left: the refusal
    // cost zero passes and zero updates.
    private static void AssertNothingMoved(LlmModel model, int[] before, string caseName)
    {
        Assert.Equal(before, ParameterBits(model));
        Assert.DoesNotContain(
            model.Parameters().Select(parameter => parameter.Grad?.Data.ToArray()),
            gradient => gradient is not null && gradient.Any(value => value != 0f));
        Assert.False(string.IsNullOrEmpty(caseName));
    }

    // A tiny training configuration: the checkpoints and the journal of the product
    // loop are not used here, the learning rate is constant, there is no warm-up.
    private TrainingConfig TinyTrainingConfig()
        => new()
        {
            BatchSize = 1,
            SeqLen = 2,
            MaxLr = 1e-3f,
            MinLr = 1e-3f,
            WarmupSteps = 0,
            TotalSteps = 1,
            GradAccumSteps = 1,
            GradClipNorm = 1f,
            WeightDecay = 0f,
            CheckpointEvery = int.MaxValue,
            CheckpointDir = _root,
            LogEvery = int.MaxValue
        };

    // The tokens of the lesson in the same form in which the training step passes them.
    private static Tensor TokenTensor(int[] tokenIds)
        => new(
            tokenIds.Take(tokenIds.Length - 1).Select(id => (float)id).ToArray(),
            new TensorShape(1, tokenIds.Length - 1));

    // The bits of all the numbers of the model: a comparison by bits does not forgive a single
    // changed cell, including the difference between zero and minus zero.
    private static int[] ParameterBits(LlmModel model)
        => model.Parameters()
            .SelectMany(parameter => parameter.Value.Data)
            .Select(BitConverter.SingleToInt32Bits)
            .ToArray();

    // An independent probability distribution of a row: the same stable device with the
    // subtraction of the largest value, but in double precision and with its own code.
    private static double[] Softmax(Tensor logits, int row, int vocabulary)
    {
        var maximum = double.NegativeInfinity;
        for (var column = 0; column < vocabulary; column++)
            maximum = Math.Max(maximum, logits.Data[row * vocabulary + column]);
        var exponentials = new double[vocabulary];
        double denominator = 0;
        for (var column = 0; column < vocabulary; column++)
        {
            exponentials[column] = Math.Exp(logits.Data[row * vocabulary + column] - maximum);
            denominator += exponentials[column];
        }

        for (var column = 0; column < vocabulary; column++) exponentials[column] /= denominator;
        return exponentials;
    }

    private static readonly MethodInfo ProductMaskedBackwardLoss =
        typeof(Trainer).GetMethod("MaskedBackwardLoss", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("SFT_RESPONSE_MASK_MASKED_BACKWARD_MISSING");

    private static readonly MethodInfo ProductBackwardLoss =
        typeof(Trainer).GetMethod("BackwardLoss", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("SFT_RESPONSE_MASK_BACKWARD_MISSING");

    private static void MaskedBackwardLoss(
        Tensor logits, int[] targets, float scale, float[] mask)
        => Unwrap(() => ProductMaskedBackwardLoss.Invoke(null, [logits, targets, scale, mask]));

    private static void BackwardLoss(Tensor logits, int[] targets, float scale)
        => Unwrap(() => ProductBackwardLoss.Invoke(null, [logits, targets, scale]));

    private static void Unwrap(Func<object?> call)
    {
        try { call(); }
        catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
        {
            throw wrapped.InnerException;
        }
    }

    // A tiny model with reproducible numbers: the same technique as in the neighbouring
    // check of the backward pass, so that the arms start from one state.
    private static LlmModel PlainModel(int seed)
    {
        var model = new LlmModel(Tiny);
        var random = new Random(seed);
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }
}
