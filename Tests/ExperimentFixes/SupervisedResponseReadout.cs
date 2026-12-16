// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using ContinuousLearning;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;

/// <summary>
/// The reader of an answer from a saved state. It receives the format of the training
/// sequence from the only owner of the format in the product
/// (SupervisedTextSequence) and so can no longer diverge from the training in the
/// separator. The old diagnostic reading "end to end, without a separator" is preserved
/// as a separate named profile: it is needed as a control
/// of the representation and does not govern the stopping of the training.
/// </summary>
internal static class SupervisedResponseReadout
{
    /// <summary>The supervised training profile: the same as the training writer has.</summary>
    internal const string SupervisedJointLfProfile =
        SupervisedTextSequence.ProfileVersion;

    /// <summary>
    /// The profile of the diagnostic control: the prompt and the answer are encoded separately and
    /// joined end to end, as in the material of the direct preference comparison.
    /// </summary>
    internal const string DiagnosticNoSeparatorProfile =
        "dpo-segmented-no-separator";

    /// <summary>The averaging of the answer's evaluation; it is recorded next to the numbers.</summary>
    internal const string ResponseScoreAggregation =
        "mean_response_log_probability";

    /// <summary>The refusal when an unknown reading profile is named.</summary>
    internal const string UnknownProfileErrorCode =
        "SUPERVISED_READOUT_PROFILE_UNKNOWN";

    /// <summary>The refusal when the actual training tokens did not match the format.</summary>
    internal const string ActualIdsMismatchErrorCode =
        "SUPERVISED_READOUT_ACTUAL_IDS_MISMATCH";

    /// <summary>The refusal when the model's output is not of the shape the reading expects.</summary>
    internal const string LogitsShapeErrorCode =
        "SUPERVISED_READOUT_LOGITS_SHAPE_INVALID";

    /// <summary>
    /// Prepares the material of the reading: the tokens of the training row themselves, the boundary of the answer,
    /// the shifted inputs and targets of the native trainer and the numbers of the answer targets. Not a single
    /// call of the model is made here.
    /// </summary>
    /// <param name="tokenizer">The same vocabulary with which the row was trained.</param>
    /// <param name="prompt">The text of the prompt.</param>
    /// <param name="response">The text of the right answer.</param>
    /// <param name="profileVersion">The name of the joining profile.</param>
    /// <param name="actualTrainingIds">
    /// The tokens actually passed to the training, if they are known: the reading must
    /// match them token for token, otherwise something other than what was taught is being read.
    /// </param>
    internal static OperationResult<SupervisedResponseReadoutMaterial> Prepare(
        BpeTokenizer tokenizer,
        string prompt,
        string response,
        string profileVersion,
        IReadOnlyList<int>? actualTrainingIds = null)
    {
        // An empty reference to the vocabulary is an error of the call and not a training case.
        ArgumentNullException.ThrowIfNull(tokenizer);
        // The supervised training profile takes the boundary from the format owner.
        if (StringComparer.Ordinal.Equals(profileVersion, SupervisedJointLfProfile))
        {
            var span = SupervisedTextSequence.ResolveResponseSpan(
                tokenizer,
                prompt,
                response);
            // An unconfirmed boundary is a refusal of the reading and not a refusal of the training.
            if (!span.IsSuccess || span.Value is null)
                return span.MapError<SupervisedResponseReadoutMaterial>();
            var material = new SupervisedResponseReadoutMaterial(
                span.Value.ProfileVersion,
                tokenizer.ComputeStateSha256(),
                span.Value.FullSequenceIds,
                span.Value.PromptWithSeparatorTokenCount,
                span.Value.ShiftedInputIds,
                span.Value.ShiftedTargetIds,
                span.Value.ResponseTargetIndices,
                span.Value.SequenceDigestSha256);
            // The actual training tokens are compared before any call of the model.
            return MatchesActualTrainingIds(material, actualTrainingIds)
                ? OperationResult<SupervisedResponseReadoutMaterial>.Ok(material)
                : ActualIdsMismatch();
        }

        // The diagnostic control: the prompt and the answer are encoded separately and
        // joined end to end. This is precisely the reading that lost the first token
        // of the answer; it is preserved as a control and not as a measure of learning.
        if (StringComparer.Ordinal.Equals(profileVersion, DiagnosticNoSeparatorProfile))
        {
            var promptIds = tokenizer.Encode(prompt);
            var responseIds = tokenizer.Encode(response);
            // Without tokens of the prompt or of the answer the answer positions cannot be named.
            if (promptIds.Count <= 0 || responseIds.Count <= 0)
            {
                return OperationResult<SupervisedResponseReadoutMaterial>.Fail(
                    "Диагностическое чтение без разделителя требует непустых знаков запроса и ответа.",
                    SupervisedTextSequence.BoundaryUnresolvedErrorCode);
            }

            var joined = new List<int>(promptIds.Count + responseIds.Count);
            // The tokens of the prompt go first and set the boundary of the answer.
            joined.AddRange(promptIds);
            // The tokens of the answer are joined end to end, without a separator.
            joined.AddRange(responseIds);
            var material = BuildMaterial(
                DiagnosticNoSeparatorProfile,
                tokenizer.ComputeStateSha256(),
                joined,
                promptIds.Count);
            // For the control too the actual tokens are compared just as strictly.
            return MatchesActualTrainingIds(material, actualTrainingIds)
                ? OperationResult<SupervisedResponseReadoutMaterial>.Ok(material)
                : ActualIdsMismatch();
        }

        // Any other profile name is a refusal: a format must not be substituted silently.
        return OperationResult<SupervisedResponseReadoutMaterial>.Fail(
            "Имя профиля чтения ответа неизвестно.",
            UnknownProfileErrorCode);
    }

