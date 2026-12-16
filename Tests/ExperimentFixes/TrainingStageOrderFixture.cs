// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using ContinuousLearning;
using DPO;
using DPO.Models;
using LoRA;
using System.Security.Cryptography;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

// The tokenizer is addressed by an alias: the name of its namespace matches the
// name of a member of the record below, and without the alias the reference would become ambiguous.
using BpeTokenizer = Tokenizer.BpeTokenizer;

namespace LlmFromScratch.Tests;

// The fixture for the training check of the ORDER of two training stages, on
// preferences and supervised. It is transferred by the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/25-dpo-sft-order-learning-coverage.md
//
// What is checked here and why the fixture is exactly such.
//
// In the product both stages are called from one method, and the updated trained
// state is NOT passed between them as a separate parameter: both stages receive
// one and the same live model object, which the first stage changed in place.
// The preference stage receives the session's model
// (14.ContinuousLearning/Training/IncrementalTrainer.cs:683), the supervised stage
// receives the same session whole (in the same file, line 754), and between the end of the first
// block (line 738) and the call of the second one (line 753) there is not a single reload
// of the state. The decisive detail: the executor of the supervised stage does NOT use
// the list of trainable parameters passed to it AT ALL but trains the session's model
// with its own optimizer
// (14.ContinuousLearning/Training/SupervisedTrainingExecution.cs:101-110,
// the explanation is in the comment in the same file :112-120).
//
// Hence the sense of the fixture: there is no observable transfer object, so
// "the queue of stage calls" is the only thing that is easy to check here, and exactly
// for this reason the card calls it a BAD example. What must be checked is the identity
// of the object and the change of the content of its tensors in place.
//
// Why the model is tiny and not the fixed donor of section 3 of the card.
// The mechanics under check are not determined by the size of the model: the identity of the object and
// the change of its tensors look the same on a donor of 47.9 MB and on a tiny one.
// The donor is checked and fit meanwhile: all six fingerprints of section 3 agreed
// to the character, and these are real binary weights with their own format mark and not
// a pointer of a large file system. It is deliberately not used here for
// the sake of minimal coverage and speed; the numbers of the card are not measured again.
//
// What this fixture does NOT prove: it does not measure the quality of training, does not
// repeat the original experiment (zero updates of the donor's producer), does not claim
// the superiority of either of the two schedules and is not a readiness of the
// product.
internal static class TrainingStageOrderFixture
{
    // The fixed seed of the adapters. One and the same for both schedules, otherwise
    // the arms would begin from different states and it would not be possible to compare them.
    internal const ulong AdapterRootSeed = 20261014UL;

    // The learning rate of the supervised stage is taken constant: there is no warm-up,
    // so the reading does not depend on the step number in the schedule.
    private const float SupervisedLearningRate = 0.001f;

    // The vocabulary of the byte-level tokenizer. The same size as in the sample of
    // transferring the optimizer state: with 256 no merges arise.
    private const int TokenizerVocabularySize = 256;

    // One arm of the schedule: all the objects that take part in the two stages.
    // The policy and the reference are independent objects, as the recipient of the
    // preference stage requires; only the parameters of the adapters are trainable.
    // The training preference pair is stored in the arm as the same object from which
    // the execution profile was captured: the profile fixes the input of the stage, so
    // an equal but different object must not be substituted into the step.
    internal sealed record Arm(
        LlmModel Policy,
        LlmModel Reference,
        IReadOnlyList<Parameter> AdapterParameters,
        BpeTokenizer Tokenizer,
        IncrementalTrainingSession Session,
        DpoTrainer PreferenceTrainer,
        DpoBatch TrainingBatch);

    // A tiny model configuration. The same form as in the sample of transferring the
    // optimizer state: the vocabulary of 256 is needed by the byte-level tokenizer.
    private static ModelConfig CreateTinyConfig()
        => new()
        {
            VocabSize = TokenizerVocabularySize,
            ContextLen = 8,
            HiddenDim = 8,
            NumLayers = 1,
            NumHeads = 2,
            NumKvHeads = 1,
            FfnHiddenDim = 16,
        };

    // The common trained start for both schedules: the bytes of one and the same
    // tiny model. Both arms open PRECISELY these bytes, so their
    // original states are identical by construction and not by coincidence.
    internal static byte[] CreateSharedStartBytes()
    {
        var donor = new LlmModel(CreateTinyConfig());
        return SaveCheckpoint(donor);
    }

