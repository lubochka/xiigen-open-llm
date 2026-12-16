// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using TensorCore.Layers;
using Tokenizer;
// The name of a preference pair exists in two namespaces; in these checks it
// always means the pair of continuous training, not the material of the native trainer.
using DpoPair = ContinuousLearning.DpoPair;

/// <summary>
/// Checks of the transfer "supervised training does not bring back the text that
/// a corrective preference comparison rejected".
///
/// What is checked, in human terms. A user corrected the model's answer: the bad
/// text became the rejected one, the good one became the chosen one. Next comes one step of direct
/// preference comparison (DPO, Direct Preference Optimization), which
/// leads the model away from the rejected text, and then supervised training lessons
/// (SFT, supervised fine-tuning). If the lesson's answer is still that very same
/// rejected text, the last step teaches the model exactly that text and extinguishes the
/// correction just obtained. The checks prove that what goes into training is
/// the chosen text, not the rejected one, and that nothing else
/// changed in the process.
///
/// What these checks do NOT prove. There is not a single real weight update
/// here: the training step spy does not move the weights, and the executor of the preference
/// comparison only lays out the required files. These are checks of the wiring
/// and of the contract, not measured training.
/// </summary>
public sealed class DpoSftCorrectionCollisionTests
{
    // The domain is one and the same in all the checks: the lesson and the pair are matched by it.
    private const string Domain = "BUG";

    /// <summary>
    /// The decisive check: with an admitted corrective pair the chosen text goes
    /// into training, not the rejected one. Against the former logic, which
    /// encoded the lesson's answer as is, this check fails.
    /// </summary>
    [Fact]
    public async Task AdmittedCorrection_TrainsChosenTextInsteadOfRejectedText()
    {
        using var fixture = new TinyTrainingFixtureCL();
        var (transaction, pairs) = PrepareDurableCorrectionTransaction(
            fixture,
            "collision-main");
        var pair = Assert.Single(pairs);
        // The lesson repeats the rejected text of the pair word for word: this is exactly the collision.
        var staleLesson = fixture.Example(Domain, pair.Prompt, pair.Rejected);
        var spy = new RecordingSupervisedStepExecutorN63C();
        var dpo = new CompletingDpoExecutorN63C();
        var trainer = new IncrementalTrainer(
            new NullSessionStorageN63C(),
            fixture.CreateFactory(),
            CreateAuthorityN63C(),
            dpo,
            spy,
            fixture.AdapterDirectory);

        var result = await ((ITransactionalIncrementalTrainer)trainer)
            .TrainTransactionAsync(
                Domain,
                [staleLesson],
                pairs,
                transaction,
                CancellationToken.None);

        // The preference comparison step is performed exactly once and before the lessons.
        Assert.Equal(1, dpo.CallCount);
        // The spy does not move the weights, so the trainer honestly refuses to publish
        // the adapter: it is this refusal that proves the absence of real updates.
        Assert.Equal("NO_ADAPTER_UPDATE", result.ErrorCode);
        var captured = Assert.Single(spy.CapturedTokenSequences);
        var tokenizer = LoadFixtureTokenizerN63C(fixture);
        // The chosen text went into training in the format of a training row.
        Assert.Equal(
            SupervisedTextSequence.EncodeJointLf(
                tokenizer,
                pair.Prompt,
                pair.Chosen),
            captured);
        // The rejected text did not go into training: this is the decisive difference from the former logic.
        Assert.NotEqual(
            SupervisedTextSequence.EncodeJointLf(
                tokenizer,
                pair.Prompt,
                pair.Rejected),
            captured);
        // The weight of the lesson is passed on unchanged.
        Assert.Equal(1f, Assert.Single(spy.CapturedWeights));
    }