    /// <summary>
    /// Reads the answer with one call of the model without training: for each answer
    /// position it reports the required token, the token in first place, the place of the right
    /// token, and also the mean log probability of the answer and the mean
    /// negative log likelihood over the same mask.
    /// Not a single weight update and not a single second call of the model.
    /// </summary>
    internal static OperationResult<SupervisedResponseReadoutResult> Evaluate(
        LlmModel model,
        SupervisedResponseReadoutMaterial material)
    {
        // Empty references are an error of the call and not a training case.
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(material);
        // An empty denominator does not turn into zero right answers.
        if (material.ResponseTargetCount <= 0)
        {
            return OperationResult<SupervisedResponseReadoutResult>.Fail(
                "У чтения ответа нет ни одной ответной позиции.",
                SupervisedTextSequence.BoundaryUnresolvedErrorCode);
        }

        var length = material.ShiftedInputIds.Count;
        var inputs = new float[length];
        for (var index = 0; index < length; index++)
        {
            // Only the shifted inputs go into the model, as in the native trainer.
            inputs[index] = material.ShiftedInputIds[index];
        }

        // The only call of the model: training is switched off, the weights do not change.
        var logits = model.Forward(
            new Tensor(inputs, new TensorShape(1, length)),
            training: false);
        var dimensions = logits.Shape.Dimensions;
        // The output must be "one row, as many positions, the vocabulary".
        if (dimensions.Length != 3
            || dimensions[0] != 1
            || dimensions[1] != length
            || dimensions[2] <= 0)
        {
            return OperationResult<SupervisedResponseReadoutResult>.Fail(
                "Выход модели не совпал с ожидаемой формой чтения ответа.",
                LogitsShapeErrorCode);
        }

        var vocabularySize = dimensions[2];
        var positions = new SupervisedResponsePosition[material.ResponseTargetCount];
        var targetTokenIds = new int[material.ResponseTargetCount];
        var correctTokens = 0;
        var logProbabilitySum = 0d;
        for (var slot = 0; slot < material.ResponseTargetCount; slot++)
        {
            var shiftedIndex = material.ResponseTargetIndices[slot];
            // The number of an answer position must fall inside the output of the model.
            if (shiftedIndex < 0 || shiftedIndex >= length)
            {
                return OperationResult<SupervisedResponseReadoutResult>.Fail(
                    "Номер ответной позиции вышел за пределы выхода модели.",
                    LogitsShapeErrorCode);
            }

            var targetTokenId = material.ShiftedTargetIds[shiftedIndex];
            // The required token must exist in the model's vocabulary.
            if (targetTokenId < 0 || targetTokenId >= vocabularySize)
            {
                return OperationResult<SupervisedResponseReadoutResult>.Fail(
                    "Нужный знак ответа отсутствует в словаре модели.",
                    LogitsShapeErrorCode);
            }

            var rowOffset = shiftedIndex * vocabularySize;
            var maximumValue = float.NegativeInfinity;
            var argmaxTokenId = 0;
            for (var candidate = 0; candidate < vocabularySize; candidate++)
            {
                var value = logits.Data[rowOffset + candidate];
                // The largest score of this position counts as first place.
                if (value > maximumValue)
                {
                    maximumValue = value;
                    argmaxTokenId = candidate;
                }
            }

            var goldValue = logits.Data[rowOffset + targetTokenId];
            var above = 0;
            var exponentSum = 0d;
            for (var candidate = 0; candidate < vocabularySize; candidate++)
            {
                var value = logits.Data[rowOffset + candidate];
                // The place of the right token is how many tokens stand above it.
                if (value > goldValue)
                    above++;
                // The sum is computed with the largest value subtracted, otherwise
                // the exponential function will overflow on large scores.
                exponentSum += Math.Exp(value - maximumValue);
            }

            // The logarithm of the probability of the right token by a stable formula.
            var logSumExp = maximumValue + Math.Log(exponentSum);
            logProbabilitySum += goldValue - logSumExp;
            var correct = argmaxTokenId == targetTokenId;
            // Only a position where the required token is in first place counts as right.
            if (correct)
                correctTokens++;
            targetTokenIds[slot] = targetTokenId;
            positions[slot] = new SupervisedResponsePosition(
                shiftedIndex,
                targetTokenId,
                argmaxTokenId,
                correct,
                above + 1);
        }

        // The mean is taken only over the answer positions: the prompt is not part of it.
        var meanLogProbability = logProbabilitySum / material.ResponseTargetCount;
        return OperationResult<SupervisedResponseReadoutResult>.Ok(
            new SupervisedResponseReadoutResult(
                material.ProfileVersion,
                material.SequenceDigestSha256,
                correctTokens,
                material.ResponseTargetCount,
                correctTokens == material.ResponseTargetCount,
                meanLogProbability,
                -meanLogProbability,
                ResponseScoreAggregation,
                Array.AsReadOnly(positions),
                Array.AsReadOnly(targetTokenIds)));
    }