    // Assembles one arm from the common original bytes.
    // The order matters: first one and the same bytes are opened into the policy and the
    // reference, and only then the adapters with the fixed seed are attached:
    // then both the base and the initial state of the adapters match in both arms.
    internal static Arm CreateArm(string checkpointDirectory, byte[] sharedStartBytes)
    {
        ArgumentNullException.ThrowIfNull(checkpointDirectory);
        ArgumentNullException.ThrowIfNull(sharedStartBytes);

        var config = CreateTinyConfig();

        // The policy is the model that both stages will change.
        var policy = new LlmModel(config);
        LoadCheckpoint(policy, sharedStartBytes);

        // The preference reference is an independent object with the same bytes of the base.
        var reference = new LlmModel(config);
        LoadCheckpoint(reference, sharedStartBytes);

        // The adapters of both models are from one fixed seed.
        var lora = new LoraConfig
        {
            Rank = 2,
            Alpha = 4,
            Dropout = 0,
            TargetModules = ["q_proj", "v_proj"],
        };
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy,
            reference,
            lora,
            AdapterRootSeed,
            "stage-order-policy",
            "stage-order-reference");

        // The reference is frozen whole: it sets the starting point of the preferences
        // and has no right to be trained on any of the stages.
        foreach (var parameter in reference.Parameters())
            parameter.Value.RequiresGrad = false;

        // The trainable parameters are collected exactly as the product does it
        // before both stages (IncrementalTrainer.cs:621-625): from the attached
        // adapters, by reference identity, without repeats.
        var adapterParameters = applied.FirstModelAdapters
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .Distinct<Parameter>(ReferenceEqualityComparer.Instance)
            .ToArray();

        // The training session is that very object which the product passes to the supervised
        // stage. It is created as it is, the positional form of the record does not change.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("stage order fixture corpus", TokenizerVocabularySize);
        var baseCheckpointSha256 = Convert.ToHexString(
            SHA256.HashData(sharedStartBytes));
        var session = new IncrementalTrainingSession(
            policy,
            tokenizer,
            new Trainer(new TrainingConfig
            {
                // One step at a time and a constant rate: the reading must not
                // depend on which step in the schedule this is.
                BatchSize = 1,
                SeqLen = config.ContextLen,
                MaxLr = SupervisedLearningRate,
                MinLr = SupervisedLearningRate,
                WarmupSteps = 0,
                TotalSteps = 4,
                GradAccumSteps = 1,
                GradClipNorm = 1.0f,
                // The supervised stage does not decay the weights: this is a separate factor,
                // and changing it here would mean changing a second factor.
                WeightDecay = 0f,
            }),
            new AdamW(weightDecay: 0f),
            baseCheckpointSha256,
            Convert.ToHexString(SHA256.HashData("stage-order-tokenizer"u8.ToArray())),
            new ModelConfigurationIdentity(
                config.VocabSize,
                config.ContextLen,
                config.HiddenDim,
                config.NumLayers,
                config.NumHeads,
                config.NumKvHeads,
                config.FfnHiddenDim,
                config.RopeTheta,
                config.RmsNormEps,
                baseCheckpointSha256));

        // The preference training module is created BEFORE the mutations, as the card
        // sets: its optimizer state is fresh, there is no continuation.
        var recipient = DpoProjectLoraRecipient.Capture(
            policy,
            reference,
            applied.FirstModelAdapters,
            lora);
        var trainingBatch = CreateTrainingPreferenceBatch(tokenizer);
        var profile = DpoExecutionProfile.Capture(trainingBatch, recipient.Bindings);
        var preferenceTrainer = DpoTrainer.CreateForProjectLora(
            policy,
            reference,
            checkpointDirectory,
            DpoMutationAdmissionCapability.Issue(new TestOrderMutationAdmissionIssuer()),
            recipient,
            profile,
            // There is no continuation: the preference optimizer state is fresh, step 0.
            proof: null,
            observer: null,
            captureRandomState: null,
            restoreRandomState: null);