    /// <summary>
    /// A negative control: without a word-for-word collision the lesson goes
    /// into training unchanged. Three neighbouring cases are checked: another answer,
    /// another prompt and an empty list of pairs.
    /// </summary>
    [Theory]
    [InlineData("other-response")]
    [InlineData("other-prompt")]
    [InlineData("no-pairs")]
    public async Task LessonWithoutExactCollision_IsTrainedUnchanged(string shape)
    {
        using var fixture = new TinyTrainingFixtureCL();
        var (transaction, pairs) = PrepareDurableCorrectionTransaction(
            fixture,
            $"no-collision-{shape}");
        var pair = Assert.Single(pairs);
        // The lesson is built so that there is no word-for-word match.
        var lessonPrompt = shape == "other-prompt" ? "other ask" : pair.Prompt;
        var lessonResponse = shape == "other-response"
            ? "near " + pair.Rejected
            : pair.Rejected;
        var lesson = fixture.Example(Domain, lessonPrompt, lessonResponse);
        var spy = new RecordingSupervisedStepExecutorN63C();
        var dpo = new CompletingDpoExecutorN63C();
        var trainer = new IncrementalTrainer(
            new NullSessionStorageN63C(),
            fixture.CreateFactory(),
            CreateAuthorityN63C(),
            dpo,
            spy,
            fixture.AdapterDirectory);

        // In the "no pairs" case the preference comparison path is not called at all.
        var result = shape == "no-pairs"
            ? await trainer.TrainAsync(Domain, [lesson], [])
            : await ((ITransactionalIncrementalTrainer)trainer)
                .TrainTransactionAsync(
                    Domain,
                    [lesson],
                    pairs,
                    transaction,
                    CancellationToken.None);

        Assert.Equal("NO_ADAPTER_UPDATE", result.ErrorCode);
        Assert.Equal(shape == "no-pairs" ? 0 : 1, dpo.CallCount);
        var captured = Assert.Single(spy.CapturedTokenSequences);
        var tokenizer = LoadFixtureTokenizerN63C(fixture);
        // Exactly the same tokens went in as before the transfer: the lesson's answer is not replaced.
        Assert.Equal(
            SupervisedTextSequence.EncodeJointLf(
                tokenizer,
                lessonPrompt,
                lessonResponse),
            captured);
    }

    /// <summary>
    /// Ambiguity: one and the same outdated lesson is corrected by two admitted
    /// pairs. The projection must refuse with an explicit error and not choose one of the
    /// sides; on a refusal not a single lesson is changed.
    /// </summary>
    [Fact]
    public void AmbiguousCorrections_AreRefusedWithoutChoosingASide()
    {
        var lesson = Lesson("fix abs", "wrong abs");
        var first = Candidate("pair-1", "fix abs", "right abs", "wrong abs");
        var second = Candidate("pair-2", "fix abs", "other right abs", "wrong abs");

        var projected = DpoSupervisedCorrectionProjection.Project(
            Domain,
            [lesson],
            [first, second],
            new string('a', 64));

        // The refusal is named with an exact word, not by a silent choice of one of the pairs.
        Assert.False(projected.IsSuccess);
        Assert.Equal(
            "DPO_SUPERVISED_CORRECTION_AMBIGUOUS",
            projected.ErrorCode);
        Assert.Equal(
            DpoSupervisedCorrectionProjection.AmbiguousErrorCode,
            projected.ErrorCode);
        // The original lesson is not affected: the projection returns a copy and does not edit the input.
        Assert.Equal("wrong abs", lesson.Response);
        // The candidate for correction really is visible here: the refusal is not because
        // the collision was not found.
        Assert.True(DpoSupervisedCorrectionProjection.HasCorrectionCandidate(
            Domain,
            [lesson],
            [first.Pair, second.Pair]));
    }