    // The common assembly of the material from ready tokens and the boundary of the answer.
    private static SupervisedResponseReadoutMaterial BuildMaterial(
        string profileVersion,
        string tokenizerSha256,
        IReadOnlyList<int> fullSequence,
        int promptBoundary)
    {
        var shiftedLength = fullSequence.Count - 1;
        var shiftedInputs = new int[shiftedLength];
        var shiftedTargets = new int[shiftedLength];
        for (var index = 0; index < shiftedLength; index++)
        {
            // The input of the next position is a token of the sequence.
            shiftedInputs[index] = fullSequence[index];
            // The target of the next position is the next token of the sequence.
            shiftedTargets[index] = fullSequence[index + 1];
        }

        var responseTargets = new int[fullSequence.Count - promptBoundary];
        for (var offset = 0; offset < responseTargets.Length; offset++)
        {
            // The first answer target stands at the number promptBoundary - 1.
            responseTargets[offset] = promptBoundary - 1 + offset;
        }

        return new SupervisedResponseReadoutMaterial(
            profileVersion,
            tokenizerSha256,
            fullSequence,
            promptBoundary,
            Array.AsReadOnly(shiftedInputs),
            Array.AsReadOnly(shiftedTargets),
            Array.AsReadOnly(responseTargets),
            // The fingerprint is computed by the same owner as for the training format,
            // so the difference between the profiles is visible by the fingerprint itself.
            SupervisedTextSequence.ComputeSequenceDigest(
                profileVersion,
                fullSequence,
                promptBoundary));
    }

    // The comparison with the tokens actually passed to the training: token for token.
    private static bool MatchesActualTrainingIds(
        SupervisedResponseReadoutMaterial material,
        IReadOnlyList<int>? actualTrainingIds)
    {
        // If the actual tokens were not passed, there is nothing to compare.
        if (actualTrainingIds is null)
            return true;
        // A different length means at once that it is not the right row that is being read.
        if (actualTrainingIds.Count != material.FullSequenceIds.Count)
            return false;
        for (var index = 0; index < actualTrainingIds.Count; index++)
        {
            // Any divergence of a token is a refusal of the reading.
            if (actualTrainingIds[index] != material.FullSequenceIds[index])
                return false;
        }

        return true;
    }