        return new Arm(
            policy,
            reference,
            adapterParameters,
            tokenizer,
            session,
            preferenceTrainer,
            trainingBatch);
    }

    // The training pair of the preference stage. One lesson is literally the minimal
    // set: more pairs add nothing to the check of passing the state.
    internal static DpoBatch CreateTrainingPreferenceBatch(BpeTokenizer tokenizer)
    {
        ArgumentNullException.ThrowIfNull(tokenizer);
        // The strings are knowingly short: the window of the tiny model is 8 tokens, while the
        // byte-level tokenizer would give three times more on a phrase of words, and the step
        // would refuse to compute such an input. This is literally the minimal
        // training set.
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            "a",
            "b",
            "cc",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "training-stage-order-coverage").Admission;
        return DpoExactPairMaterial.CreateBatch(
            tokenizer,
            "a",
            "b",
            "cc",
            admitted);
    }

    // The exam request. ONE AND THE SAME for both schedules: it is precisely on
    // it that the preference of the right answer is compared in the final states.
    // Its strings do not match the training pair, otherwise what is memorised
    // would be compared and not the preference on a separate request.
    internal static DpoBatch CreateExamRequest(BpeTokenizer tokenizer)
    {
        ArgumentNullException.ThrowIfNull(tokenizer);
        // Another request than the training one, and also within the model's window: otherwise
        // what is memorised would be compared and not the preference on a separate request.
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            "d",
            "e",
            "ff",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "training-stage-order-coverage-exam").Admission;
        return DpoExactPairMaterial.CreateBatch(
            tokenizer,
            "d",
            "e",
            "ff",
            admitted);
    }

    // The tokens of one training lesson of the supervised stage. The length knowingly fits into the
    // window of the model, otherwise the step would refuse to compute the input.
    internal static IReadOnlyList<int> CreateSupervisedLesson()
        => [3, 9, 27, 81];

    // The fingerprint of the trainable state: SHA-256 over the values of the adapter
    // parameters in the fixed order of the list. This is the instrument by which it is
    // proven that the reading was taken AFTER the update and not before: the fingerprint at the
    // point of measurement must match the final one and differ from the original one.
    internal static string DigestOf(IReadOnlyList<Parameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var parameter in parameters)
        {
            foreach (var value in parameter.Value.Data)
                hash.AppendData(BitConverter.GetBytes(value));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    // The margin of the preference of the right answer on one request: the mean
    // log probability of the right side minus the mean log probability
    // of the wrong one. It is taken by the product's NATIVE meter
    // (11.DPO/DpoTrainer.cs:1408), the same that the product
    // evaluation uses (CodeDocumentationSimulationDpoEvaluation.cs:83-84). An own
    // implementation of the log probability is not transferred into the check.
    //
    // While the reading is being taken the trainability of the parameters is switched off and then
    // restored: the measurement has no right to change either the weights or the
    // state of the random choice.
    internal static float MeasurePreferenceMargin(
        LlmModel model,
        DpoBatch request,
        IReadOnlyList<Parameter> adapterParameters)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(adapterParameters);

        var restored = adapterParameters
            .Select(parameter => parameter.Value.RequiresGrad)
            .ToArray();
        foreach (var parameter in adapterParameters)
            parameter.Value.RequiresGrad = false;
        try
        {
            var chosen = DpoTrainer.EvaluateAverageNextTokenLogProbability(
                model,
                request.ChosenIds,
                request.ChosenMask);
            var rejected = DpoTrainer.EvaluateAverageNextTokenLogProbability(
                model,
                request.RejectedIds,
                request.RejectedMask);
            return chosen - rejected;
        }
        finally
        {
            for (var index = 0; index < adapterParameters.Count; index++)
                adapterParameters[index].Value.RequiresGrad = restored[index];
        }
    }

    // Saving and opening the bytes of the model. They are needed both for the common start and for the
    // corruptions that slip the former state to the second stage.
    internal static byte[] SaveCheckpoint(LlmModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        return stream.ToArray();
    }

    internal static void LoadCheckpoint(LlmModel model, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(bytes);
        using var stream = new MemoryStream(bytes);
        model.LoadCheckpoint(stream);
    }

    // A temporary directory for the artifacts of the preference stage. The results
    // stay evidence of the check and are not published into the model storage.
    internal static string CreateTemporaryDirectory(string prefix)
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"{prefix}{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    internal static void DeleteDirectoryIfExists(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }

    // A permission to change the model that is valid only inside the check.
    // It is declared here as our own: a private class of the same name in another check
    // is not accessible and is not called. This is a permission of a low-level check and not
    // a product admission and not a substitution of the training module.
    private sealed class TestOrderMutationAdmissionIssuer : IDpoMutationAdmissionIssuer
    {
        IDisposable IDpoMutationAdmissionIssuer.AcquireDpoTrainerMutationPermit()
            => new CancellationTokenSource();
    }

    // A recording wrapper around the REAL executor of the supervised stage.
    // It substitutes nothing: it captures which model object, and with what
    // content of the trainable tensors, came TO THE INPUT of the second stage, and passes
    // the call further to the product executor.
    //
    // This is the answer to the card's question "which updated object, and when,
    // did the next executor receive", unlike the bad example, a check of
    // the queue of calls.
    internal sealed class RecordingTeacherStageEntry : ISupervisedTrainingStepExecutor
    {
        private readonly ISupervisedTrainingStepExecutor _production =
            new ProductionSupervisedTrainingStepExecutor();

        // The model object that came to the input of the second stage. It is compared by
        // reference identity with the policy that the first stage changed.
        internal LlmModel? ModelSeenAtEntry { get; private set; }

        // The fingerprint of the trainable state at the point of entry into the second stage.
        internal string? DigestSeenAtEntry { get; private set; }

        // How many times the second stage was called: it distinguishes "not called at all"
        // from "called with the former state".
        internal int EntryCount { get; private set; }

        public float Execute(
            IncrementalTrainingSession session,
            IReadOnlyList<int> tokenIds,
            float weight,
            IReadOnlyList<Parameter> adapterParameters)
        {
            ArgumentNullException.ThrowIfNull(session);
            EntryCount++;
            ModelSeenAtEntry = session.Model;
            DigestSeenAtEntry = DigestOf(adapterParameters);
            return _production.Execute(session, tokenIds, weight, adapterParameters);
        }
    }
}