    /// <summary>
    /// The corrected lesson keeps both source identities: the former one stays in the
    /// provenance, the derived one is canonical and is also in the provenance, and the pair
    /// number is taken from the transaction record. The prompt, the domain, the weight, the capture time,
    /// the position and the number of lessons do not change.
    /// </summary>
    [Fact]
    public void CorrectedLesson_KeepsBothSourceIdentitiesAndEveryOtherField()
    {
        var stale = Lesson("fix abs", "wrong abs");
        var untouched = Lesson("fix sign", "right sign");
        var candidate = Candidate("pair-42", "fix abs", "right abs", "wrong abs");
        var originalBatch = BuildV1BatchDigestByProduct([stale, untouched]);

        var projected = DpoSupervisedCorrectionProjection.Project(
            Domain,
            [stale, untouched],
            [candidate],
            originalBatch);

        Assert.True(projected.IsSuccess, $"{projected.ErrorCode}: {projected.ErrorMessage}");
        var value = projected.Value!;
        // The number of lessons and their order are kept.
        Assert.Equal(2, value.Examples.Count);
        var corrected = value.Examples[0];
        // Exactly the answer is replaced: it became the chosen text of the pair.
        Assert.Equal("right abs", corrected.Response);
        // The prompt, the domain, the weight and the capture time are kept word for word.
        Assert.Equal(stale.Prompt, corrected.Prompt);
        Assert.Equal(stale.Domain, corrected.Domain);
        Assert.Equal(stale.Weight, corrected.Weight);
        Assert.Equal(stale.CapturedAt, corrected.CapturedAt);
        // The second lesson is not touched at all: the same object.
        Assert.Same(untouched, value.Examples[1]);
        // The derived source identity differs from the former one and is canonical.
        Assert.NotEqual(stale.SourceId, corrected.SourceId);
        Assert.Equal(
            TrainingSourceProvenance.CanonicalSourceIdLength,
            corrected.SourceId!.Length);
        // The derived identity is built exactly by the card's rule: the name of the version,
        // the former source, the pair number and the fingerprint of the pair set, and as the content
        // the exact bytes of the chosen answer.
        Assert.Equal(
            TrainingSourceProvenance.CreateSourceId(
                string.Concat(
                    DpoSupervisedCorrectionProjection.Version,
                    ":",
                    stale.SourceId,
                    ":",
                    "pair-42",
                    ":",
                    DpoSupervisedCorrectionProjection
                        .ComputeAdmittedPairBatchSha256([candidate])),
                "right abs"),
            corrected.SourceId);
        // Both source identities of the replaced lesson lie in the provenance.
        Assert.Contains(stale.SourceId, value.TrainingSources.SourceIds);
        Assert.Contains(corrected.SourceId, value.TrainingSources.SourceIds);
        // The untouched lesson stays in the provenance too.
        Assert.Contains(untouched.SourceId, value.TrainingSources.SourceIds);
        // The lineage does not create additional training rows: three identities for
        // two lessons are one replaced lesson plus one untouched lesson.
        Assert.Equal(3, value.TrainingSources.SourceIds.Count);
        // The replacement record names the position, the pair number and the fingerprints of both texts.
        var binding = Assert.Single(value.Corrections);
        Assert.Equal(0, binding.ExampleOrdinal);
        Assert.Equal(stale.SourceId, binding.OriginalSourceId);
        Assert.Equal(corrected.SourceId, binding.CorrectedSourceId);
        Assert.Equal("pair-42", binding.TransactionPairId);
        Assert.Equal(Sha256Hex("wrong abs"), binding.OriginalResponseSha256);
        Assert.Equal(Sha256Hex("right abs"), binding.CorrectedResponseSha256);
        // The fingerprint of the set before the replacement is kept as is.
        Assert.Equal(originalBatch, value.OriginalBatchSha256);
    }

    /// <summary>
    /// The boundaries of a candidate: a pair of another domain, a pair with another prompt, a pair with
    /// another rejected text and a pair whose chosen text equals
    /// the rejected one give no correction. Not a single "close" match.
    /// </summary>
    [Fact]
    public void NonCorrectingPairs_NeverTouchTheLesson()
    {
        var lesson = Lesson("fix abs", "wrong abs");
        var otherDomain = new DpoSupervisedCorrectionCandidatePair(
            "pair-other-domain",
            new DpoPair("fix abs", "right abs", "wrong abs", "PLAN", Captured));
        var otherPrompt = Candidate("pair-other-prompt", "fix sign", "right abs", "wrong abs");
        var otherRejected = Candidate("pair-other-rejected", "fix abs", "right abs", "wrong sign");
        var degenerate = Candidate("pair-degenerate", "fix abs", "wrong abs", "wrong abs");
        // A pair with trimmed spaces does not match either: the comparison is word for word only.
        var trimmed = Candidate("pair-trimmed", "fix abs", "right abs", " wrong abs ");
        DpoSupervisedCorrectionCandidatePair[] candidates =
            [otherDomain, otherPrompt, otherRejected, degenerate, trimmed];

        // There is no candidate for correction from any of these pairs.
        Assert.False(DpoSupervisedCorrectionProjection.HasCorrectionCandidate(
            Domain,
            [lesson],
            candidates.Select(static value => value.Pair).ToArray()));

        var projected = DpoSupervisedCorrectionProjection.Project(
            Domain,
            [lesson],
            candidates,
            new string('b', 64));

        Assert.True(projected.IsSuccess, $"{projected.ErrorCode}: {projected.ErrorMessage}");
        // There are no replacements, the lesson is the same object, the answer did not change.
        Assert.Empty(projected.Value!.Corrections);
        Assert.Same(lesson, Assert.Single(projected.Value!.Examples));
        Assert.Equal("wrong abs", lesson.Response);
    }

