// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using TensorCore.Layers;
using Tokenizer;

/// <summary>
/// Checks of the transfer "the training and the reading of the answer use the same
/// separator". Not a single training update is performed here: these are
/// contract checks of the format, of the boundary of the answer and of the right to stop, plus
/// the protection of the format of the direct preference comparison (DPO, Direct Preference
/// Optimization), which does not receive the separator.
/// </summary>
public sealed class SupervisedFramingTests
{
    /// <summary>
    /// The training writer must receive exactly the same tokens that one call
    /// of the vocabulary on the joining "prompt, line feed, answer" gave before. A spy on
    /// the current executor of the training step sees the actual tokens and the weight and
    /// does not call the native trainer, so not a single real weight update
    /// happens. This is a check of the connection of the format and not a proof of
    /// training.
    /// </summary>
    [Fact]
    public async Task JointLfEncoding_EqualsIncrementalTrainerInput()
    {
        using var fixture = new TinyTrainingFixtureCL();
        var spy = new RecordingSupervisedStepExecutorSep();
        var trainer = new IncrementalTrainer(
            new NullSessionStorageSep(),
            fixture.CreateFactory(),
            null,
            new StableDpoTrainingExecutor(),
            spy,
            fixture.AdapterDirectory);

        // One training row and an empty list of preference pairs: the supervised training
        // path passes, the direct preference comparison path is not called.
        var result = await trainer.TrainAsync(
            "BUG",
            [fixture.Example("BUG", "prompt", "response", 0.75d)],
            []);

        // The spy does not move the weights, so the trainer honestly refuses to publish
        // the adapter: it is precisely this refusal that proves there are no real updates.
        Assert.Equal("NO_ADAPTER_UPDATE", result.ErrorCode);
        var captured = Assert.Single(spy.CapturedTokenSequences);
        var tokenizer = LoadFixtureTokenizer(fixture);
        // The expected tokens are taken in the former way: one call of the vocabulary.
        var expected = tokenizer.Encode("prompt\nresponse");
        Assert.Equal(expected, captured);
        // The only owner of the format must give the same list of tokens too.
        Assert.Equal(
            expected,
            SupervisedTextSequence.EncodeJointLf(tokenizer, "prompt", "response"));
        // The weight of the training row is passed to the executor without a change.
        Assert.Equal(0.75f, Assert.Single(spy.CapturedWeights));
        // The name of the format is fixed: by it the readings recognise their profile.
        Assert.Equal("sft-joint-lf-v1", SupervisedTextSequence.ProfileVersion);
        // The separator is exactly one line feed.
        Assert.Equal("\n", SupervisedTextSequence.Separator);
    }

    /// <summary>
    /// A negative check of the seam of training only on the answer. An executor
    /// of the training step that is not able to train only the answer must refuse
    /// with a named word and not perform a single update. A silent
    /// training of all the targets in the assigned mode is forbidden behaviour, so
    /// the refusal is more important than convenience here: a stand-in does not turn into training the task.
    /// There is no training at all in this check.
    /// </summary>
    [Fact]
    public void ExecutorWithoutMaskedSupport_RefusesAndPerformsNoSingleUpdate()
    {
        using var fixture = new TinyTrainingFixtureCL();
        // A spy of the training step: it is able to do only the former path over all the targets.
        var spy = new RecordingSupervisedStepExecutorSep();
        var session = OpenSessionSep(fixture.CreateFactory());
        // The bits of all the weights before the attempt: the reference of "nothing shifted".
        var before = ParameterBitsSep(session);

        // The call goes through the contract, because the stand-in has no implementation of its
        // own of the masked path: the default refusal will fire.
        var refusal = Assert.Throws<NotSupportedException>(
            () => ((ISupervisedTrainingStepExecutor)spy).ExecuteMasked(
                session,
                [1, 2, 3, 4],
                1f,
                [],
                [0f, 0f, 1f]));

        // The refusal is named with the exact word of the contract and not with an arbitrary phrase.
        Assert.Equal(
            "SUPERVISED_MASKED_STEP_UNSUPPORTED",
            ISupervisedTrainingStepExecutor.MaskedStepUnsupportedErrorCode);
        Assert.Contains(
            ISupervisedTrainingStepExecutor.MaskedStepUnsupportedErrorCode,
            refusal.Message,
            StringComparison.Ordinal);
        // The former path of the stand-in was not called: it saw neither the tokens nor the weight.
        Assert.Empty(spy.CapturedTokenSequences);
        Assert.Empty(spy.CapturedWeights);
        // And not a single weight of the model shifted by a single bit.
        Assert.Equal(before, ParameterBitsSep(session));
    }