    // The single refusal of the comparison of the actual training tokens.
    private static OperationResult<SupervisedResponseReadoutMaterial>
        ActualIdsMismatch()
        => OperationResult<SupervisedResponseReadoutMaterial>.Fail(
            "Фактически переданные обучению знаки не совпали с читаемой последовательностью.",
            ActualIdsMismatchErrorCode);
}

/// <summary>
/// The material of reading an answer: the tokens of the row, the boundary of the answer, the shifted inputs and
/// targets, the numbers of the answer targets, the identity of the vocabulary and the fingerprint of the sequence.
/// </summary>
internal sealed record SupervisedResponseReadoutMaterial(
    string ProfileVersion,
    string TokenizerSha256,
    IReadOnlyList<int> FullSequenceIds,
    int PromptBoundaryTokenCount,
    IReadOnlyList<int> ShiftedInputIds,
    IReadOnlyList<int> ShiftedTargetIds,
    IReadOnlyList<int> ResponseTargetIndices,
    string SequenceDigestSha256)
{
    /// <summary>The denominator of the reading: how many answer tokens are checked.</summary>
    internal int ResponseTargetCount => ResponseTargetIndices.Count;
}

/// <summary>One answer position: what is required, what the model put.</summary>
internal sealed record SupervisedResponsePosition(
    int ShiftedIndex,
    int TargetTokenId,
    int ArgmaxTokenId,
    bool Correct,
    int GoldRank);

/// <summary>
/// The result of reading an answer: the integers of right and of all answer tokens,
/// the positions, the mean log probability of the answer and its negative.
/// </summary>
internal sealed record SupervisedResponseReadoutResult(
    string ProfileVersion,
    string SequenceDigestSha256,
    int CorrectTokens,
    int ResponseTargetCount,
    bool AllCorrect,
    double ResponseMeanLogProbability,
    double ResponseMeanNll,
    string ScoreAggregation,
    IReadOnlyList<SupervisedResponsePosition> Positions,
    IReadOnlyList<int> ResponseTargetTokenIds)
{
    /// <summary>
    /// The share of right answer tokens. With an empty denominator this is not zero but
    /// the absence of a value: an empty reading must not be called zero learning.
    /// </summary>
    internal double? ResponseCorrectFraction
        => ResponseTargetCount > 0
            ? (double)CorrectTokens / ResponseTargetCount
            : null;
}

/// <summary>
/// The diagnostic of stopping supervised training: a predicate that permits
/// the answer to be considered learned. It is true only on the training profile, with a
/// non-zero denominator and with a full match of all the answer tokens. This is
/// a check of the correctness of the measurement and not a stopping policy switched
/// on in the product: there is no such decision in the trainer's loop shown.
/// </summary>
internal static class SftAcquisitionStop
{
    /// <summary>The refusal when the stop is computed by a foreign reading profile.</summary>
    internal const string IncompatibleProfileErrorCode =
        "SFT_STOP_PROFILE_INCOMPATIBLE";

    /// <summary>The refusal when the reading has not a single answer position.</summary>
    internal const string EmptyDenominatorErrorCode =
        "SFT_STOP_EMPTY_DENOMINATOR";

    /// <summary>
    /// Whether the training may be stopped on this reading. An incompatible profile and
    /// an empty denominator are refusals and not "not learned yet".
    /// </summary>
    internal static OperationResult<bool> IsSatisfied(
        SupervisedResponseReadoutResult readout)
    {
        // An empty reference is an error of the call and not a training case.
        ArgumentNullException.ThrowIfNull(readout);
        // The decision about the stop is made only by the training profile.
        if (!StringComparer.Ordinal.Equals(
                readout.ProfileVersion,
                SupervisedResponseReadout.SupervisedJointLfProfile))
        {
            return OperationResult<bool>.Fail(
                "Остановку обучения нельзя решать по диагностическому профилю чтения.",
                IncompatibleProfileErrorCode);
        }

        // An empty denominator does not give the right to stop the training.
        if (readout.ResponseTargetCount <= 0)
        {
            return OperationResult<bool>.Fail(
                "У чтения ответа нет ни одной ответной позиции, поэтому остановка не обоснована.",
                EmptyDenominatorErrorCode);
        }

        // The stop is permitted only with a full match of all the answer tokens.
        return OperationResult<bool>.Ok(
            readout.CorrectTokens == readout.ResponseTargetCount);
    }
}
