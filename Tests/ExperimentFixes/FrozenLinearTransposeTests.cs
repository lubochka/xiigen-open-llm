// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the reuse of a transposed unchanging
// matrix of a linear layer for the work "The unchanging matrix of a linear layer is not
// transposed every time" (work identifier FIX-LFT, card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 55-frozen-linear-transpose-cache.md, experiment FTR01).
//
// What is checked here, in human terms. A linear layer multiplies the input by
// the transposed matrix of its weights. While nobody trains the matrix, these are
// one and the same numbers each time, and computing them anew on each pass is
// a repetition of the same work. The question is simple: does the reuse give the same
// numbers as the former path, and can what is remembered diverge from the matrix.
//
// What is changed in the product. In the forward pass of Linear.Forward the unconditional call of
// TensorOps.Transpose is replaced with a question to an open freezing scope: "is there
// a transposition of exactly this unchanging matrix that can be read
// again?". A negative answer and the absence of a scope mean the former call, that
// is, the former behaviour. The scope itself is a new file,
// 00.TensorCore/Layers/FrozenLinearTransposeScope.cs; it is opened by the owner
// of the series Trainer.TrainSupervisedNextTokenSteps through
// LlmModel.ExecuteWithFrozenBaseTransposes.
//
// Why the scope is not enough without bans, and what determines freezing.
// The sign of freezing in this code is the RequiresGrad removed from the parameter's value:
// a parameter is born trainable (Parameter.cs), and it is made frozen by
// applying an overlay (LoraApplicator.FreezeBaseParameters). But this sign
// forbids only the gradient: it does NOT forbid loading weights and does not forbid
// a raw write into the public array Tensor.Data. The check "the same reference to the tensor"
// cannot be a guard: Parameter.Value and Linear.Weight are available only for
// reading, so the layer's matrix object never changes. So the only honest way
// to forbid silent staleness is ownership for the duration of the series and
// a refusal to the standard writers, which is what is checked below.
//
// How the reuse is proved, and why this is honest. By two instruments
// at once. The first: to a repeated question the scope gives THE SAME object, and
// the same object can be obtained twice only by not building a second one; and in Linear.Forward the
// weightT value has exactly one source, so a non-empty answer of the scope means
// that there was no transposition on this pass. The second instrument closes
// the remaining gap "did the forward pass really read exactly this copy":
// a deliberately wrong number is written into the remembered copy, and the output of an ORDINARY
// caller follows this corruption, after which the corruption is removed and the output
// returns to the independent oracle. The oracle itself computes XWᵀ+b and GW
// with separate scalar arithmetic and calls neither Linear nor TensorOps,
// so a coincidence of two paths on one and the same error is ruled out.
//
// The budget of these checks. Tiny matrices in main memory and one model
// with a vocabulary of eight numbers. Not a single optimizer step, not a single training, not
// a single preference pair, not a single network access.
//
// What this coverage does NOT prove. It neither measures nor re-measures the cost:
// the allocations, the peak and the wall-clock training time (+9.18%) recorded in the card
// were accepted by the owner on 22 November 2026, are not gates and are not
// checked here at all. It does not prove a memory saving and does not promise a speed-up.
// It does not replace the training Fact assigned by the card about preserving the trained
// state on a prepared S0 and the comparison of two arms: that donor does not
// exist, and this slice did not create it.