    /// <summary>
    /// A positive check of the same seam. On the masked path the product executor
    /// must reach the trainer's existing masked step:
    /// its number and its weights after the step match bit for bit the direct call
    /// of this step, and the discriminating control shows that this is not the former step over
    /// all the targets. The arrival at the guards of the masked step without
    /// a single update is checked separately: only it rejects a mask of an unfit length.
    /// This is a check of the connection and not a proof of the benefit of the training.
    /// </summary>
    [Fact]
    public void ProductionExecutor_MaskedPathReachesTheReadyMaskedTrainerStep()
    {
        using var fixture = new TinyTrainingFixtureCL();
        var factory = fixture.CreateFactory();
        var executor = new ProductionSupervisedTrainingStepExecutor();
        // Four tokens give three shifted targets; the mask leaves only the last one.
        int[] tokenIds = [1, 2, 3, 4];
        float[] responseOnlyMask = [0f, 0f, 1f];
        const float weight = 0.75f;

        // The arrival at the guards: a mask of the wrong length is rejected before the pass of the model.
        var guardSession = OpenSessionSep(factory);
        var guardBefore = ParameterBitsSep(guardSession);
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(
            () => executor.ExecuteMasked(
                guardSession,
                tokenIds,
                weight,
                [],
                [1f, 1f]));
        // The name of the rejected value and the words of the refusal belong only to the
        // masked step: the former step does not accept a mask at all.
        Assert.Equal("targetMask", refusal.ParamName);
        Assert.Contains(
            "shifted target count",
            refusal.Message,
            StringComparison.Ordinal);
        // The refusal did without updates: the bits of the weights did not change.
        Assert.Equal(guardBefore, ParameterBitsSep(guardSession));

        // Three independent sessions from one base file: the initial weights are equal.
        var seamSession = OpenSessionSep(factory);
        var directSession = OpenSessionSep(factory);
        var controlSession = OpenSessionSep(factory);
        var start = ParameterBitsSep(seamSession);
        Assert.Equal(start, ParameterBitsSep(directSession));
        Assert.Equal(start, ParameterBitsSep(controlSession));

        // One step through the execution seam.
        var seamLoss = executor.ExecuteMasked(
            seamSession,
            tokenIds,
            weight,
            [],
            responseOnlyMask);
        // One such step by a direct call of the existing masked step.
        var directLoss = directSession.Trainer.TrainSupervisedNextTokenStepMasked(
            directSession.Model,
            directSession.Optimizer,
            tokenIds,
            weight,
            responseOnlyMask);
        // The discriminating control: the former step over all the targets on the same tokens.
        var allTargetsLoss = controlSession.Trainer.TrainSupervisedNextTokenStep(
            controlSession.Model,
            controlSession.Optimizer,
            tokenIds,
            weight);

        // The seam gave exactly the number of the existing masked step, bit for bit.
        Assert.Equal(
            BitConverter.SingleToInt32Bits(directLoss),
            BitConverter.SingleToInt32Bits(seamLoss));
        // And it left exactly the same weights as the direct call of this step, bit for bit.
        Assert.Equal(ParameterBitsSep(directSession), ParameterBitsSep(seamSession));
        // The seam shifted the weights: this is a real step and neither a refusal nor an empty call.
        Assert.NotEqual(start, ParameterBitsSep(seamSession));
        // On this mask the former path over all the targets gives another number and other
        // weights, so the match above cannot be an accidental equality
        // of two identical paths.
        Assert.NotEqual(
            BitConverter.SingleToInt32Bits(allTargetsLoss),
            BitConverter.SingleToInt32Bits(seamLoss));
        Assert.NotEqual(
            ParameterBitsSep(controlSession),
            ParameterBitsSep(seamSession));
    }