    /// <summary>
    /// The transfer did not change the first version of the training set fingerprint. The expected
    /// value is computed in the check independently, by the described field order, and is
    /// not taken from the product; so any change of the former rule breaks this
    /// check. A corrected set receives a different, second version
    /// fingerprint, which also depends on the fingerprint of the set before the replacement.
    /// </summary>
    [Fact]
    public void FirstVersionBatchDigest_IsUnchanged_AndCorrectedDigestDiffers()
    {
        var stale = Lesson("fix abs", "wrong abs");
        var candidate = Candidate("pair-7", "fix abs", "right abs", "wrong abs");
        var originalBatch = BuildV1BatchDigestByProduct([stale]);

        // An independent computation of the former fingerprint by the described field order.
        Assert.Equal(
            BuildV1BatchDigestIndependently([stale]),
            originalBatch);

        var projected = DpoSupervisedCorrectionProjection.Project(
            Domain,
            [stale],
            [candidate],
            originalBatch);
        Assert.True(projected.IsSuccess, $"{projected.ErrorCode}: {projected.ErrorMessage}");
        var correctedExamples = projected.Value!.Examples;

        // The second version fingerprint of the corrected set differs both from the former
        // fingerprint of the original set and from the first version of the same set after
        // the replacement: a corrected set cannot be taken for an uncorrected one.
        var correctedDigest = BuildCorrectedBatchDigestByProduct(
            correctedExamples,
            projected.Value!);
        Assert.NotEqual(originalBatch, correctedDigest);
        Assert.NotEqual(
            BuildV1BatchDigestByProduct(correctedExamples),
            correctedDigest);
        // The fingerprint stays sixty-four hexadecimal characters.
        Assert.Equal(64, correctedDigest.Length);
        // A repeated computation on the same data gives the same value: a restoration
        // hits the same recorded candidate, not a second pass.
        Assert.Equal(
            correctedDigest,
            BuildCorrectedBatchDigestByProduct(
                correctedExamples,
                projected.Value!));
    }

    /// <summary>
    /// A corrected set is also a set of lessons, so its fingerprint too must
    /// distinguish the training objective: what exactly was penalised, all the targets or only
    /// the answer. Otherwise the same corrected set, presented with another training
    /// objective, would pass for an already accepted lesson, and there would be no training at all.
    /// The check was added on 23 November 2026 together with the objective mode type; the expectations
    /// of the check above did not change in the process.
    /// </summary>
    [Fact]
    public void CorrectedBatchDigest_SeparatesTargetModes_AndKeepsTheDefaultValue()
    {
        var stale = Lesson("fix abs", "wrong abs");
        var candidate = Candidate("pair-7", "fix abs", "right abs", "wrong abs");
        var originalBatch = BuildV1BatchDigestByProduct([stale]);
        var projected = DpoSupervisedCorrectionProjection.Project(
            Domain,
            [stale],
            [candidate],
            originalBatch);
        Assert.True(projected.IsSuccess, $"{projected.ErrorCode}: {projected.ErrorMessage}");
        var correctedExamples = projected.Value!.Examples;

        // The default mode "all targets" leaves exactly the value that
        // the check above fixes: formerly accepted corrected sets
        // are identified as before.
        var defaultDigest = BuildCorrectedBatchDigestInMode(
            correctedExamples,
            projected.Value!,
            SupervisedTargetMode.AllTargets);
        Assert.Equal(
            BuildCorrectedBatchDigestByProduct(correctedExamples, projected.Value!),
            defaultDigest);

        // The "answer only" mode gives another value of the same length.
        var responseDigest = BuildCorrectedBatchDigestInMode(
            correctedExamples,
            projected.Value!,
            SupervisedTargetMode.ResponseTargets);
        Assert.NotEqual(defaultDigest, responseDigest);
        Assert.Equal(64, responseDigest.Length);

        // A repeat on the same data and in the same mode gives the same value.
        Assert.Equal(
            responseDigest,
            BuildCorrectedBatchDigestInMode(
                correctedExamples,
                projected.Value!,
                SupervisedTargetMode.ResponseTargets));

        // And neither of the two values matches the first version fingerprint
        // of the same set: the correction and the training objective are two different distinctions.
        Assert.NotEqual(
            BuildV1BatchDigestByProduct(correctedExamples),
            responseDigest);
    }

