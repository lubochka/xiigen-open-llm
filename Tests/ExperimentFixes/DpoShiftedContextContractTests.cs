// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

// What is checked here, in human terms.
//
// Preference training shows the model two versions of an answer to one prompt and leads it from
// the worse one to the better one. To score an answer the model reads the prompt together with the answer and predicts
// each next token: from the token with number i the token with number i + 1 is predicted.
//
// What was wrong. The model was fed the WHOLE string entirely, together with the very last token,
// although there is nothing left to predict from the last token: nothing comes after it. Because of this the whole
// string had to fit into the model window, and a lesson one token longer than the window was rejected
// entirely, even before the first pass. Between "prompt plus answer" and the model window exactly
// one position was lost, and a legitimate lesson did not receive a single weight update.
//
// What it became. With the assigned shifted input profile the model receives the string WITHOUT the last
// token, while the targets remain the tokens from the second to the last. Causal attention looks only
// backwards, so not a single needed prediction row changes because of this: the last token
// is needed only as a target, and a target it remains. What must now fit into the window is the string length
// minus one token, that is, a length of window plus one is allowed; a length of window plus two is still
// rejected with the same capacity refusal code.
//
// What was measured in the experiment (`experiments-v2/RP01-MICRO/SC01`, attempt 0001). For a string of length 65
// with a window of 64: updates 0 → 200. For the first training row, correct tokens 3 of 49 → 4 of 49,
// the final target loss value is lower. Full right answers 0 of 2 → 0 of 2.
//
// What these checks do NOT prove. They do not prove an improvement in the quality of answers: in the
// experiment itself not a single full answer was acquired, and for two rows the answer loss value and
// the rank of the right digit got worse. They do not prove a benefit in memory or time. This is a repair
// of the input capacity, not the learning of a task.
//
// The limits of these checks. The heavy check on real trained donor weights assigned by the card
// (200 updates, 824 forward and 404 backward passes) is NOT performed here and is not
// claimed: it requires a separate work order with the donor of the experiment. What is checked here is the contract of the
// input and the targets, the capacity boundary, the byte-for-byte invariance of the path without a profile and the identity of
// the reference answer memory and of a restored continuation.
//
// Sensitivity to a breakage. The decisive check must fail on the former logic: there a string
// of length window plus one was rejected before the first pass, and there were zero updates.
//
// Why there are four test cases but six subcases of the tensor contract. The card assigns ONE
// case named `ScTensorContracts`, and inside it six finite subcases; the launcher's
// selection by the traits "work FIX-SC and case Contract" must find EXACTLY ONE case,
// so splitting it into six separate ones is forbidden. The case itself keeps a list of the subcases passed and
// at the end compares it word for word with the six assigned names, so their number and composition are visible from
// the run, not taken on trust. The other three cases are the decisive assertion of the transfer, the byte-for-byte
// invariance of the path without a profile and the identity of the answer memory and of a restored continuation; the card
// does not limit them to the number six.
public sealed class DpoShiftedContextContractTests(ITestOutputHelper output) : IDisposable
{
    // The six subcases of the tensor contract assigned by the card, in the card's order.
    private static readonly string[] AssignedTensorSubcases =
    [
        "1. число оцениваемых строк: полный вход против сдвинутого",
        "2. последняя цель отличается от предпоследней",
        "3. сумма против среднего",
        "4. нулевая маска",
        "5. несовместимая форма",
        "6. прежний полный вход"
    ];

    // A tiny model of the engineering harness: no training claims are made on it.
    // The window is deliberately small: the repair being checked lives exactly at its boundary.
    private static readonly ModelConfig NarrowConfig = new()
    {
        VocabSize = 256,
        ContextLen = 8,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16
    };

    // A wide window for the checks that do not need the capacity boundary: they must not depend
    // on it, otherwise breaking one edit would turn several checks red at once.
    private static readonly ModelConfig WideConfig = new()
    {
        VocabSize = 256,
        ContextLen = 16,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16
    };