    /// <summary>
    /// The boundary of the answer cannot be named if the vocabulary merged a token across the joint of the prompt
    /// and the answer. The diagnostic must refuse with the words
    /// response_boundary_unresolved and must not discard the training row: the full
    /// tokens for supervised training stay available.
    /// </summary>
    [Fact]
    public void BoundaryMergedByBpe_IsNotScoredAsResponse()
    {
        var tokenizer = new BpeTokenizer();
        // The vocabulary is trained only on line breaks: the only merge
        // is possible inside a whitespace piece, exactly across the joint.
        tokenizer.Train("\n\n\n\n", 257);
        const string prompt = "p";
        const string response = "\n\nb";

        var span = SupervisedTextSequence.ResolveResponseSpan(
            tokenizer,
            prompt,
            response);

        // The refusal is named with the exact word and does not turn into a quiet "not learned".
        Assert.False(span.IsSuccess);
        Assert.Equal("response_boundary_unresolved", span.ErrorCode);
        // The reader of the answer repeats the same refusal, because it takes the boundary in the same place.
        var prepared = SupervisedResponseReadout.Prepare(
            tokenizer,
            prompt,
            response,
            SupervisedResponseReadout.SupervisedJointLfProfile);
        Assert.False(prepared.IsSuccess);
        Assert.Equal("response_boundary_unresolved", prepared.ErrorCode);
        // Training on this row is still possible: the tokens have not gone anywhere.
        var joint = SupervisedTextSequence.EncodeJointLf(tokenizer, prompt, response);
        Assert.True(joint.Count >= 2);
        Assert.Equal(tokenizer.Encode("p\n\n\nb"), joint);
        // The tokens of the prompt with the separator really are not the beginning of the row.
        var promptWithSeparator = tokenizer.Encode("p\n");
        Assert.NotEqual(
            promptWithSeparator,
            joint.Take(promptWithSeparator.Count).ToList());
    }

    /// <summary>
    /// The parsing of the boundary must match the shift of the native trainer: by the input with
    /// number i the token with number i + 1 is predicted, and answer targets are counted
    /// beginning with the number "the length of the prompt with the separator minus one".
    /// The condition "the number is not less than the length of the prompt" would again lose the first token
    /// of the answer: it is precisely this error that the transfer repairs. Not a single call of the model.
    /// </summary>
    [Fact]
    public void ResponseSpan_StartsAtFirstResponseTargetAndMatchesTrainerShift()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("tiny tokenizer corpus", 256);
        const string prompt = "// file: Abs.cs";
        const string response = "static int Abs(int n)=>n<0?-n:n;";

        var span = SupervisedTextSequence.ResolveResponseSpan(
            tokenizer,
            prompt,
            response);

        Assert.True(span.IsSuccess, $"{span.ErrorCode}: {span.ErrorMessage}");
        var value = span.Value!;
        var full = tokenizer.Encode("// file: Abs.cs\nstatic int Abs(int n)=>n<0?-n:n;");
        var promptWithSeparator = tokenizer.Encode("// file: Abs.cs\n");
        // The same tokens are read that go into the training.
        Assert.Equal(full, value.FullSequenceIds);
        // The boundary of the answer equals the length of the prompt together with the separator.
        Assert.Equal(promptWithSeparator.Count, value.PromptWithSeparatorTokenCount);
        // The denominator equals the number of answer tokens: the length of the row minus the boundary.
        Assert.Equal(
            full.Count - promptWithSeparator.Count,
            value.ResponseTargetCount);
        // The first answer target stands at the number "the boundary minus one".
        Assert.Equal(
            promptWithSeparator.Count - 1,
            value.ResponseTargetIndices[0]);
        // The last answer target is the last shifted position of the row.
        Assert.Equal(full.Count - 2, value.ResponseTargetIndices[^1]);
        // The shift of the inputs and the targets matches the shift of the native trainer verbatim.
        Assert.Equal(full.Count - 1, value.ShiftedInputIds.Count);
        for (var index = 0; index < value.ShiftedInputIds.Count; index++)
        {
            Assert.Equal(full[index], value.ShiftedInputIds[index]);
            Assert.Equal(full[index + 1], value.ShiftedTargetIds[index]);
        }