using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class FrozenLinearTransposeTests
{
    // The rectangular data are fixed by the card, §5. Rectangularity matters:
    // on a square matrix, mixed-up axes would give the right shape and would pass.
    private const int Rows = 2;      // rows in the input
    private const int InFeatures = 3;  // numbers in one input row
    private const int OutFeatures = 2; // numbers in one output row

    private static readonly float[] InputValues = [-0.4f, 0.2f, 0.7f, 0.1f, -0.3f, 0.9f];
    private static readonly float[] WeightValues = [0.3f, -0.2f, 0.5f, -0.6f, 0.4f, 0.1f];
    private static readonly float[] BiasValues = [0.05f, -0.07f];
    private static readonly float[] UpstreamValues = [0.2f, -0.3f, 0.7f, 0.4f];

    [Fact]
    public void Scope_ReusesFrozenTransposeAndPreservesInputGradient()
    {
        var expectedOutput = OracleOutput(InputValues, WeightValues, BiasValues);
        var expectedInputGradient = OracleInputGradient(UpstreamValues, WeightValues);

        var layer = CreateLayerWithFixedValues();

        // The former path: the matrix is still trainable, there is no scope. Two passes, so that
        // the "before the change" numbers are recorded precisely as two independent passes.
        var freshFirst = ForwardOnce(layer, out var freshFirstInput);
        var freshSecond = ForwardOnce(layer, out var freshSecondInput);
        AssertClose(expectedOutput, freshFirst.Data);
        AssertClose(expectedOutput, freshSecond.Data);

        // The backward pass of each former graph: the gradient with respect to the input equals GW.
        freshFirst.Backward(new Tensor(UpstreamValues, freshFirst.Shape));
        freshSecond.Backward(new Tensor(UpstreamValues, freshSecond.Shape));
        AssertClose(expectedInputGradient, freshFirstInput.Grad!.Data);
        AssertClose(expectedInputGradient, freshSecondInput.Grad!.Data);

        // Freezing in exactly the way the product does it.
        FreezeLayer(layer);

        using (var scope = FrozenLinearTransposeScope.Open([layer]))
        {
            // The first question to the scope builds a copy, the second must give the same
            // object: so there was no second transposition.
            var firstAnswer = scope.TryGetFrozenTranspose(layer, CancellationToken.None);
            Assert.NotNull(firstAnswer);
            var secondAnswer = scope.TryGetFrozenTranspose(layer, CancellationToken.None);
            Assert.Same(firstAnswer, secondAnswer);

            // The copy is detached: there is neither a gradient nor a graph history in it.
            Assert.False(firstAnswer!.RequiresGrad);
            Assert.Null(firstAnswer.Grad);

            // Transposition by meaning: [out, in] became [in, out].
            Assert.Equal(new[] { InFeatures, OutFeatures }, firstAnswer.Shape.Dimensions);

            // Two passes of an ordinary caller inside the scope give the same numbers.
            var scopedFirst = ForwardOnce(layer, out var scopedFirstInput);
            var scopedSecond = ForwardOnce(layer, out var scopedSecondInput);
            AssertClose(expectedOutput, scopedFirst.Data);
            AssertClose(expectedOutput, scopedSecond.Data);

            // The second instrument: the forward pass reads exactly the remembered copy.
            // Corrupting one number in it changes the output of an ordinary caller.
            var poisonedPosition = 0;
            var honestValue = firstAnswer.Data[poisonedPosition];
            firstAnswer.Data[poisonedPosition] = honestValue + 1f;
            var poisoned = ForwardOnce(layer, out _);
            Assert.False(
                IsClose(expectedOutput[0], poisoned.Data[0]),
                "Прямой проход не прочитал запомненную копию: переиспользования нет.");
            firstAnswer.Data[poisonedPosition] = honestValue;

            // Both graphs inside the scope are still alive; the scope closes before their
            // backward passes, and the closing must not spoil their content.
            scope.Dispose();

            // The backward passes in reverse order, as the card requires in §7.4.
            scopedSecond.Backward(new Tensor(UpstreamValues, scopedSecond.Shape));
            scopedFirst.Backward(new Tensor(UpstreamValues, scopedFirst.Shape));
            AssertClose(expectedInputGradient, scopedSecondInput.Grad!.Data);
            AssertClose(expectedInputGradient, scopedFirstInput.Grad!.Data);

            // Closing the scope neither cleared nor returned to the pool the storage of the copy
            // that these backward passes read.
            AssertClose(TransposedWeightValues(), firstAnswer.Data);
        }

        // Outside the scope the layer transposes by itself again: there is no more answer.
        using var reopened = FrozenLinearTransposeScope.Open([]);
        Assert.Null(reopened.TryGetFrozenTranspose(layer, CancellationToken.None));
    }

    [Fact]
    public void TrainableWeightAndLoraUpdates_BypassFrozenCache()
    {
        // A trainable matrix is not admitted into the scope at all.
        var trainableLayer = CreateLayerWithFixedValues();
        using (var scope = FrozenLinearTransposeScope.Open([trainableLayer]))
        {
            Assert.Null(scope.TryGetFrozenTranspose(trainableLayer, CancellationToken.None));

            // An ordinary caller follows the new value of a trainable matrix.
            var before = ForwardOnce(trainableLayer, out _);
            AssertClose(OracleOutput(InputValues, WeightValues, BiasValues), before.Data);

            var changed = WeightValues.ToArray();
            changed[0] += 0.5f;
            trainableLayer.Weight.Value.Data[0] = changed[0];

            var after = ForwardOnce(trainableLayer, out _);
            AssertClose(OracleOutput(InputValues, changed, BiasValues), after.Data);
        }

        // The overlay matrices stay trainable with a frozen base: they go
        // by their own path and are not affected by this memory.
        var baseLayer = CreateLayerWithFixedValues();
        FreezeLayer(baseLayer);
        var adapter = new LoraLinear(
            baseLayer,
            new LoraConfig { Rank = 2, Alpha = 4f, Dropout = 0f });

        // The first overlay matrix is fixed with numbers so that the shift of the output is
        // certain and does not depend on the random initialisation.
        var loraA = adapter.AdapterParameters.Single(entry => entry.Suffix == "lora_a").Parameter;
        Array.Fill(loraA.Value.Data, 0f);
        for (var index = 0; index < InFeatures; index++)
            loraA.Value.Data[index] = 1f;

        using var adapterScope = FrozenLinearTransposeScope.Open([baseLayer]);
        var adapterInput = new Tensor(InputValues, new TensorShape(Rows, InFeatures));
        var adapterFirst = adapter.Forward(adapterInput, training: false);
        var firstCopy = adapterFirst.Data.ToArray();

        // A controlled write into a trainable overlay matrix between passes.
        // lora_b is born zero, so the output of the first pass equals the output
        // of the frozen base, and this non-zero number must shift it.
        var loraB = adapter.AdapterParameters.Single(entry => entry.Suffix == "lora_b").Parameter;
        loraB.Value.Data[0] = 0.25f;

        var adapterSecond = adapter.Forward(adapterInput, training: false);
        Assert.False(
            IsClose(firstCopy[0], adapterSecond.Data[0]),
            "Выход накладки не изменился: обучаемая матрица накладки застыла.");
    }

    [Fact]
    public void LoadAndUnfreeze_InvalidateOrRejectBeforeMutation()
    {
        var model = CreateTinyFrozenModel();
        var tokens = new Tensor([1f, 2f, 3f], new TensorShape(1, 3));

        // A snapshot of the base bytes and a full checkpoint, before the scope.
        var baseBitsBefore = CaptureBaseBits(model);
        using var checkpoint = new MemoryStream();
        model.SaveCheckpointToStream(checkpoint);
        checkpoint.Position = 0;

        var insideScopeLogits = model.ExecuteWithFrozenBaseTransposes(() =>
        {
            // The first pass inside the scope: the ordinary path of the model.
            var logits = model.Forward(tokens, training: true);

            // A repeated entry of the same thread: the re-entrancy of the lock does not
            // save it, the refusal comes before any write.
            var loadFromStream = Assert.Throws<InvalidOperationException>(
                () => model.LoadCheckpoint(checkpoint));
            Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ACTIVE", loadFromStream.Message);

            // The overload with a path refuses BEFORE the caller's file
            // is opened at all: a non-existent path does not give a file error.
            var loadFromPath = Assert.Throws<InvalidOperationException>(
                () => model.LoadCheckpoint("C:/Projects/llm_mvp_core/нет-такого-файла.bin"));
            Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ACTIVE", loadFromPath.Message);

            // Loading an overlay: both entries.
            using var adapterBytes = new MemoryStream(new byte[16]);
            var adapterFromStream = Assert.Throws<InvalidOperationException>(
                () => model.LoadAdapterCheckpoint(adapterBytes));
            Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ACTIVE", adapterFromStream.Message);
            var adapterFromPath = Assert.Throws<InvalidOperationException>(
                () => model.LoadAdapterCheckpoint("C:/Projects/llm_mvp_core/нет-накладки.bin"));
            Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ACTIVE", adapterFromPath.Message);

            // Attaching, rebinding and unfreezing an overlay come by one
            // lease: the refusal stands before it is issued.
            var mutation = Assert.Throws<InvalidOperationException>(
                () => model.ExecuteAdapterMutation(_ => 0));
            Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ACTIVE", mutation.Message);

            // A nested scope is refused too: there cannot be two owners.
            var nested = Assert.Throws<InvalidOperationException>(
                () => model.ExecuteWithFrozenBaseTransposes(() => 0));
            Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ALREADY_ACTIVE", nested.Message);

            return logits.Data.ToArray();
        });

        // Not a single refusal wrote anything.
        Assert.Equal(baseBitsBefore, CaptureBaseBits(model));

        // Unfreezing one matrix inside the scope must throw out its record.
        var unfrozen = CreateLayerWithFixedValues();
        FreezeLayer(unfrozen);
        using (var scope = FrozenLinearTransposeScope.Open([unfrozen]))
        {
            var remembered = scope.TryGetFrozenTranspose(unfrozen, CancellationToken.None);
            Assert.NotNull(remembered);

            // A deliberate corruption of what is remembered: after unfreezing it must not be
            // visible either in the scope's answer or in the output of an ordinary caller.
            remembered!.Data[0] += 1f;
            unfrozen.Weight.Value.RequiresGrad = true;

            Assert.Null(scope.TryGetFrozenTranspose(unfrozen, CancellationToken.None));
            var afterUnfreeze = ForwardOnce(unfrozen, out _);
            AssertClose(OracleOutput(InputValues, WeightValues, BiasValues), afterUnfreeze.Data);
        }

        // The base is changed only OUTSIDE the scope; a new scope starts with
        // an empty memory, and its numbers match the path without any memory.
        var changedModel = CreateTinyFrozenModel();

        // The walk by identity must find all eight base linear layers
        // of this topology: four attention projections, three network layers and the head.
        var frozenLinears = changedModel.RegisteredModulesByIdentity()
            .OfType<Linear>()
            .Where(candidate => !candidate.Weight.Value.RequiresGrad)
            .ToArray();
        Assert.Equal(8, frozenLinears.Length);
        Assert.Equal(8, frozenLinears.Distinct().Count());

        frozenLinears[0].Weight.Value.Data[0] += 0.37f;

        var uncachedLogits = changedModel.Forward(tokens, training: true).Data.ToArray();
        var freshScopeLogits = changedModel
            .ExecuteWithFrozenBaseTransposes(() => changedModel.Forward(tokens, training: true).Data.ToArray());
        AssertClose(uncachedLogits, freshScopeLogits);

        // And the former model, which nobody changed, stayed with its numbers.
        Assert.Equal(insideScopeLogits.Length, uncachedLogits.Length);
    }

    [Fact]
    public void DisposeCancellationAndSeparateModels_DoNotShareCache()
    {
        var layer = CreateLayerWithFixedValues();
        FreezeLayer(layer);

        var scope = FrozenLinearTransposeScope.Open([layer]);

        // A cancellation before the computation: no partial record remains.
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Assert.Throws<OperationCanceledException>(
            () => scope.TryGetFrozenTranspose(layer, cancelled.Token));

        // The next ordinary question builds a copy from scratch and gives correct numbers.
        var afterCancellation = scope.TryGetFrozenTranspose(layer, CancellationToken.None);
        Assert.NotNull(afterCancellation);
        AssertClose(TransposedWeightValues(), afterCancellation!.Data);

        // After closing, the scope does not answer, and the layer transposes by itself again.
        scope.Dispose();
        Assert.Null(scope.TryGetFrozenTranspose(layer, CancellationToken.None));
        AssertClose(
            OracleOutput(InputValues, WeightValues, BiasValues),
            ForwardOnce(layer, out _).Data);

        // Closing twice changes nothing.
        scope.Dispose();

        // The next independent scope does not inherit the former copy.
        using var nextScope = FrozenLinearTransposeScope.Open([layer]);
        var nextAnswer = nextScope.TryGetFrozenTranspose(layer, CancellationToken.None);
        Assert.NotNull(nextAnswer);
        Assert.NotSame(afterCancellation, nextAnswer);

        // Another instance of the layer does not get someone else's copy, even with equal numbers.
        var twinLayer = CreateLayerWithFixedValues();
        FreezeLayer(twinLayer);
        Assert.Null(nextScope.TryGetFrozenTranspose(twinLayer, CancellationToken.None));

        using var twinScope = FrozenLinearTransposeScope.Open([twinLayer]);
        var twinAnswer = twinScope.TryGetFrozenTranspose(twinLayer, CancellationToken.None);
        Assert.NotNull(twinAnswer);
        Assert.NotSame(nextAnswer, twinAnswer);
    }

    // The joint of two cards: the owner of a series of training steps routes EACH step into
    // the corresponding ready step inside ONE freezing scope.
    //
    // The cards: "The unchanging matrix of a linear layer is not transposed every
    // time" (work identifier FIX-LFT, card docs/plans/
    // replanning-possible-diffs/fixes-based-on-experiments/
    // 55-frozen-linear-transpose-cache.md, the audit addition of 22 November 2026) and
    // "an explicit answer target mask for the limited profile of training on ready
    // answers" (work identifier FIX-MS, card docs/plans/
    // replanning-possible-diffs/fixes-based-on-experiments/
    // 23-sft-response-mask.md, the item about passing the chosen target material).
    //
    // What is checked here, in human terms. One series of two small lessons
    // goes through the real owner of the series by a direct call. The first lesson is assigned
    // "answer only" and carries its own mask, the second is an ordinary one, "all targets". The check
    // must see in numbers: the scope is opened once per series; the second step
    // reads the transposition taken at the first step; the chosen mode reached
    // each step; the targets of the task take no part in the loss, while the answer target does;
    // the series under study has exactly two updates; a series without target material behaves
    // as before.
    //
    // How many updates this whole check sets, so that the number "two" is not read
    // as the total of the whole check. On a successful pass there are eight of them: the series under
    // study 2, two control single masked calls 1 each, a series in
    // the former mode 2 and two former single steps 2; the two refusal branches cost
    // zero. This is a count over the code of the check, not a measurement.
    //
    // How it is proved that there is ONE scope per series, not a separate one for each step. By a corruption
    // instrument triggered at an exactly chosen moment. The token list of the second lesson is its own
    // class which, at the very moment the series owner first reads the tokens of
    // the second lesson, corrupts one cell of a frozen matrix. This moment is already
    // inside the scope and already after the first update (which is checked by the number
    // of optimizer steps). If there is one scope per series, the second step reads
    // the remembered copy and does NOT see the corruption, that is, its number matches the number
    // of the uncorrupted base. If a scope were opened for each step, the copy
    // would be built anew already after the corruption, and the number of the second step would become different.
    // Both numbers are written out independently, and the check requires them to differ, otherwise
    // the instrument would distinguish nothing. This corruption is a diagnostic way of detecting
    // reuse inside the check itself, and it does NOT mean that the product
    // supports external changes of the base inside a frozen series: such
    // writes are not supported by the contract of the series owner at all.
    //
    // What this check does NOT prove. It measures neither memory nor time nor
    // benefit: the historical cost was accepted by the owner and is not a gate. It
    // does not check the composition of a session or continuous training: the consumer is not
    // switched to the series, that is a separate joint. It does not create a donor of a saved
    // trained start and does not repeat the historical comparison of two arms.
    [Fact]
    public void SeriesRoutesEachStepToItsReadyStepInsideOneFrozenScope()
    {
        var trainingConfig = SeriesTrainingConfig();

        // Two small fixed lessons. The first is assigned "answer only":
        // four tokens, that is, three shifted targets, of which the answer target is
        // the last one, and the first two are targets of the task. The second lesson is an ordinary one: three
        // tokens, two targets. The weights of the steps are different so that mixed-up values
        // of the steps would also give a wrong number.
        int[] responseLessonTokens = [1, 2, 3, 4];
        float[] responseMask = [0f, 0f, 1f];
        int[] plainLessonTokens = [5, 6, 7];
        const float ResponseWeight = 1f;
        const float PlainWeight = 0.5f;

        // ── Independent expectations of the first step from the model's initial numbers ──
        // Two identical instances must give one and the same bits: otherwise
        // the expectations below would be computed from the wrong logits.
        var reader = CreateTinyModelWithFrozenLinearMatrices();
        var readerControl = CreateTinyModelWithFrozenLinearMatrices();
        var initialLogits = reader.Forward(SeriesTokenTensor(responseLessonTokens), training: true);
        Assert.Equal(
            FloatBits(initialLogits.Data),
            FloatBits(readerControl
                .Forward(SeriesTokenTensor(responseLessonTokens), training: true).Data));

        // The negative log probabilities by rows, by one's own scalar
        // arithmetic in double precision, without calling the product loss.
        var rowLosses = RowNegativeLogProbabilities(
            initialLogits, responseLessonTokens, reader.Config.VocabSize);
        Assert.Equal(3, rowLosses.Length);
        var shiftedTargets = rowLosses.Length;

        // The divisor in all three expectations is one and the same: the number of shifted targets,
        // not the number of selected positions.
        var expectedResponseLoss =
            (float)(rowLosses[2] * ResponseWeight / shiftedTargets);
        var expectedAllTargetsLoss =
            (float)((rowLosses[0] + rowLosses[1] + rowLosses[2]) * ResponseWeight / shiftedTargets);
        var expectedPromptOnlyLoss =
            (float)((rowLosses[0] + rowLosses[1]) * ResponseWeight / shiftedTargets);

        // The three expectations must be different numbers, otherwise the comparison below would not
        // distinguish one mode from another and one mask from another.
        Assert.False(
            IsClose(expectedResponseLoss, expectedAllTargetsLoss),
            "Ожидания режима ответа и прежнего режима совпали: сверка ничего не различает.");
        Assert.False(
            IsClose(expectedResponseLoss, expectedPromptOnlyLoss),
            "Ожидания маски ответа и маски задания совпали: сверка не видит позиций.");

        // ── The series itself: the real owner, a direct call, two different modes ──
        var seriesModel = CreateTinyModelWithFrozenLinearMatrices();
        var seriesOptimizer = new AdamW(weightDecay: 0f);
        var seriesTrainer = new Trainer(trainingConfig);

        // The trainable remainder is not empty: otherwise a single step would refuse before the pass.
        Assert.True(
            seriesModel.Parameters().Count(parameter => parameter.Value.RequiresGrad) > 0,
            "В модели нет обучаемых чисел: серия не дошла бы до обновления.");

        // The frozen matrices of the linear layers of this topology: it is exactly these that
        // the scope remembers; there are eight of them, as in the walk check above.
        var frozenMatrices = FrozenLinearMatrices(seriesModel);
        Assert.Equal(8, frozenMatrices.Length);

        // The cell and the size of the corruption: a deliberately large number, so that the difference between
        // "read what was remembered" and "recomputed what was corrupted" is obvious.
        var poisonedMatrix = frozenMatrices[0].Weight.Value;
        var honestCellValue = poisonedMatrix.Data[PoisonedCell];
        var poisonedCellValue = honestCellValue + PoisonDelta;

        // The moment of the corruption is recorded by the number of optimizer steps taken inside the series.
        var optimizerStepsWhenPoisoned = -1;
        var responseLesson = new SeriesLessonTokens(responseLessonTokens);
        var plainLesson = new SeriesLessonTokens(
            plainLessonTokens,
            onFirstRead: () =>
            {
                // A snapshot of the number of updates exactly at the start of the second step.
                optimizerStepsWhenPoisoned = seriesOptimizer.CaptureState().Step;
                // Corrupting one cell of the frozen base inside the scope.
                poisonedMatrix.Data[PoisonedCell] = poisonedCellValue;
            });

        var losses = seriesTrainer.TrainSupervisedNextTokenSteps(
            seriesModel,
            seriesOptimizer,
            [
                new SupervisedTokenStep(responseLesson, ResponseWeight)
                {
                    TargetMode = SupervisedStepTargetMode.ResponseTargets,
                    ResponseTargetMask = responseMask,
                },
                new SupervisedTokenStep(plainLesson, PlainWeight),
            ]);

        // Two steps give two numbers and exactly two optimizer updates.
        Assert.Equal(2, losses.Length);
        Assert.Equal(2, seriesOptimizer.CaptureState().Step);

        // The corruption happened exactly between the steps: the first update had already happened, while
        // the second step had not computed yet.
        Assert.Equal(1, optimizerStepsWhenPoisoned);
        // And it really is written into the matrix, otherwise the instrument below is empty.
        Assert.Equal(poisonedCellValue, poisonedMatrix.Data[PoisonedCell]);
        // The tokens of both lessons were read by the steps themselves.
        Assert.True(responseLesson.Reads > 0, "Знаки первого урока никто не читал.");
        Assert.True(plainLesson.Reads > 0, "Знаки второго урока никто не читал.");

        // The first step went into the ready masked step with ITS OWN mask: its
        // number is the contribution of one answer target divided by the number of shifted targets.
        AssertSameNumber(expectedResponseLoss, losses[0], "первый шаг серии");
        // The targets of the task take no part in the loss: neither the number of the former mode nor the number
        // of the task mask is this number.
        Assert.False(
            IsClose(expectedAllTargetsLoss, losses[0]),
            $"Первый шаг дал {losses[0]:R} — это число прежнего режима: маска не дошла.");
        Assert.False(
            IsClose(expectedPromptOnlyLoss, losses[0]),
            $"Первый шаг дал {losses[0]:R} — это число маски задания: дошла не та маска.");

        // ── Independent expectations of the second step: two twin arms ──
        // Both go through the first step with the same ready masked step and arrive
        // at the same state as the series after the first step.
        var (staleTwin, staleTwinFirstLoss) = RunMaskedFirstStepOnTwin(
            trainingConfig, responseLessonTokens, responseMask, ResponseWeight);
        var (freshTwin, _) = RunMaskedFirstStepOnTwin(
            trainingConfig, responseLessonTokens, responseMask, ResponseWeight);

        // The value of the first loss matched with the same initial preparation,
        // computed inside the scope with reuse and outside it.
        // This comparison of the loss does not prove the equality of the whole state after the update.
        Assert.Equal(
            BitConverter.SingleToInt32Bits(losses[0]),
            BitConverter.SingleToInt32Bits(staleTwinFirstLoss));

        // In the "fresh reading" arm the same cell is corrupted by the same number.
        FrozenLinearMatrices(freshTwin)[0].Weight.Value.Data[PoisonedCell] = poisonedCellValue;

        var expectedStaleSecondLoss = FullTargetLoss(staleTwin, plainLessonTokens, PlainWeight);
        var expectedFreshSecondLoss = FullTargetLoss(freshTwin, plainLessonTokens, PlainWeight);

        // The corruption must change the number: otherwise the corruption instrument distinguishes nothing.
        Assert.False(
            IsClose(expectedStaleSecondLoss, expectedFreshSecondLoss),
            "Порча замороженной матрицы не изменила ожидание: прибор переиспользования пуст.");

        // The second step went into the former unmasked step and read the REMEMBERED
        // copy: its number matched the number of the uncorrupted base.
        AssertSameNumber(expectedStaleSecondLoss, losses[1], "второй шаг серии");
        Assert.False(
            IsClose(expectedFreshSecondLoss, losses[1]),
            $"Второй шаг дал {losses[1]:R} — это число испорченной основы: "
            + "транспонирование не переиспользовано, область открыта заново.");

        // ── The former default behaviour was not switched ──
        // The same series of the same two lessons, assembled by the former two-value
        // calls: both steps must go into the former unmasked step.
        var defaultSeriesModel = CreateTinyModelWithFrozenLinearMatrices();
        var defaultSeriesOptimizer = new AdamW(weightDecay: 0f);
        var defaultLosses = new Trainer(trainingConfig).TrainSupervisedNextTokenSteps(
            defaultSeriesModel,
            defaultSeriesOptimizer,
            [
                new SupervisedTokenStep(responseLessonTokens, ResponseWeight),
                new SupervisedTokenStep(plainLessonTokens, PlainWeight),
            ]);

        // The first step without material gives the number of the FORMER mode, not of the mask.
        Assert.Equal(2, defaultLosses.Length);
        Assert.Equal(2, defaultSeriesOptimizer.CaptureState().Step);
        AssertSameNumber(expectedAllTargetsLoss, defaultLosses[0], "первый шаг серии без материала");
        Assert.False(
            IsClose(expectedResponseLoss, defaultLosses[0]),
            "Серия без материала цели выучила только ответ: прежнее поведение переключилось.");

        // And the whole series without material matched two former single steps,
        // both by the numbers of the steps and by the bits of all the numbers of the model.
        var handRoutedModel = CreateTinyModelWithFrozenLinearMatrices();
        var handRoutedOptimizer = new AdamW(weightDecay: 0f);
        var handRoutedTrainer = new Trainer(trainingConfig);
        var handRoutedFirst = handRoutedTrainer.TrainSupervisedNextTokenStep(
            handRoutedModel, handRoutedOptimizer, responseLessonTokens, ResponseWeight);
        var handRoutedSecond = handRoutedTrainer.TrainSupervisedNextTokenStep(
            handRoutedModel, handRoutedOptimizer, plainLessonTokens, PlainWeight);
        AssertSameNumber(handRoutedFirst, defaultLosses[0], "прежний одиночный первый шаг");
        AssertSameNumber(handRoutedSecond, defaultLosses[1], "прежний одиночный второй шаг");
        Assert.Equal(ParameterBits(handRoutedModel), ParameterBits(defaultSeriesModel));

        // ── Invalid material: a refusal before the scope, zero updates ──
        // The second step is assigned "answer only" with a mask of nothing but zeros. The refusal
        // must cost zero updates even to the first, perfectly valid step.
        var refusedModel = CreateTinyModelWithFrozenLinearMatrices();
        var refusedOptimizer = new AdamW(weightDecay: 0f);
        var refusedBitsBefore = ParameterBits(refusedModel);
        Assert.Throws<ArgumentException>(
            () => new Trainer(trainingConfig).TrainSupervisedNextTokenSteps(
                refusedModel,
                refusedOptimizer,
                [
                    new SupervisedTokenStep(responseLessonTokens, ResponseWeight),
                    new SupervisedTokenStep(plainLessonTokens, PlainWeight)
                    {
                        TargetMode = SupervisedStepTargetMode.ResponseTargets,
                        ResponseTargetMask = [0f, 0f],
                    },
                ]));
        Assert.Equal(0, refusedOptimizer.CaptureState().Step);
        Assert.Equal(refusedBitsBefore, ParameterBits(refusedModel));

        // ── The scope is opened per series, and it has one owner ──
        // Inside an already opened scope of the same model the series is refused with the scope's own code,
        // and this refusal costs zero updates too.
        var ownedModel = CreateTinyModelWithFrozenLinearMatrices();
        var ownedOptimizer = new AdamW(weightDecay: 0f);
        var nested = Assert.Throws<InvalidOperationException>(
            () => ownedModel.ExecuteWithFrozenBaseTransposes(
                () => new Trainer(trainingConfig).TrainSupervisedNextTokenSteps(
                    ownedModel,
                    ownedOptimizer,
                    [new SupervisedTokenStep(responseLessonTokens, ResponseWeight)])));
        Assert.Equal("LLM_FROZEN_BASE_TRANSPOSES_ALREADY_ACTIVE", nested.Message);
        Assert.Equal(0, ownedOptimizer.CaptureState().Step);
    }

    // ----- harness -----

    // A layer with the fixed numbers of the card. The weights are written in before freezing and before
    // any scope is opened, that is, by ordinary preparation of the test data.
    private static Linear CreateLayerWithFixedValues()
    {
        var layer = new Linear(InFeatures, OutFeatures, useBias: true);
        Array.Copy(WeightValues, layer.Weight.Value.Data, WeightValues.Length);
        Array.Copy(BiasValues, layer.Bias!.Value.Data, BiasValues.Length);
        return layer;
    }

    // Freezing in exactly the way the product does it when applying
    // an overlay: by the removed gradient flag on the parameter's value.
    private static void FreezeLayer(Linear layer)
    {
        layer.Weight.Value.RequiresGrad = false;
        layer.Bias!.Value.RequiresGrad = false;
    }

    // One pass of an ordinary caller with its own independent input, so that
    // the accumulated gradient of the previous pass does not stand in for the next comparison.
    private static Tensor ForwardOnce(Linear layer, out Tensor input)
    {
        input = new Tensor(InputValues, new TensorShape(Rows, InFeatures), requiresGrad: true);
        return layer.Forward(input);
    }

    // The independent scalar oracle of the output: y[r,o] = sum over i of x[r,i]*w[o,i] + b[o].
    // Neither Linear nor TensorOps is called here.
    private static float[] OracleOutput(float[] x, float[] w, float[] bias)
    {
        var result = new float[Rows * OutFeatures];
        for (var row = 0; row < Rows; row++)
        for (var outIndex = 0; outIndex < OutFeatures; outIndex++)
        {
            var sum = 0d;
            for (var inIndex = 0; inIndex < InFeatures; inIndex++)
                sum += (double)x[row * InFeatures + inIndex] * w[outIndex * InFeatures + inIndex];
            result[row * OutFeatures + outIndex] = (float)(sum + bias[outIndex]);
        }

        return result;
    }

    // The independent scalar oracle of the gradient with respect to the input: gx[r,i] = sum over o of g[r,o]*w[o,i].
    private static float[] OracleInputGradient(float[] upstream, float[] w)
    {
        var result = new float[Rows * InFeatures];
        for (var row = 0; row < Rows; row++)
        for (var inIndex = 0; inIndex < InFeatures; inIndex++)
        {
            var sum = 0d;
            for (var outIndex = 0; outIndex < OutFeatures; outIndex++)
            {
                sum += (double)upstream[row * OutFeatures + outIndex]
                       * w[outIndex * InFeatures + inIndex];
            }

            result[row * InFeatures + inIndex] = (float)sum;
        }

        return result;
    }

    // The expected content of the transposed matrix, written out separately from
    // the product permutation operation.
    private static float[] TransposedWeightValues()
    {
        var result = new float[InFeatures * OutFeatures];
        for (var outIndex = 0; outIndex < OutFeatures; outIndex++)
        for (var inIndex = 0; inIndex < InFeatures; inIndex++)
            result[inIndex * OutFeatures + outIndex] = WeightValues[outIndex * InFeatures + inIndex];
        return result;
    }

    // The tolerance of the card, §5: absolute and relative together.
    private static bool IsClose(float expected, float actual)
        => MathF.Abs(expected - actual) <= 1e-6f + 1e-5f * MathF.Abs(expected);

    private static void AssertClose(float[] expected, float[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.True(
                IsClose(expected[index], actual[index]),
                $"Позиция {index}: ожидалось {expected[index]}, получено {actual[index]}.");
        }
    }

    // The smallest real model with a frozen base: exactly the ordinary
    // caller around which the product opens the scope.
    private static LlmModel CreateTinyFrozenModel()
    {
        var model = new LlmModel(
            new ModelConfig
            {
                VocabSize = 8,
                ContextLen = 4,
                HiddenDim = 4,
                NumLayers = 1,
                NumHeads = 2,
                NumKvHeads = 1,
                FfnHiddenDim = 8,
                RmsNormEps = 1e-5f,
                RopeTheta = 10_000f
            });

        var ordinal = 0;
        foreach (var parameter in model.BaseParameters)
        {
            for (var index = 0; index < parameter.Value.Data.Length; index++)
            {
                parameter.Value.Data[index] =
                    0.23f * MathF.Sin(0.41f * (index + 1) + 0.17f * ordinal)
                    + 0.11f * MathF.Cos(0.29f * (index + 2) - 0.13f * ordinal);
            }

            // The base is frozen by the same removal of the flag that the overlay does.
            parameter.Value.RequiresGrad = false;
            ordinal++;
        }

        return model;
    }

    // ----- harness of the joint of cards 55 and 23 -----

    // The cell and the size of the corruption of a frozen matrix. The size is deliberately large:
    // the difference between the remembered value that is read and the corrupted value that is recomputed must
    // be visible as a plain number, not at the level of the tolerance.
    private const int PoisonedCell = 0;
    private const float PoisonDelta = 0.75f;

    // The training settings of the series. The warm-up is zero, and the lowest and the highest
    // rates are equal, so both steps of the series take one and the same positive
    // rate, and the comparison of the numbers does not depend on the place of the step in the schedule.
    private static TrainingConfig SeriesTrainingConfig()
        => new()
        {
            BatchSize = 1,
            SeqLen = 4,
            WarmupSteps = 0,
            TotalSteps = 4,
            MaxLr = 0.001f,
            MinLr = 0.001f,
            GradClipNorm = 1f,
            GradAccumSteps = 1,
            WeightDecay = 0f,
        };

    // The same tiny model with the same numbers but with a real trainable
    // remainder: exactly the matrices of the linear layers are frozen, the ones that
    // the scope remembers, while the token embedding and the normalisation gains stay
    // trainable. Without a trainable remainder a single step would refuse with the words "no
    // trainable parameters", and the series would not reach a single update.
    private static LlmModel CreateTinyModelWithFrozenLinearMatrices()
    {
        var model = CreateTinyFrozenModel();
        var linearWeights = model.RegisteredModulesByIdentity()
            .OfType<Linear>()
            .Select(linear => linear.Weight.Value)
            .ToHashSet(ReferenceEqualityComparer.Instance);

        foreach (var parameter in model.BaseParameters)
        {
            // Everything that is not a matrix of a linear layer is trainable again.
            if (!linearWeights.Contains(parameter.Value))
                parameter.Value.RequiresGrad = true;
        }

        return model;
    }

    // The frozen matrices of the model's linear layers, found by the same walk by
    // identity with which the scope itself finds them.
    private static Linear[] FrozenLinearMatrices(LlmModel model)
        => model.RegisteredModulesByIdentity()
            .OfType<Linear>()
            .Where(linear => !linear.Weight.Value.RequiresGrad)
            .ToArray();

    // The input of one lesson exactly as the training step builds it: the tokens without
    // the last one, as one row.
    private static Tensor SeriesTokenTensor(int[] tokenIds)
        => new(
            tokenIds.Take(tokenIds.Length - 1).Select(id => (float)id).ToArray(),
            new TensorShape(1, tokenIds.Length - 1));

    // The bits of the numbers: a comparison that does not forgive a single changed cell.
    private static int[] FloatBits(float[] values)
        => values.Select(BitConverter.SingleToInt32Bits).ToArray();

    // The bits of all the numbers of the model, including the trainable remainder.
    private static int[] ParameterBits(LlmModel model)
        => model.Parameters()
            .SelectMany(parameter => parameter.Value.Data)
            .Select(BitConverter.SingleToInt32Bits)
            .ToArray();

    // An independent scalar oracle of the rows: the negative log probability
    // of the right token in each shifted target. Computed by its own code in double
    // precision, without calling the product loss; the stability is the same, subtraction of
    // the largest value of the row.
    private static double[] RowNegativeLogProbabilities(
        Tensor logits,
        int[] tokenIds,
        int vocabulary)
    {
        var rows = tokenIds.Length - 1;
        var result = new double[rows];
        for (var row = 0; row < rows; row++)
        {
            var maximum = double.NegativeInfinity;
            for (var column = 0; column < vocabulary; column++)
                maximum = Math.Max(maximum, logits.Data[row * vocabulary + column]);

            double denominator = 0;
            for (var column = 0; column < vocabulary; column++)
                denominator += Math.Exp(logits.Data[row * vocabulary + column] - maximum);

            // The log probability of the right token of this row is the shifted
            // target, that is, the next token of the lesson.
            var logProbability = logits.Data[row * vocabulary + tokenIds[row + 1]]
                - maximum
                - Math.Log(denominator);
            result[row] = -logProbability;
        }

        return result;
    }

    // The independent expectation of the former mode for one lesson on the current numbers
    // of the model: all the rows take part, the divisor is their number.
    private static float FullTargetLoss(LlmModel model, int[] tokenIds, float weight)
    {
        var logits = model.Forward(SeriesTokenTensor(tokenIds), training: true);
        var rowLosses = RowNegativeLogProbabilities(logits, tokenIds, model.Config.VocabSize);
        return (float)(rowLosses.Sum() * weight / rowLosses.Length);
    }

    // The twin arm: a separate instance with the same initial numbers goes through
    // the first lesson with the same ready masked step outside any scope.
    // The check compares the value of the first loss; the equality of the whole state
    // after the update does not follow from this single number.
    private static (LlmModel Model, float FirstLoss) RunMaskedFirstStepOnTwin(
        TrainingConfig trainingConfig,
        int[] lessonTokens,
        float[] mask,
        float weight)
    {
        var twin = CreateTinyModelWithFrozenLinearMatrices();
        var loss = new Trainer(trainingConfig).TrainSupervisedNextTokenStepMasked(
            twin, new AdamW(weightDecay: 0f), lessonTokens, weight, mask);
        return (twin, loss);
    }

    // Comparing one number with an independent expectation by the tolerance of the card.
    private static void AssertSameNumber(float expected, float actual, string what)
        => Assert.True(
            IsClose(expected, actual),
            $"{what}: ожидалось {expected:R}, получено {actual:R}, "
            + $"расхождение {MathF.Abs(expected - actual):R}.");

    // A token list of one lesson that can do exactly one action at
    // the moment when the series owner first reads precisely this lesson. It does no
    // arithmetic of its own and does not substitute the values: it gives the same tokens
    // and only counts the accesses. The series copies the list of STEPS, but the tokens themselves
    // remain the caller's reference: it is this that makes it possible to trigger the instrument inside
    // the scope, between the steps, without touching either the product or the scope.
    private sealed class SeriesLessonTokens : IReadOnlyList<int>
    {
        private readonly int[] _tokenIds;
        private readonly Action? _onFirstRead;
        private bool _fired;

        internal SeriesLessonTokens(int[] tokenIds, Action? onFirstRead = null)
        {
            // The tokens of the lesson stay the same numbers as those of an ordinary array.
            _tokenIds = tokenIds;
            // The action of the instrument; a lesson without an instrument simply has none.
            _onFirstRead = onFirstRead;
        }

        // How many times the lesson was asked for a token: zero means that the step did not
        // reach it at all.
        internal int Reads { get; private set; }

        // The token count is read both by the checks of the series and by the step itself; on this reading the instrument
        // deliberately does NOT trigger, otherwise it would trigger even before the scope.
        public int Count => _tokenIds.Length;

        public int this[int index]
        {
            get
            {
                // An access to a token is the first action of the step over this lesson.
                Reads++;
                if (!_fired)
                {
                    // The instrument is triggered once, at the start of the first reading.
                    _fired = true;
                    _onFirstRead?.Invoke();
                }

                return _tokenIds[index];
            }
        }

        // The enumeration gives the same tokens without any instrument.
        public IEnumerator<int> GetEnumerator()
            => ((IEnumerable<int>)_tokenIds).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
            => _tokenIds.GetEnumerator();
    }

    // The bytes of the whole base as one string, so that a refusal is compared by content.
    private static string CaptureBaseBits(LlmModel model)
        => string.Join(
            ";",
            model.BaseParameters.Select(
                parameter => string.Join(
                    ",",
                    parameter.Value.Data.Select(
                        value => BitConverter.SingleToInt32Bits(value).ToString()))));

    // ----- the second check of the joint of cards 55 and 23 -----

    // The five refusal branches of the target material at the series owner: each turns red
    // separately and is visible by the name of its case.
    //
    // The cards are the same as in the step routing check above: "The unchanging matrix
    // of a linear layer is not transposed every time" (work identifier
    // FIX-LFT, card docs/plans/replanning-possible-diffs/
    // fixes-based-on-experiments/55-frozen-linear-transpose-cache.md) and "an explicit
    // answer target mask for the limited profile of training on ready answers"
    // (work identifier FIX-MS, card docs/plans/
    // replanning-possible-diffs/fixes-based-on-experiments/
    // 23-sft-response-mask.md).
    //
    // What is checked here, in human terms. The series owner promises: a step with
    // invalid target material is rejected BEFORE the freezing scope is opened,
    // so it does not cost a single update even to those steps of the series that
    // stood before it. This invariant is declared in words in the series owner itself
    // ("there is no silent fallback to training all the targets with any invalid
    // material, including an unknown value of the mode"), and a declared invariant
    // must be held by a check sensitive to a breakage, not by words.
    //
    // Why exactly five cases. The check of the target material has six refusal branches.
    // The sixth, a mask of nothing but zeros, is already held by the step routing check
    // above, and here it is deliberately not repeated. The other five were not held
    // by any check before this work: switching off the protection against an unknown mode
    // value and weakening the comparison of the mask length turned nothing red.
    //
    // How each case is arranged. A series of TWO steps is fed in: the first is known to be
    // valid (the former mode "all targets", no mask, the tokens are in the model's vocabulary),
    // the second has the invalid target material of this case. The numbers are chosen so
    // that exactly one branch can trigger: with an unknown mode and with
    // contradictory material the mask itself is perfectly valid, a short mask has all its
    // values whole and contains a one, a non-integer mask contains a one too. So
    // no case is rejected by another branch instead of its own, and none
    // falls into the already covered branch of an entirely zero mask.
    //
    // What is asserted. First: a refusal of exactly the "invalid argument" type
    // (ArgumentException). The exactness of the type here is a part of the proof of the PLACE
    // of the refusal: the preliminary check of the series refuses with exactly this type, while
    // the ready masked step refuses the same mask violations NOT with it:
    // a missing mask with the type "argument not set" (ArgumentNullException), and
    // one of the wrong length, a non-integer one and an entirely zero one with the type "argument out of the allowed
    // range" (ArgumentOutOfRangeException). Neither of these two types is
    // an exact match with "invalid argument", although both are its
    // subclasses, and the check's instrument requires the EXACT type and does not accept
    // a subclass, so a refusal that occurred inside the scope will not pass this
    // check. Second: the number of optimizer steps after the refusal equals zero, that
    // is, the valid first step did not update either. Third: the bits of all the numbers of the model
    // equal those taken before the call.
    //
    // What this check does NOT prove. It measures neither benefit nor memory nor
    // time; it does not check the composition of a session or continuous training; it does not
    // create a donor of a saved trained start and does not repeat the historical
    // comparison of two arms.
    [Theory]
    [InlineData("неизвестное значение режима при годной маске", 7, new float[] { 0f, 0f, 1f })]
    [InlineData("прежний режим «все цели» при непустой маске", 0, new float[] { 0f, 0f, 1f })]
    [InlineData("режим «только ответ» без маски", 1, null)]
    [InlineData("режим «только ответ» с маской короче на одно значение", 1, new float[] { 0f, 1f })]
    [InlineData("режим «только ответ» с нецелым значением маски", 1, new float[] { 1f, 0f, 0.5f })]
    public void SeriesRefusesEveryBadTargetMaterialBeforeTheScope(
        string caseName,
        int badStepTargetMode,
        float[]? badStepMask)
    {
        // The harness is the same as in the step routing check above: the same training
        // settings, the same tiny model with a real trainable remainder, the
        // same optimizer step counter, the same taking of the bits of the model's numbers.
        var trainingConfig = SeriesTrainingConfig();
        var seriesModel = CreateTinyModelWithFrozenLinearMatrices();
        var seriesOptimizer = new AdamW(weightDecay: 0f);
        var seriesTrainer = new Trainer(trainingConfig);

        // The first lesson is known to be valid: three tokens, that is, two shifted targets.
        int[] goodLessonTokens = [5, 6, 7];
        // The second lesson is four tokens, that is, THREE shifted targets; it is with this
        // number that the mask lengths in the case rows above are compared.
        int[] badLessonTokens = [1, 2, 3, 4];

        // The first step is assembled by the former two-value call: it has no target material
        // at all, and this is exactly the former mode "all targets". If the refusal
        // came after the scope was opened, it is this step that would have had time to update.
        var goodStep = new SupervisedTokenStep(goodLessonTokens, 1f);

        // The second step carries the invalid target material of this case. The weights of the steps
        // are different so that mixed-up values of the steps would also give a wrong number.
        var badStep = new SupervisedTokenStep(badLessonTokens, 0.5f)
        {
            TargetMode = (SupervisedStepTargetMode)badStepTargetMode,
            ResponseTargetMask = badStepMask,
        };

        // The bits of all the numbers of the model before the call: a comparison that does not forgive
        // a single changed cell.
        var bitsBefore = ParameterBits(seriesModel);

        // The first assertion: a refusal of exactly the "invalid argument" type. The exact
        // match of the type proves that it was the preliminary check of the series that refused,
        // not the ready masked step inside the scope.
        var refusal = Assert.Throws<ArgumentException>(
            () => seriesTrainer.TrainSupervisedNextTokenSteps(
                seriesModel,
                seriesOptimizer,
                [goodStep, badStep]));

        // A human-readable caption of the red message: which case broke and
        // with what words the series owner refused.
        var what = $"случай «{caseName}»; отказ сказал «{refusal.Message}»";

        // The second assertion: zero optimizer steps, so the valid first
        // step of the series did not update either.
        var optimizerSteps = seriesOptimizer.CaptureState().Step;
        Assert.True(
            optimizerSteps == 0,
            $"{what}: ожидался ноль шагов оптимизатора, получено {optimizerSteps}.");

        // The third assertion: the bits of all the numbers of the model equal those taken before the call.
        Assert.True(
            ParameterBits(seriesModel).SequenceEqual(bitsBefore),
            $"{what}: биты чисел модели изменились, значит отказ что-то обновил.");
    }

    // ----- the third check of the joint of cards 55 and 23: a cancellation in mid-series -----

    // What is checked here, in human terms. The ordinary training loop of continuous
    // training asks about cancellation before each lesson and after each lesson.
    // The owner of a series of lessons promises the same two boundaries inside its single
    // freezing scope. The check requires seeing this as a number: if the cancellation
    // came during the first lesson, the series stops, and there remains EXACTLY ONE
    // optimizer update, not two.
    //
    // How the cancellation is arranged and why exactly this way. The cancellation is triggered by the instrument that
    // reads the tokens of the FIRST lesson, the same class with which the step routing check above
    // triggers the corruption. The moment of the first token reading is already inside the scope and still before
    // the update of this step, so the first lesson is computed to the end and gives
    // its single update, and it is the cancellation boundary that must stop the series.
    // A cancellation from the second lesson cannot be such a check: by that moment the second step
    // has already started and would have time to update, that is, there would be two updates.
    //
    // What this check does NOT prove. It does not distinguish which of the two
    // boundaries triggered: the check after the first lesson and the check before the second stand
    // in a row in the sequence, and there is nothing between them. It proves
    // the stopping of the series in the middle, not the place of both boundaries separately.
    // It measures neither benefit nor memory nor time; it does not check the composition
    // of a session or continuous training, because the consumer is not switched to the
    // series; it does not create a donor of a saved trained start.
    [Fact]
    public void SeriesStopsOnCancellationBetweenLessonsAfterOneUpdate()
    {
        // The harness is the same as in the two checks above: the same training settings, the
        // same tiny model with a real trainable remainder, the same optimizer step
        // counter.
        var trainingConfig = SeriesTrainingConfig();
        var seriesModel = CreateTinyModelWithFrozenLinearMatrices();
        var seriesOptimizer = new AdamW(weightDecay: 0f);
        var seriesTrainer = new Trainer(trainingConfig);

        // The cancellation source of this series; an unfilled token is never cancelled,
        // so the cancellation has to be triggered precisely by the instrument.
        using var cancellation = new CancellationTokenSource();

        // The first lesson: three tokens, that is, two shifted targets. Its instrument
        // cancels the series at the moment when the step itself first reads the tokens.
        var firstLesson = new SeriesLessonTokens([5, 6, 7], onFirstRead: cancellation.Cancel);
        // The second lesson: four tokens. It has no instrument: its job is to show
        // by a number that the series did not reach it.
        var secondLesson = new SeriesLessonTokens([1, 2, 3, 4]);

        // The first assertion: a refusal of exactly the type with which the cancellation check
        // refuses. The weights of the steps are different so that mixed-up steps would turn red too.
        var refusal = Assert.Throws<OperationCanceledException>(
            () => seriesTrainer.TrainSupervisedNextTokenSteps(
                seriesModel,
                seriesOptimizer,
                [
                    new SupervisedTokenStep(firstLesson, 1f),
                    new SupervisedTokenStep(secondLesson, 0.5f),
                ],
                cancellation.Token));

        // A human-readable caption of the red message: with what words the series refused.
        var what = $"отмена посреди серии; отказ сказал «{refusal.Message}»";

        // The instrument really triggered: otherwise there would have been no cancellation at all, and the refusal
        // above would have meant something else.
        Assert.True(cancellation.IsCancellationRequested, $"{what}: токен не отменён.");
        Assert.True(firstLesson.Reads > 0, $"{what}: знаки первого урока никто не читал.");

        // The second assertion, the main one: there is exactly ONE optimizer update.
        // The first lesson passed in full, the series did not start the second.
        var optimizerSteps = seriesOptimizer.CaptureState().Step;
        Assert.True(
            optimizerSteps == 1,
            $"{what}: ожидалось одно обновление оптимизатора, получено {optimizerSteps}.");

        // The third assertion: nobody read the tokens of the second lesson, which is direct
        // proof that the series did not reach the second lesson.
        Assert.True(
            secondLesson.Reads == 0,
            $"{what}: знаки второго урока прочитаны {secondLesson.Reads} раз, "
            + "значит серия продолжилась после отмены.");
    }

}