    /// <summary>
    /// The exact preference comparison and the training row format are not
    /// affected by the transfer: the version names are the same, there is no separator in the pair, and the training
    /// row format still gives one tokenizer call on the concatenation "prompt, line
    /// break, answer".
    /// </summary>
    [Fact]
    public void ExactDpoFramingAndJointLfFormat_RemainUnchanged()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abab abab abab abab", 260);
        const string prompt = "a";
        const string chosen = "b";
        const string rejected = "c";

        // The training row format: the same single tokenizer call on the same concatenation.
        Assert.Equal("sft-joint-lf-v1", SupervisedTextSequence.ProfileVersion);
        Assert.Equal("\n", SupervisedTextSequence.Separator);
        Assert.Equal(
            tokenizer.Encode(prompt + "\n" + chosen),
            SupervisedTextSequence.EncodeJointLf(tokenizer, prompt, chosen));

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
                "fix-n63c-exact-dpo-unchanged").Admission);

        // The version names of the format and of the preference training objective did not change.
        Assert.Equal("segmented-byte-BPE-v2", DpoExactPairMaterial.Version);
        Assert.Equal(
            "prompt-response-segments-no-separator-v2",
            DpoExactPairMaterial.FramingVersion);
        Assert.Equal(
            "response-sum-softplus-signal-weighted-v3",
            DpoExactPairMaterial.ObjectiveVersion);
        // The tokens of the pair are the separate tokens of the prompt and of the answer, joined end to end.
        Assert.Equal(
            tokenizer.Encode(prompt)
                .Concat(tokenizer.Encode(chosen))
                .Select(static value => (float)value),
            batch.ChosenIds.Data);
        // The training row separator is not in the pair at any position.
        Assert.DoesNotContain(
            (float)tokenizer.Encode(SupervisedTextSequence.Separator)[0],
            batch.ChosenIds.Data);
        // The prompt length in the pair is counted without the separator.
        Assert.Equal(
            tokenizer.Encode(prompt).Count,
            batch.ExactMaterial!.PromptLength);
    }

    // ─── test harness ─────────────────────────────────────────────────────────

    // One and the same capture time in all the built lessons and pairs: it goes
    // into the fingerprints, so it must not drift between the computations of one check.
    private static readonly DateTimeOffset Captured =
        new(2026, 11, 8, 12, 0, 0, TimeSpan.Zero);

    // A training row with a canonical source identity.
    private static TrainingExample Lesson(string prompt, string response)
        => new(
            prompt,
            response,
            Domain,
            1d,
            Captured,
            TrainingSourceProvenance.CreateSourceId(
                $"fix-n63c/{Domain}/{prompt}",
                response));

    // An admitted pair together with its number from the transaction record.
    private static DpoSupervisedCorrectionCandidatePair Candidate(
        string pairId,
        string prompt,
        string chosen,
        string rejected)
        => new(
            pairId,
            new DpoPair(prompt, chosen, rejected, Domain, Captured));

    // A durable transaction with one corrective pair: the model's answer goes
    // into the rejected side, the user's edit into the chosen one.
    private static (
        FileDpoPairStore.TransactionHandle Transaction,
        IReadOnlyList<DpoPair> Pairs) PrepareDurableCorrectionTransaction(
            TinyTrainingFixtureCL fixture,
            string uniqueStoreSuffix)
    {
        var router = new FeedbackRouter(
            new NullSessionStorageN63C(),
            new AcceptingDpoCacheN63C(),
            Path.Combine(
                fixture.RootDirectory,
                $"durable-dpo-pairs-{uniqueStoreSuffix}"));
        var routed = router.Route(new FeedbackEvent(
            "fix abs",
            "wrong abs",
            "right abs",
            FeedbackSignal.Edited,
            Domain)
        {
            TeacherProvenance = QwenProvenanceN63C(uniqueStoreSuffix),
            GovernanceDecision = new TrainingDataGovernanceDecision(
                true,
                false,
                [$"sha256:{new string('a', 64)}"]),
        });
        Assert.True(routed.IsSuccess, routed.ErrorMessage);
        var prepared = ((IDpoPairTransactionCoordinator)router)
            .PrepareDpoTransaction([Domain]);
        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            prepared.Value);
        var snapshot = transaction.Read();
        Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);
        return (
            transaction,
            snapshot.Value!.Pairs.Select(static value => value.Pair).ToArray());
    }

    // The live server authority that admits a teacher, for these checks.
    private static ServerOwnedLegalTrainingTeacherAdmissionAuthority
        CreateAuthorityN63C()
    {
        var configuration = ContinuousLearningTp1DpoConfiguration.Create(
            "qwen3.5:9b",
            new string('d', 64),
            new string('c', 64),
            LegalTrainingTeacherAdmissionAuthority.MaxBatchRows,
            $"sha256:{new string('a', 64)}",
            $"sha256:{new string('b', 64)}",
            Enumerable.Range(1, 32).Select(static value => (byte)value).ToArray(),
            StableDpoTrainingExecutor.DefaultDpoStepCount);
        Assert.True(configuration.IsSuccess, configuration.ErrorMessage);
        var capability = ServerOwnedLegalTrainingTeacherAdmissionAuthority
            .IssueFromAdmittedConfiguration(
                configuration.Value!,
                static () => true);
        Assert.True(capability.IsAvailable);
        return capability;
    }

    // The passport of a local open teacher: the same as in the current checks.
    private static TrainingTeacherProvenance QwenProvenanceN63C(string requestId)
        => new(
            TrainingTeacherSourceKind.ExternalTeacherOutput,
            OpenWeightTeacherFamily.Qwen,
            TrainingTeacherAccessMode.LocalHostedOpenWeight,
            TrainingTeacherHostingProvider.Ollama,
            "qwen3.5:9b",
            new string('d', 64),
            TrainingTeacherModelLicense.Apache20,
            ProviderTermsChecked: false,
            ProviderTermsAllowTraining: false,
            ClosedProprietaryModel: false,
            TeacherOutputUsedForTraining: true,
            requestId,
            InvocationCount: 1)
        {
            ModelArtifactDigestKind =
                LegalTrainingTeacherAdmissionAuthority
                    .OllamaModelLayerSha256DigestKind,
            ModelArtifactDigest = new string('c', 64),
        };

    // The vocabulary of the training harness is read from the same file that is given to the trainer.
    private static BpeTokenizer LoadFixtureTokenizerN63C(
        TinyTrainingFixtureCL fixture)
    {
        using var stream = File.OpenRead(fixture.TokenizerPath);
        return BpeTokenizer.Load(stream);
    }

    // The former fingerprint of the set is computed by the product itself: this way the check sees
    // exactly the value that will go into the candidate record.
    // Note 23 November 2026 (executor): the fingerprint builder got
    // a second parameter, the objective mode, so the call through reflection passes it
    // explicitly. The default mode "all targets" is passed, exactly the one on which
    // the independent expectation below was taken; not a single expectation of this check changed.
    private static string BuildV1BatchDigestByProduct(
        IReadOnlyList<TrainingExample> examples)
    {
        var method = typeof(IncrementalTrainer).GetMethod(
            "BuildTrainingExampleBatchSha256",
            BindingFlags.Static | BindingFlags.NonPublic)!;
        var result = (OperationResult<string>)method.Invoke(
            null,
            [examples, SupervisedTargetMode.AllTargets])!;
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!;
    }

    // The second version fingerprint of a corrected set is computed by the product itself.
    // Note 23 November 2026 (executor): the builder got a third
    // parameter, the objective mode. This helper always asks for the default mode
    // "all targets", so not a single expectation of the former checks changed.
    private static string BuildCorrectedBatchDigestByProduct(
        IReadOnlyList<TrainingExample> examples,
        ProjectedSupervisedBatch correction)
        => BuildCorrectedBatchDigestInMode(
            examples,
            correction,
            SupervisedTargetMode.AllTargets);

    // The same builder of the corrected fingerprint, but with an explicitly named objective
    // mode: this way the check that distinguishes the modes sees exactly the product value,
    // not one recomputed on the side of the check.
    private static string BuildCorrectedBatchDigestInMode(
        IReadOnlyList<TrainingExample> examples,
        ProjectedSupervisedBatch correction,
        SupervisedTargetMode targetMode)
    {
        var method = typeof(IncrementalTrainer).GetMethod(
            "BuildCorrectedTrainingExampleBatchSha256",
            BindingFlags.Static | BindingFlags.NonPublic)!;
        var result = (OperationResult<string>)method.Invoke(
            null,
            [examples, correction, targetMode])!;
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!;
    }

    // An independent computation of the former set fingerprint by the described field order:
    // the number of lessons, the name of the first version, then for each lesson the prompt, the answer,
    // the domain, the source identity, the weight and the capture time with its offset.
    private static string BuildV1BatchDigestIndependently(
        IReadOnlyList<TrainingExample> examples)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendIntN63C(hash, examples.Count);
        AppendTextN63C(hash, "xiigen.dpo-supervised-example-batch.v1");
        foreach (var example in examples)
        {
            AppendTextN63C(hash, example.Prompt);
            AppendTextN63C(hash, example.Response);
            AppendTextN63C(hash, example.Domain);
            AppendTextN63C(hash, example.SourceId);
            AppendLongN63C(hash, BitConverter.DoubleToInt64Bits(example.Weight));
            AppendLongN63C(hash, example.CapturedAt.Ticks);
            AppendLongN63C(hash, example.CapturedAt.Offset.Ticks);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    // The length of a string and its bytes: an absent string is marked with the length minus one.
    private static void AppendTextN63C(IncrementalHash hash, string? value)
    {
        if (value is null)
        {
            AppendIntN63C(hash, -1);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        AppendIntN63C(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    // An integer in little-endian byte order.
    private static void AppendIntN63C(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // A long integer in little-endian byte order.
    private static void AppendLongN63C(IncrementalHash hash, long value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // The fingerprint of one string of text in the UTF-8 encoding.
    private static string Sha256Hex(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
}

// A training step spy: it saves the actual tokens and the weight and does not call the native
// trainer, so not a single real weight update happens.
file sealed class RecordingSupervisedStepExecutorN63C
    : ISupervisedTrainingStepExecutor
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
        // A finite loss is returned: the trainer must accept it as a number.
        return 0.5f;
    }
}

// An executor of the preference comparison step for the checks: it lays out
// the required files and returns a full receipt but does not change the weights. There is no
// real training here.
file sealed class CompletingDpoExecutorN63C : IDpoTrainingExecutor
{
    public int CallCount { get; private set; }

    public Task<OperationResult<DpoTrainingExecutionArtifact>> ExecuteAsync(
        DpoTrainingExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CallCount++;
        var permit = request.LegalTeacherAdmissionLease.AcquireMutationPermit();
        if (!permit.IsSuccess || permit.Value is null)
            return Task.FromResult(permit.MapError<DpoTrainingExecutionArtifact>());
        DpoTrainingExecutionArtifact artifact;
        using (permit.Value)
        {
            var steps = request.DpoStepCount;
            var policyPath = Path.Combine(
                request.CheckpointDirectory,
                DpoTrainer.BuildPolicyCheckpointFileName(steps));
            var metricsPath = Path.Combine(
                request.CheckpointDirectory,
                DpoTrainer.BuildMetricsFileName(steps));
            Directory.CreateDirectory(request.CheckpointDirectory);
            File.WriteAllBytes(policyPath, [1]);
            File.WriteAllBytes(metricsPath, [1]);
            artifact = new DpoTrainingExecutionArtifact(
                request.Pairs.Count,
                steps,
                policyPath,
                metricsPath,
                request.LegalTeacherAdmissionLease.Admission.PolicyIdentityRef);
        }

        return Task.FromResult(
            OperationResult<DpoTrainingExecutionArtifact>.Ok(artifact));
    }
}

// A stub domain dataset cache: the feedback path needs it as a dependency.
file sealed class AcceptingDpoCacheN63C : IDomainDatasetCache
{
    public OperationResult<bool> Add(TrainingExample example)
        => OperationResult<bool>.Ok(true);

    public OperationResult<IReadOnlyList<TrainingExample>> GetByDomain(string domain)
        => OperationResult<IReadOnlyList<TrainingExample>>.Ok([]);

    public OperationResult<int> TotalCount()
        => OperationResult<int>.Ok(0);

    public Task<OperationResult<bool>> FlushAsync()
        => Task.FromResult(OperationResult<bool>.Ok(true));
}

// A stub session storage: the trainer needs it only as a dependency.
file sealed class NullSessionStorageN63C : ISessionStorage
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