        // The fingerprint of the sequence is non-empty and has a length of sixteen bytes
        // of two characters each: by it the report proves that the same tokens were read.
        Assert.Equal(64, value.SequenceDigestSha256.Length);
        // The diagnostic control without the separator gives another fingerprint.
        var control = SupervisedResponseReadout.Prepare(
            tokenizer,
            prompt,
            response,
            SupervisedResponseReadout.DiagnosticNoSeparatorProfile);
        Assert.True(control.IsSuccess, $"{control.ErrorCode}: {control.ErrorMessage}");
        Assert.NotEqual(
            value.SequenceDigestSha256,
            control.Value!.SequenceDigestSha256);
        // For the control the boundary is counted by the tokens of the prompt without the separator.
        Assert.Equal(
            tokenizer.Encode(prompt).Count,
            control.Value!.PromptBoundaryTokenCount);
    }

    /// <summary>
    /// The actual training tokens are compared before any call of the model: if
    /// the reader was given the wrong tokens, it refuses and does not count misses.
    /// </summary>
    [Fact]
    public void Prepare_RejectsForeignActualTrainingIdsAndUnknownProfile()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("tiny tokenizer corpus", 256);
        const string prompt = "prompt";
        const string response = "response";

        // Foreign tokens: we deliberately submit a joining without the separator.
        var foreign = tokenizer.Encode(prompt).Concat(tokenizer.Encode(response)).ToList();
        var mismatched = SupervisedResponseReadout.Prepare(
            tokenizer,
            prompt,
            response,
            SupervisedResponseReadout.SupervisedJointLfProfile,
            foreign);
        Assert.False(mismatched.IsSuccess);
        Assert.Equal("SUPERVISED_READOUT_ACTUAL_IDS_MISMATCH", mismatched.ErrorCode);

        // The same tokens that the format owner gives are accepted.
        var matched = SupervisedResponseReadout.Prepare(
            tokenizer,
            prompt,
            response,
            SupervisedResponseReadout.SupervisedJointLfProfile,
            SupervisedTextSequence.EncodeJointLf(tokenizer, prompt, response));
        Assert.True(matched.IsSuccess, $"{matched.ErrorCode}: {matched.ErrorMessage}");

        // An unknown profile name is not silently replaced with either of the two formats.
        var unknown = SupervisedResponseReadout.Prepare(
            tokenizer,
            prompt,
            response,
            "some-other-profile");
        Assert.False(unknown.IsSuccess);
        Assert.Equal("SUPERVISED_READOUT_PROFILE_UNKNOWN", unknown.ErrorCode);
    }

    /// <summary>
    /// The stopping diagnostic is true only on the training profile, with a non-zero
    /// denominator and with a full match of all the answer tokens. A foreign profile
    /// and an empty denominator are refusals and not "not learned yet". Not a single call
    /// of the model: already computed results are read.
    /// </summary>
    [Fact]
    public void AcquisitionStop_RequiresSupervisedProfileNonEmptyDenominatorAndFullMatch()
    {
        // A full match on the training profile: the stop is permitted.
        var full = Readout(
            SupervisedResponseReadout.SupervisedJointLfProfile,
            correctTokens: 23,
            responseTargetCount: 23);
        var satisfied = SftAcquisitionStop.IsSatisfied(full);
        Assert.True(satisfied.IsSuccess, $"{satisfied.ErrorCode}: {satisfied.ErrorMessage}");
        Assert.True(satisfied.Value);

        // One miss: the stop is not permitted, but this is not a refusal of the instrument.
        var partial = Readout(
            SupervisedResponseReadout.SupervisedJointLfProfile,
            correctTokens: 22,
            responseTargetCount: 23);
        var notSatisfied = SftAcquisitionStop.IsSatisfied(partial);
        Assert.True(notSatisfied.IsSuccess, $"{notSatisfied.ErrorCode}: {notSatisfied.ErrorMessage}");
        Assert.False(notSatisfied.Value);

        // The diagnostic profile without the separator does not govern the stop.
        var control = Readout(
            SupervisedResponseReadout.DiagnosticNoSeparatorProfile,
            correctTokens: 23,
            responseTargetCount: 23);
        var incompatible = SftAcquisitionStop.IsSatisfied(control);
        Assert.False(incompatible.IsSuccess);
        Assert.Equal("SFT_STOP_PROFILE_INCOMPATIBLE", incompatible.ErrorCode);

        // An empty denominator is a refusal and not zero right answers.
        var empty = Readout(
            SupervisedResponseReadout.SupervisedJointLfProfile,
            correctTokens: 0,
            responseTargetCount: 0);
        var emptyDenominator = SftAcquisitionStop.IsSatisfied(empty);
        Assert.False(emptyDenominator.IsSuccess);
        Assert.Equal("SFT_STOP_EMPTY_DENOMINATOR", emptyDenominator.ErrorCode);
        // With an empty denominator the share of right tokens is absent and does not equal zero.
        Assert.Null(empty.ResponseCorrectFraction);
        // With a non-zero denominator the share is computed from the same integers.
        Assert.Equal(22d / 23d, partial.ResponseCorrectFraction!.Value, precision: 12);
    }

    /// <summary>
    /// The format of the direct preference comparison stays without a separator. The new
    /// single format of supervised training does not insert a line feed into
    /// a prepared pair, does not change the masks and does not change the fingerprint of the pair.
    /// </summary>
    [Fact]
    public void ExactDpoFraming_RemainsNoSeparator()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abab abab abab abab", 260);
        const string prompt = "a";
        const string chosen = "b";
        const string rejected = "c";
        var batch = DpoExactPairMaterial.CreateBatch(
            tokenizer,
            prompt,
            chosen,
            rejected,
            DpoTrainerPairCustoms.CreateAdmitted(
                prompt,
                chosen,
                rejected,
                DpoPairSideAuthorKind.DeterministicGenerator,
                DpoPairSideAuthorKind.DeterministicGenerator,
                "fix-sep-exact-dpo-unchanged").Admission);

        // The version names of the format and of the preference training objective did not change.
        Assert.Equal("segmented-byte-BPE-v2", DpoExactPairMaterial.Version);
        Assert.Equal(
            "prompt-response-segments-no-separator-v2",
            DpoExactPairMaterial.FramingVersion);
        Assert.Equal(
            "response-sum-softplus-signal-weighted-v3",
            DpoExactPairMaterial.ObjectiveVersion);
        Assert.Equal(DpoExactPairMaterial.Version, batch.MaterialVersion);
        // The tokens of the pair are the separate tokens of the prompt and of the answer, joined end to end.
        var segmented = tokenizer.Encode(prompt)
            .Concat(tokenizer.Encode(chosen))
            .ToArray();
        Assert.Equal(
            segmented.Select(static value => (float)value),
            batch.ChosenIds.Data);
        // The supervised training separator is not in the pair at any position.
        var separatorIds = tokenizer.Encode(SupervisedTextSequence.Separator);
        Assert.DoesNotContain(
            (float)separatorIds[0],
            batch.ChosenIds.Data);
        // The fingerprint of the pair stays sixty-four characters long and is bound to the pair.
        Assert.Equal(64, batch.ExactMaterial!.DigestSha256.Length);
        // The length of the prompt is counted by the tokens of the prompt without the separator.
        Assert.Equal(
            tokenizer.Encode(prompt).Count,
            batch.ExactMaterial!.PromptLength);
    }

    // A small assembly of a reading result for the checks of the stopping predicate.
    private static SupervisedResponseReadoutResult Readout(
        string profileVersion,
        int correctTokens,
        int responseTargetCount)
        => new(
            profileVersion,
            new string('0', 64),
            correctTokens,
            responseTargetCount,
            correctTokens == responseTargetCount && responseTargetCount > 0,
            -0.01d,
            0.01d,
            SupervisedResponseReadout.ResponseScoreAggregation,
            [],
            []);

    // Opens one training session and refuses to go on silently if
    // the harness did not give it: otherwise the wrong weights would be compared below.
    private static IncrementalTrainingSession OpenSessionSep(
        CheckpointBackedIncrementalTrainingSessionFactory factory)
    {
        var created = factory.Create("BUG");
        Assert.True(created.IsSuccess, $"{created.ErrorCode}: {created.ErrorMessage}");
        return created.Value!;
    }

    // The bits of all the weights of the session in a row: a comparison by bits catches a shift that
    // a comparison with a tolerance would miss, and does not depend on the order of the numbers.
    private static int[] ParameterBitsSep(IncrementalTrainingSession session)
        => session.Model.Parameters()
            .SelectMany(parameter => parameter.Value.Data)
            .Select(BitConverter.SingleToInt32Bits)
            .ToArray();

    // The vocabulary of the training harness is read from the same file that is given to the trainer.
    private static BpeTokenizer LoadFixtureTokenizer(TinyTrainingFixtureCL fixture)
    {
        using var stream = File.OpenRead(fixture.TokenizerPath);
        return BpeTokenizer.Load(stream);
    }
}

// A training step spy: it saves the actual tokens and the weight and does not call the native
// trainer, so not a single real weight update happens.
file sealed class RecordingSupervisedStepExecutorSep : ISupervisedTrainingStepExecutor
{
    public List<IReadOnlyList<int>> CapturedTokenSequences { get; } = [];

    public List<float> CapturedWeights { get; } = [];

    public float Execute(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters)
    {
        // The tokens are saved as a copy so that they cannot be substituted later.
        CapturedTokenSequences.Add(tokenIds.ToArray());
        // The weight of the training row is saved as is.
        CapturedWeights.Add(weight);
        // A finite loss is returned: the trainer must accept it as a finite number.
        return 0.5f;
    }
}

// A stub storage of sessions: the trainer needs it only as a mandatory dependency.
file sealed class NullSessionStorageSep : ISessionStorage
{
    public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
        => Task.FromResult(OperationResult<bool>.Ok(true));

    public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
        => Task.FromResult(OperationResult<AgentState>.Fail(
            "Состояние сессии не сохраняется в этой проверке.",
            "NULL_STORAGE"));

    public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
        => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok([]));
}