    // A separate step results directory for each run of this class; it leaves nothing
    // in the project tree.
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"dpo-shifted-context-{Guid.NewGuid():N}");

    public void Dispose()
    {
        // The results directory is deleted entirely: the check leaves no rubbish behind.
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    // ── The decisive check: shifted input, aligned targets and the window boundary ─

    [Fact]
    [Trait("PlanId", "FIX-SC")]
    [Trait("Case", "Transfer")]
    public void ShiftedProfile_FeedsPrefixScoresShiftedTargetsAndAcceptsOneBeyondTheWindow()
    {
        // A string exactly one token longer than the window: prompt 4 tokens, answer 5 tokens, window 8.
        // It is exactly this length that was formerly rejected entirely, without receiving a single update.
        var tokenizer = Tokenizer();
        var oneBeyondWindow = Pair(tokenizer, "abcd", "efghi", "efghj");
        var material = oneBeyondWindow.Batch.ExactMaterial!;
        Assert.Equal(NarrowConfig.ContextLen + 1, material.SequenceLength);

        // The arm without a profile: the former full input. The lesson is rejected by the window capacity, and
        // the refusal comes BEFORE the first pass of the model: the weights and the optimizer stay the same.
        var full = Fixture(NarrowConfig);
        var fullTrainer = Trainer(full, Path.Combine(_root, "full-refusal"),
            oneBeyondWindow.Batch, DpoExecutionProfile.FullSequenceInputVersion);
        var weightsBeforeRefusal = Bytes(full.Policy);
        var refusal = Assert.Throws<DpoMutationAdmissionException>(
            () => fullTrainer.StepVector([oneBeyondWindow], 1));
        Assert.Equal(DpoExactPairMaterial.CapacityErrorCode, refusal.ErrorCode);
        Assert.Equal(weightsBeforeRefusal, Bytes(full.Policy));
        Assert.Equal(0, fullTrainer.ExportOptimizerState().Step);
        Assert.False(File.Exists(Path.Combine(_root, "full-refusal", DpoTrainer.BuildMetricsFileName(1))));

        // The arm with the shifted profile: the same lesson, the same model, the same window.
        var shifted = Fixture(NarrowConfig);
        var shiftedTrainer = Trainer(shifted, Path.Combine(_root, "shifted-accept"),
            oneBeyondWindow.Batch, DpoExecutionProfile.ShiftedPrefixInputVersion);

        // The first assertion of the contract: the model received the PREFIX. There are exactly one
        // fewer prediction rows than tokens, so the last token was not fed to the model.
        var graph = PolicyGraph(shiftedTrainer, shifted.Policy, oneBeyondWindow.Batch, chosen: true);
        Assert.Equal(material.SequenceLength - 1, GraphForwardRowCount(graph));
        // FIX-NH: and now there are exactly as many prediction rows as answer targets:
        // the projection is computed only over the scored rows, and not a single target is lost.
        Assert.Equal(material.ChosenLength - material.PromptLength, GraphLogits(graph).Shape.Dimensions[1]);

        // The second assertion: the graph kept the FULL tokens and the full answer mask, that is,
        // the last target did not disappear together with the last input position.
        Assert.Equal(material.SequenceLength, GraphIds(graph).Shape.Dimensions[1]);
        Assert.Equal(material.SequenceLength, GraphMask(graph).Shape.Dimensions[1]);
        Assert.Equal(1f, GraphMask(graph).Data[material.SequenceLength - 1]);

        // The third assertion: the score is assembled as the input with number i against the target with number i + 1.
        // The independent reference computes this itself: it builds the prefix itself, runs the model itself and
        // itself takes, for each answer target, the prediction row one earlier.
        var prefixLogits = PrefixForward(shifted.Policy, oneBeyondWindow.Batch.ChosenIds);
        var responseTargets = Enumerable
            .Range(material.PromptLength, material.ChosenLength - material.PromptLength)
            .Select(position => (Row: position - 1, Token: (int)oneBeyondWindow.Batch.ChosenIds.Data[position]))
            .ToArray();
        var expected = IndependentSum(prefixLogits.Data, NarrowConfig.VocabSize, responseTargets);

        // The fourth assertion at the same time: the last target really takes part. The defective
        // behaviour, losing it, would give a reference without the last target, and the comparison requires that
        // the correct and the defective numbers diverge by orders of magnitude more than the comparison tolerance.
        var withoutLastTarget = IndependentSum(prefixLogits.Data, NarrowConfig.VocabSize,
            responseTargets[..^1]);
        AssertClose(expected, GraphLogProbability(graph), withoutLastTarget,
            "оценка выбранного ответа на сдвинутом входе против потери последней цели");

        // The fifth assertion: the step really took place. The weights changed, the optimizer made
        // one step, and the readings of the step are published.
        var weightsBefore = Bytes(shifted.Policy);
        var metrics = shiftedTrainer.StepVector([oneBeyondWindow], 1);
        Assert.Equal(1, metrics.Step);
        Assert.NotEqual(weightsBefore, Bytes(shifted.Policy));
        Assert.Equal(1, shiftedTrainer.ExportOptimizerState().Step);
        Assert.True(File.Exists(Path.Combine(_root, "shifted-accept", DpoTrainer.BuildMetricsFileName(1))));

        // The sixth assertion: the boundary did not drift further. A string of length window plus two is still
        // rejected, and with the same capacity refusal code.
        var twoBeyondWindow = Pair(tokenizer, "abcd", "efghij", "efghik");
        Assert.Equal(NarrowConfig.ContextLen + 2, twoBeyondWindow.Batch.ExactMaterial!.SequenceLength);
        var tooLong = Fixture(NarrowConfig);
        var tooLongTrainer = Trainer(tooLong, Path.Combine(_root, "shifted-too-long"),
            oneBeyondWindow.Batch, DpoExecutionProfile.ShiftedPrefixInputVersion);
        var weightsBeforeTooLong = Bytes(tooLong.Policy);
        var overflow = Assert.Throws<DpoMutationAdmissionException>(
            () => tooLongTrainer.StepVector([twoBeyondWindow], 1));
        Assert.Equal(DpoExactPairMaterial.CapacityErrorCode, overflow.ErrorCode);
        Assert.Equal(weightsBeforeTooLong, Bytes(tooLong.Policy));
        Assert.Equal(0, tooLongTrainer.ExportOptimizerState().Step);
    }

    // ── Byte-for-byte invariance of the path without a profile ─────────────────────

    [Fact]
    [Trait("PlanId", "FIX-SC")]
    [Trait("Case", "Transfer")]
    public void WithoutShiftedProfile_ArithmeticAndTrainedStateStayByteIdentical()
    {
        // The first half: the arithmetic of the score itself. The reference here is a VERBATIM reproduction
        // of the former loop before the edit: it takes the number of rows from the number of the model's rows, not from the
        // token length, and computes in the same order with the same floating-point operations. The match must
        // be byte for byte, not approximate.
        var ids = Ids([3, 1, 2, 0]);
        var mask = Mask([0f, 1f, 1f, 1f]);
        var logits = Logits(rows: 4, vocab: 4);
        Assert.Equal(OriginalLoopScore(logits, ids, mask, sumTargets: true),
            LegacyScore(logits, ids, mask, sum: true));
        Assert.Equal(OriginalLoopScore(logits, ids, mask, sumTargets: false),
            LegacyScore(logits, ids, mask, sum: false));

        // The second half: a whole training step. Two independent but identically built
        // starts; the trainer of the first is created by the former call form without the new setting, that of the second
        // with the former full input named explicitly. The trained state must match
        // byte for byte: the added setting with its default value changes nothing.
        var tokenizer = Tokenizer();
        var pair = Pair(tokenizer, "ab", "cde", "cdf");

        var legacyCall = Fixture(WideConfig);
        var legacyTrainer = LegacyShapeTrainer(legacyCall, Path.Combine(_root, "legacy-call"), pair.Batch);
        var legacyMetrics = legacyTrainer.StepVector([pair], 1);

        var namedCall = Fixture(WideConfig);
        var namedTrainer = Trainer(namedCall, Path.Combine(_root, "named-call"), pair.Batch,
            DpoExecutionProfile.FullSequenceInputVersion);
        var namedMetrics = namedTrainer.StepVector([pair], 1);

        Assert.Equal(Bytes(legacyCall.Policy), Bytes(namedCall.Policy));
        Assert.Equal(legacyTrainer.ExportOptimizerState().ToBytes(), namedTrainer.ExportOptimizerState().ToBytes());
        Assert.Equal(legacyMetrics.Loss, namedMetrics.Loss);
        Assert.Equal(legacyMetrics.RewardMargin, namedMetrics.RewardMargin);
        Assert.Equal(legacyMetrics.ChosenReward, namedMetrics.ChosenReward);
        Assert.Equal(legacyMetrics.RejectedReward, namedMetrics.RejectedReward);
        Assert.Equal(legacyMetrics.ObjectiveVersion, namedMetrics.ObjectiveVersion);

        // The execution identity of the former path is also the former one: a profile taken by the former
        // call form describes the full input.
        Assert.Equal(DpoExecutionProfile.FullSequenceInputVersion,
            DpoExecutionProfile.Capture(pair.Batch, Recipient(legacyCall).Bindings).InputVersion);
    }

    // ── Identity of the reference answer memory and of a restored continuation ─────

    [Fact]
    [Trait("PlanId", "FIX-SC")]
    [Trait("Case", "Transfer")]
    public void InputVersion_IsPartOfCacheKeyAndOfRestoredContinuationIdentity()
    {
        var tokenizer = Tokenizer();
        var pair = Pair(tokenizer, "ab", "cde", "cdf");

        // The reference answer memory distinguishes the input. Two keys differ ONLY in the input, and this
        // is enough for an answer taken on the full input not to be given out as an answer on the prefix.
        var onFullInput = CacheKey(pair.Batch, "reference-identity", DpoExecutionProfile.FullSequenceInputVersion);
        var onPrefix = CacheKey(pair.Batch, "reference-identity", DpoExecutionProfile.ShiftedPrefixInputVersion);
        Assert.False(onFullInput.Same(onPrefix));
        Assert.True(onFullInput.Same(
            CacheKey(pair.Batch, "reference-identity", DpoExecutionProfile.FullSequenceInputVersion)));

        var memory = new DpoReferenceScoreCache(2);
        memory.Store(onFullInput, -1.5f, -2.5f);
        Assert.False(memory.TryGet(onPrefix, out _, out _));
        Assert.True(memory.TryGet(onFullInput, out var chosen, out var rejected));
        Assert.Equal(-1.5f, chosen);
        Assert.Equal(-2.5f, rejected);

        // Under the shifted profile the memory works as usual: a second step on the same pair reads
        // the already taken reference answer and does not call the model again.
        var reuse = Fixture(WideConfig);
        var reuseTrainer = Trainer(reuse, Path.Combine(_root, "cache-reuse"), pair.Batch,
            DpoExecutionProfile.ShiftedPrefixInputVersion);
        reuseTrainer.StepVector([pair], 1);
        var afterFirst = reuseTrainer.ReferenceScoreCacheCounters;
        reuseTrainer.StepVector([pair], 2);
        var afterSecond = reuseTrainer.ReferenceScoreCacheCounters;
        Assert.Equal(0, afterFirst.Hits);
        Assert.Equal(1, afterFirst.Stores);
        Assert.Equal(1, afterSecond.Hits);
        Assert.Equal(1, afterSecond.Stores);

        // A restored continuation carries its own input version. A receipt of the former format
        // did not record the input version, so the restored profile describes the full input and
        // does not suit a shifted execution.
        var recipient = Recipient(reuse);
        var fullProfile = DpoExecutionProfile.Capture(pair.Batch, recipient.Bindings);
        var shiftedProfile = DpoExecutionProfile.Capture(pair.Batch, recipient.Bindings,
            DpoExecutionProfile.ShiftedPrefixInputVersion);
        var restoredFromOldReceipt = DpoExecutionProfile.FromVerifiedManifest(
            fullProfile.MaterialVersion, fullProfile.FramingVersion, fullProfile.ObjectiveVersion,
            fullProfile.AllowedParameterMap.ToArray());
        Assert.Equal(DpoExecutionProfile.FullSequenceInputVersion, restoredFromOldReceipt.InputVersion);
        Assert.True(restoredFromOldReceipt.Matches(fullProfile));
        Assert.False(restoredFromOldReceipt.Matches(shiftedProfile));

        // A continuation taken on the full input cannot become the start of a shifted execution.
        var proofOnFullInput = DpoContinuationProof.IssueVerified(
            fullProfile, reuseTrainer.ExportOptimizerState(), null, "shifted-context-contract", () => true);
        var mismatchedProof = Fixture(WideConfig);
        Assert.Equal(DpoExecutionProfile.MismatchErrorCode,
            Assert.Throws<DpoMutationAdmissionException>(() => Trainer(mismatchedProof,
                Path.Combine(_root, "mismatched-proof"), pair.Batch,
                DpoExecutionProfile.ShiftedPrefixInputVersion, proofOnFullInput)).ErrorCode);

        // And vice versa: a declared profile must not diverge from the input of the execution itself.
        var mismatchedProfile = Fixture(WideConfig);
        var mismatchedRecipient = Recipient(mismatchedProfile);
        Assert.Equal(DpoExecutionProfile.MismatchErrorCode,
            Assert.Throws<DpoMutationAdmissionException>(() => DpoTrainer.CreateForProjectLora(
                mismatchedProfile.Policy, mismatchedProfile.Reference,
                Path.Combine(_root, "mismatched-profile"),
                DpoMutationAdmissionCapability.Issue(new TestLease()), mismatchedRecipient,
                DpoExecutionProfile.Capture(pair.Batch, mismatchedRecipient.Bindings),
                null, null, null, null,
                DpoTrainer.DefaultReferenceScoreCacheCapacity,
                DpoExecutionProfile.ShiftedPrefixInputVersion)).ErrorCode);

        // An invented input name does not become an execution.
        Assert.Equal(DpoExecutionProfile.MismatchErrorCode,
            Assert.Throws<DpoMutationAdmissionException>(() => DpoExecutionProfile.FromVerifiedManifest(
                fullProfile.MaterialVersion, fullProfile.FramingVersion, fullProfile.ObjectiveVersion,
                fullProfile.AllowedParameterMap.ToArray(), "invented-input-v9")).ErrorCode);
    }

    // ── The tensor contract: six finite subcases without a single model call ───────

    [Fact]
    [Trait("PlanId", "FIX-SC")]
    [Trait("Case", "Contract")]
    public void ScTensorContracts()
    {
        // Artificial tokens, an answer mask and predictions: the model is not called here even once.
        var ids = Ids([3, 1, 2, 0]);
        var responseMask = Mask([0f, 0f, 1f, 1f]);
        var fullRows = Logits(rows: 4, vocab: 4);
        var prefixRows = Logits(rows: 3, vocab: 4);

        // The list of subcases passed: at the end it is compared with the six assigned names,
        // so their number and composition are visible from the run, not taken on trust.
        var passed = new List<string>();

        // Subcase 1, the overall count of scored rows. There are always as many as the token length minus one, both with
        // the full input and with the shifted one; only the number of rows given by the model differs.
        Assert.Equal(3, RowCount(fullRows, ids, responseMask, shiftedInput: false));
        Assert.Equal(3, RowCount(prefixRows, ids, responseMask, shiftedInput: true));
        passed.Add(AssignedTensorSubcases[0]);

        // Subcase 2, the last target is alive with an input one token shorter. Removing ONLY
        // the last target must change the score, and the difference equals the contribution of this target.
        var lastDropped = Mask([0f, 0f, 1f, 0f]);
        var withLast = ShiftedScore(prefixRows, ids, responseMask, sum: true);
        var withoutLast = ShiftedScore(prefixRows, ids, lastDropped, sum: true);
        Assert.NotEqual(withLast, withoutLast);
        // The defective behaviour, losing the last target, would give a difference of EXACTLY zero, so
        // the value to be distinguished here equals the contribution of the last target itself. The comparison itself requires
        // it to be orders of magnitude larger than the tolerance, and writes both numbers to the run log.
        AssertClose(RowLogProbability(prefixRows, row: 2, vocab: 4, token: (int)ids.Data[3]),
            withLast - withoutLast, 0f, "вклад последней цели ответа против её потери");

        // And the backward pass reaches the same last row: with the former loop boundary
        // row number two would receive no gradient at all.
        var backwardRows = Logits(rows: 3, vocab: 4);
        ShiftedBackward(backwardRows, ids, responseMask, withLast, sum: true, upstream: 1f);
        Assert.NotNull(backwardRows.Grad);
        Assert.Contains(backwardRows.Grad!.Data[(2 * 4)..(3 * 4)], value => value != 0f);
        passed.Add(AssignedTensorSubcases[1]);

        // Subcase 3, the sum against the mean. There are exactly two targets, so the mean equals half of
        // the sum; both branches read one and the same rows. The defective behaviour, not dividing by
        // the number of targets, would give the sum itself, so the value to be distinguished equals half of the sum.
        var meanOfTwo = ShiftedScore(prefixRows, ids, responseMask, sum: false);
        AssertClose(withLast / 2f, meanOfTwo, withLast,
            "среднее по двум целям против неразделённой суммы");
        passed.Add(AssignedTensorSubcases[2]);

        // Subcase 4, a zero mask. There is nothing to score: both branches give zero, and the backward pass
        // leaves the gradient zero and does not go further along the graph.
        var emptyMask = Mask([0f, 0f, 0f, 0f]);
        Assert.Equal(0f, ShiftedScore(prefixRows, ids, emptyMask, sum: true));
        Assert.Equal(0f, ShiftedScore(prefixRows, ids, emptyMask, sum: false));
        var untouched = Logits(rows: 3, vocab: 4);
        ShiftedBackward(untouched, ids, emptyMask, 0f, sum: true, upstream: 1f);
        Assert.All(untouched.Grad!.Data, value => Assert.Equal(0f, value));
        passed.Add(AssignedTensorSubcases[3]);

        // Subcase 5, an incompatible shape. A full input where a shifted one is assigned, and
        // vice versa, and a mask of another length: all this stops the computation with a named refusal code.
        Assert.Contains(DpoTrainer.TargetRowCountErrorCode,
            Assert.Throws<ArgumentException>(() => RowCount(fullRows, ids, responseMask, shiftedInput: true)).Message);
        Assert.Contains(DpoTrainer.TargetRowCountErrorCode,
            Assert.Throws<ArgumentException>(() => RowCount(prefixRows, ids, responseMask, shiftedInput: false)).Message);
        Assert.Contains(DpoTrainer.TargetRowCountErrorCode,
            Assert.Throws<ArgumentException>(() => RowCount(fullRows, ids, Mask([0f, 1f, 1f]), shiftedInput: false)).Message);
        passed.Add(AssignedTensorSubcases[4]);

        // Subcase 6, the former full input is preserved. The score on the full input matches
        // BYTE FOR BYTE a verbatim reproduction of the former loop, both in the sum and in the mean.
        // There is no tolerance here at all: the floating-point numbers themselves are compared, bit for bit.
        var legacyMask = Mask([0f, 1f, 1f, 1f]);
        Assert.Equal(OriginalLoopScore(fullRows, ids, legacyMask, sumTargets: true),
            LegacyScore(fullRows, ids, legacyMask, sum: true));
        Assert.Equal(OriginalLoopScore(fullRows, ids, legacyMask, sumTargets: false),
            LegacyScore(fullRows, ids, legacyMask, sum: false));
        passed.Add(AssignedTensorSubcases[5]);

        // The card assigned six subcases, and exactly those were passed: the composition and the order
        // are compared word for word, so there cannot be "four test cases" for the tensor
        // contract: there is one case, with six subcases in it.
        Assert.Equal(AssignedTensorSubcases, passed);
        output.WriteLine($"Подслучаев договора тензоров пройдено {passed.Count} из " +
            $"{AssignedTensorSubcases.Length}: {string.Join("; ", passed)}");
    }

    // ── Independent references ─────────────────────────────────────────────────────

    // IndependentSum computes the sum of the log probabilities of the named targets itself, in double
    // precision and without calling the product formulas.
    private static float IndependentSum(float[] logits, int vocab, (int Row, int Token)[] targets)
    {
        double sum = 0;
        foreach (var (row, token) in targets)
        {
            var window = logits.Skip(row * vocab).Take(vocab).ToArray();
            var maximum = window.Max();
            var denominator = window.Sum(value => Math.Exp(value - maximum));
            sum += logits[row * vocab + token] - maximum - Math.Log(denominator);
        }
        return (float)sum;
    }

    // RowLogProbability is the log probability of one named token in one row.
    private static float RowLogProbability(Tensor logits, int row, int vocab, int token)
        => IndependentSum(logits.Data, vocab, [(row, token)]);

    // The tolerance of the comparison with the independent reference: one hundred-thousandth. It covers ONLY the difference
    // between the single precision of the product and the double precision of the reference, and nothing more.
    private const float IndependentOracleTolerance = 1e-5f;

    // By how many times the value to be distinguished must exceed the tolerance, so that the tolerance cannot
    // be accused of hiding a defect. A thousand is three orders of headroom.
    private const float RequiredSeparationFactor = 1000f;

    // AssertClose does two things at once, and the second is more important than the first.
    //
    // The first: compares the product number with the independent reference within the tolerance.
    //
    // The second: PROVES that the tolerance itself does not hide the defect being checked. For this the caller
    // must name `defectiveAlternative`, the number that would come out with the defective
    // behaviour. The check requires that the correct and the defective numbers diverge at least a thousand
    // times more than the tolerance. If the difference between the correct and the defective behaviour were comparable
    // with the tolerance, the check would fail BY ITSELF and demand that another value be compared, not that
    // the expectation be weakened. Both values are written to the run log, so the headroom is visible in numbers.
    private void AssertClose(float expected, float actual, float defectiveAlternative, string what)
    {
        var separation = MathF.Abs(expected - defectiveAlternative);
        var factor = separation / IndependentOracleTolerance;
        output.WriteLine(
            $"{what}: эталон {expected:R}; продукт {actual:R}; расхождение {MathF.Abs(expected - actual):R}; " +
            $"дефектное значение {defectiveAlternative:R}; различаемая величина {separation:R}; " +
            $"запас против допуска {IndependentOracleTolerance:R} — {factor:R} раз.");
        Assert.True(separation >= RequiredSeparationFactor * IndependentOracleTolerance,
            $"{what}: допуск {IndependentOracleTolerance:R} сопоставим с различаемой величиной {separation:R}; " +
            "сравнивать надо другую величину, а не ослаблять ожидание");
        Assert.True(MathF.Abs(expected - actual) <= IndependentOracleTolerance,
            $"{what}: ожидалось {expected:R}, получено {actual:R}, допуск {IndependentOracleTolerance:R}, " +
            $"различаемая величина {separation:R}");
    }

    // OriginalLoopScore is a VERBATIM reproduction of the scoring loop before this edit: the number of rows
    // is taken from the number of the model's rows, the order of the floating-point operations and the operations themselves are the same.
    // It is the reference of byte-for-byte invariance of the path without a profile, not a copy of the new formula.
    private static float OriginalLoopScore(Tensor logits, Tensor ids, Tensor mask, bool sumTargets)
    {
        int t = logits.Shape.Dimensions[1];
        int v = logits.Shape.Dimensions[2];
        float sum = 0f;
        float cnt = 0f;
        for (int i = 0; i < t - 1; i++)
        {
            float maskVal = mask.Data[i + 1];
            if (maskVal == 0f) continue;
            int targetId = (int)ids.Data[i + 1];
            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal)
                    maxVal = logits.Data[i * v + j];
            float logSumExp = 0f;
            for (int j = 0; j < v; j++)
                logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
            logSumExp = MathF.Log(logSumExp);
            float logP = logits.Data[i * v + targetId] - maxVal - logSumExp;
            sum += logP * maskVal;
            cnt += maskVal;
        }
        return sumTargets ? sum : cnt > 0f ? sum / cnt : 0f;
    }

    // PrefixForward itself builds the prefix without the last token and itself runs it through the model:
    // the product input path is not used here.
    private static Tensor PrefixForward(LlmModel model, Tensor ids)
    {
        var length = ids.Shape.Dimensions[1] - 1;
        var prefix = new float[length];
        Array.Copy(ids.Data, prefix, length);
        return model.Forward(new Tensor(prefix, new TensorShape(1, length)), training: false);
    }

    // ── Narrow reflection access to the real product helpers ───────────────────────
    // No formulas are brought into the test: the product helpers themselves are taken, so
    // a change of the product shifts the number being checked.

    private static readonly MethodInfo ProductTargetRowCount =
        typeof(DpoTrainer).GetMethod("TargetRowCount", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SHIFTED_CONTEXT_TARGET_ROW_COUNT_MISSING");

    private static readonly MethodInfo ProductScoreTargetLogProbs =
        typeof(DpoTrainer).GetMethod("ScoreTargetLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SHIFTED_CONTEXT_SCORE_MISSING");

    private static readonly MethodInfo ProductLegacyComputeTargetLogProbs =
        typeof(DpoTrainer).GetMethod("ComputeTargetLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SHIFTED_CONTEXT_LEGACY_SCORE_MISSING");

    private static readonly MethodInfo ProductBackwardLogProbs =
        typeof(DpoTrainer).GetMethod("BackwardLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SHIFTED_CONTEXT_BACKWARD_MISSING");

    private static readonly MethodInfo ProductForwardPolicyBatchLogProbs =
        typeof(DpoTrainer).GetMethod("ForwardPolicyBatchLogProbs", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException("DPO_SHIFTED_CONTEXT_FORWARD_MISSING");

    private static readonly Type GraphType =
        typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)
        ?? throw new MissingMethodException("DPO_SHIFTED_CONTEXT_GRAPH_MISSING");

    private static int RowCount(Tensor logits, Tensor ids, Tensor mask, bool shiftedInput)
        => Unwrap<int>(() => ProductTargetRowCount.Invoke(null, [logits, ids, mask, shiftedInput]));

    private static float ShiftedScore(Tensor logits, Tensor ids, Tensor mask, bool sum)
        => Unwrap<float>(() => ProductScoreTargetLogProbs.Invoke(null, [logits, ids, mask, sum, true]));

    private static float LegacyScore(Tensor logits, Tensor ids, Tensor mask, bool sum)
        => Unwrap<float>(() => ProductLegacyComputeTargetLogProbs.Invoke(null, [logits, ids, mask, sum]));

    private static void ShiftedBackward(Tensor logits, Tensor ids, Tensor mask, float score, bool sum, float upstream)
    {
        // The graph is assembled from the former five positional values, while the input version is set
        // by a separate field: this is exactly how the product forward pass assembles it too.
        var graph = Activator.CreateInstance(GraphType, [logits, ids, mask, score, sum])!;
        GraphType.GetProperty("ShiftedInput", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(graph, true);
        Unwrap<object?>(() => ProductBackwardLogProbs.Invoke(null, [graph, upstream]));
    }

    private static object PolicyGraph(DpoTrainer trainer, LlmModel model, DpoBatch batch, bool chosen)
        => Unwrap<object>(() => ProductForwardPolicyBatchLogProbs.Invoke(trainer, [model, batch, chosen]))!;

    private static Tensor GraphLogits(object graph) => (Tensor)GraphType.GetProperty("Logits")!.GetValue(graph)!;
    private static Tensor GraphIds(object graph) => (Tensor)GraphType.GetProperty("Ids")!.GetValue(graph)!;
    private static Tensor GraphMask(object graph) => (Tensor)GraphType.GetProperty("Mask")!.GetValue(graph)!;

    // FIX-NH: how many input positions the model actually received. Formerly this number
    // was read as the number of prediction rows, because the model returned exactly
    // one row per input position. After the FIX-NH transfer the output projection computes
    // only the scored rows, so the number of prediction rows no longer equals
    // the input length. The graph records the width of the very token tensor that the product
    // fed to the model: this is a measurement of the real input, not a repeat of the rule. If the product
    // fed the common padded string instead of the side's own length, the number would change.
    private static int GraphForwardRowCount(object graph)
        => (int)GraphType.GetProperty("ForwardRowCount", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(graph)!;
    private static float GraphLogProbability(object graph)
        => (float)GraphType.GetProperty("LogProbability")!.GetValue(graph)!;

    // Reflection wraps the real error of the product; we unwrap it so that the check
    // sees precisely the product refusal, not the reflection wrapper.
    private static T Unwrap<T>(Func<object?> call)
    {
        try { return (T)call()!; }
        catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
        {
            throw wrapped.InnerException;
        }
    }

    // ── Harness ────────────────────────────────────────────────────────────────────

    // Ids and Mask assemble artificial tokens and an answer mask of the shape one row by length.
    private static Tensor Ids(float[] values) => new(values, new TensorShape(1, values.Length));
    private static Tensor Mask(float[] values) => new(values, new TensorShape(1, values.Length));

    // Logits assembles deterministic predictions: two calls give the same numbers.
    private static Tensor Logits(int rows, int vocab)
    {
        var data = new float[rows * vocab];
        for (var i = 0; i < data.Length; i++) data[i] = -0.2f + 0.007f * i;
        return new Tensor(data, new TensorShape(1, rows, vocab));
    }

    // CacheKey assembles a key of the reference answer memory from exactly the same fields as
    // the product trainer does.
    private static DpoReferenceScoreCache.Key CacheKey(DpoBatch batch, string referenceIdentity, string inputVersion)
        => new(batch.ExactMaterial!.DigestSha256, batch.ExactMaterial.TokenizerSha256,
            batch.ExactMaterial.TokenizerVocabSize, batch.MaterialVersion,
            DpoExactPairMaterial.FramingVersion, DpoExactPairMaterial.ObjectiveVersion,
            referenceIdentity, inputVersion);

    // Pair assembles one admitted training pair with the product preparer of exact pairs.
    private static DpoVectorBatch Pair(BpeTokenizer tokenizer, string prompt, string chosen, string rejected)
        => new(
            DpoExactPairMaterial.CreateBatch(tokenizer, prompt, chosen, rejected,
                DpoTrainerPairCustoms.CreateAdmitted(prompt, chosen, rejected,
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    "shifted-context-contract").Admission),
            [1f, 0f],
            1f);

    // Tokenizer builds a tiny byte-level vocabulary of the engineering harness: one written character gives
    // exactly one vocabulary token, so the string lengths in the check are visible right in the text.
    private static BpeTokenizer Tokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return tokenizer;
    }

    // PlainModel builds a model with deterministic initial values: two starts
    // built this way are identical byte for byte.
    private static LlmModel PlainModel(ModelConfig config)
    {
        var model = new LlmModel(config);
        var random = new Random(73);
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;

        return model;
    }

    // ModelFixture is one independent start: the trained model, the frozen reference, the vocabulary,
    // the adapter settings, the source of randomness and the adapters themselves.
    private sealed record ModelFixture(
        ModelConfig Config,
        LlmModel Policy,
        LlmModel Reference,
        BpeTokenizer Tokenizer,
        LoraConfig Lora,
        LoraPairRandomSeedAuthority Seeds,
        IReadOnlyList<LoraLinear> Adapters);

    // Fixture builds such an independent start.
    private static ModelFixture Fixture(ModelConfig config)
    {
        var policy = PlainModel(config);
        var reference = PlainModel(config);
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy, reference, lora,
            seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain,
            seeds.ReferenceDropoutStreamDomain);
        // The reference is frozen: its parameters receive no gradient at any step.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        return new(config, policy, reference, Tokenizer(), lora, seeds, applied.FirstModelAdapters);
    }

    // Recipient is the real installed adapters of this start and their bindings.
    private static DpoProjectLoraRecipient Recipient(ModelFixture fixture)
        => DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);

    // Trainer assembles a product trainer with a NAMED input version. The profile is taken from
    // the same pair on which the step will train, so that the profile describes the real material.
    private static DpoTrainer Trainer(ModelFixture fixture, string path, DpoBatch profileBatch,
        string inputVersion, DpoContinuationProof? proof = null)
    {
        var recipient = Recipient(fixture);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(fixture.Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        return DpoTrainer.CreateForProjectLora(
            fixture.Policy,
            fixture.Reference,
            path,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient,
            DpoExecutionProfile.Capture(profileBatch, recipient.Bindings, inputVersion),
            proof,
            null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            DpoTrainer.DefaultReferenceScoreCacheCapacity,
            inputVersion);
    }

    // LegacyShapeTrainer assembles a trainer by the FORMER call form: with neither an input version nor an answer
    // memory capacity. It is exactly this call that must stay the same byte for byte.
    private static DpoTrainer LegacyShapeTrainer(ModelFixture fixture, string path, DpoBatch profileBatch)
    {
        var recipient = Recipient(fixture);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(fixture.Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        return DpoTrainer.CreateForProjectLora(
            fixture.Policy,
            fixture.Reference,
            path,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient,
            DpoExecutionProfile.Capture(profileBatch, recipient.Bindings),
            null,
            null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)));
    }

    // Bytes takes a full snapshot of the model's state: it is by this snapshot that the arms are compared.
    private static byte[] Bytes(LlmModel model)
    {
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        return stream.ToArray();
    }

    // TestLease issues a permit to change the weights for the engineering harness.
    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();
        public void Dispose() { }
    }
}
