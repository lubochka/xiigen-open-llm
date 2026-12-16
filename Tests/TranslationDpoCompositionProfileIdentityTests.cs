namespace LlmFromScratch.Tests;

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using TransformerModel;
using TransformerModel.Config;
using TranslationDomain;

/// <summary>
/// Why this file is separate and is not added to the neighbouring sets of tests
/// of the runner that trains and evaluates translations.
///
/// The subject here is one and narrow: the identity of the profile of material preparation in the composition
/// of translations. The composition must compare the actually chosen preparation with
/// the profile declared by the caller inside the compatibility key and refuse by
/// name before the trainer factory and before the checkpoint loader.
///
/// The neighbouring large file of the runner's tests
/// (<c>Tests/TranslationDpoTrainEvaluateRunnerTests.cs</c>, about four and a
/// half thousand lines) covers the whole runner: the lawfulness
/// of the provenance of rows, the repository sets of direct preference optimization
/// (DPO, Direct Preference Optimization), the publication of model checkpoints,
/// the recovery of an unfinished publication and the path boundaries. The neighbouring file
/// of tests of the preparation order
/// (<c>Tests/TranslationDpoRunnerPreparationOrderTests.cs</c>) covers another
/// narrow subject: the order of preparing the material relative to the step that changes
/// the state of the model. Both are accepted and published, so they are not touched.
///
/// This subject lives separately for the same reason for which the preparation order
/// is separated: when it changes, little has to be read and kept in mind. When
/// extending the coverage of the same runner, see all three files.
///
/// Zero training: not a single test in this file reaches a training step,
/// creates a model or accesses a teacher model. The proof is direct:
/// the counters of the calls of the model factories and of the lease broker stay zero, and this
/// is asserted in every test.
/// </summary>
public sealed class TranslationDpoCompositionProfileIdentityTests : IDisposable
{
    // The name of the file of the training corpus of translations in the repository: the same source as
    // in the neighbouring tests, so that the subject of the test is not replaced by data of its own.
    private const string SeedFileName = "language-translate-seed-v1.jsonl";

    // The preparation profile is written here as VERBATIM strings and not taken from
    // the product constants, deliberately. If the test computed the expected value from the same
    // source as the product, they would agree with themselves under any
    // breakage: rename the constant, and the test would silently move along with it.
    // The verbatim record makes the test an independent witness: on a renaming
    // of the preparation version or on a change of the standard sizes these strings will turn red and
    // will make one look at whether the transition was deliberate.
    private const string ExpectedPreparationVersionSegment =
        "translation-dpo-preparation-full-material-v2";

    // The standard size of the hash tokenizer's vocabulary, written verbatim for the same reason.
    private const string ExpectedVocabSegment = "vocab-512";

    // The standard length of the model's window, written verbatim for the same reason.
    private const string ExpectedContextSegment = "ctx-64";

    // The encoding of the temporary files without a byte order mark.
    private static readonly Encoding Utf8NoBom =
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    // A temporary directory of its own for each run: there is no common state between the tests,
    // so the order of their execution does not affect the result.
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        $"translation-dpo-composition-profile-identity-{Guid.NewGuid():N}");

    public TranslationDpoCompositionProfileIdentityTests()
    {
        // The directory is created in advance: the tests build the output paths and
        // the repository fixtures in it, while its absence is itself an assertion.
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        // The temporary directory is deleted whole: the project forbids leaving temporary
        // working surfaces behind.
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    /// <summary>
    /// A compatibility key without a preparation profile: the run refuses by name
    /// before the trainer factory and before the checkpoint loader. The absence
    /// of a profile permits a historical classification of the former key but does not prove
    /// the actual settings, so the parent is not loaded.
    /// The message must name what exactly is to be written into the key.
    /// </summary>
    [Fact]
    public void CompatibilityKeyWithoutPreparationProfile_FailsByName_BeforeTrainerFactoryAndLoader()
    {
        // A caller's key without a single segment of the profile: exactly the kind of key
        // that the composition accepted before the rule was introduced.
        var result = RunWithCompatibilityKey(
            "no-profile",
            "translation-dpo-fixture-key",
            out var factoryCalls,
            out var leaseRequests);

        // The refusal is precisely for the absence of a profile in the declared key.
        Assert.False(result.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .CompatibilityKeyPreparationProfileRequiredErrorCode,
            result.ErrorCode);

        // The message names all three segments that the caller must write in:
        // the version of the representation and both sizes. Otherwise the refusal would not be actionable.
        Assert.Contains(
            ExpectedPreparationVersionSegment,
            result.ErrorMessage!,
            StringComparison.Ordinal);
        Assert.Contains(
            ExpectedVocabSegment,
            result.ErrorMessage!,
            StringComparison.Ordinal);
        Assert.Contains(
            ExpectedContextSegment,
            result.ErrorMessage!,
            StringComparison.Ordinal);

        // Not a single model is created and the permit to change the model was not taken:
        // the refusal came before the trainer factory and therefore also before the loader,
        // which is called only from the preparation of the seeded models.
        Assert.Equal(0, factoryCalls);
        Assert.Empty(leaseRequests);
    }

    /// <summary>
    /// The compatibility key carries a preparation profile, but it does not match
    /// the actually chosen one: a named refusal, and the message names both sides
    /// whole. The input values of the caller are neither substituted nor supplemented.
    /// </summary>
    [Fact]
    public void CompatibilityKeyWithMismatchedPreparationProfile_FailsByName_NamingBothSides()
    {
        // A model window of one hundred and twenty-eight is declared, sixty-four is actually
        // chosen: a conflict between the declared and the actual.
        var result = RunWithCompatibilityKey(
            "mismatch",
            "translation-dpo-fixture-key.vocab-512.ctx-128." +
            ExpectedPreparationVersionSegment,
            out var factoryCalls,
            out var leaseRequests);

        // The refusal is precisely for a divergence of the profile and not for its absence.
        Assert.False(result.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .CompatibilityKeyPreparationProfileMismatchErrorCode,
            result.ErrorCode);

        // Both sides are visible in the message: the declared window and the actually chosen one.
        Assert.Contains("ctx-128", result.ErrorMessage!, StringComparison.Ordinal);
        Assert.Contains("ctx-64", result.ErrorMessage!, StringComparison.Ordinal);

        // The refusal came before the trainer factory and before the loader.
        Assert.Equal(0, factoryCalls);
        Assert.Empty(leaseRequests);
    }

    /// <summary>
    /// A matching profile passes the comparison: the run goes further and stops
    /// later for a reason of its own that is not connected with the identity of the profile. This is precisely
    /// the proof that the rule does not break the lawful path.
    /// </summary>
    [Fact]
    public void CompatibilityKeyWithMatchingPreparationProfile_PassesProfileIdentity()
    {
        // The caller's key with a part of its own and a full matching profile.
        var result = RunWithCompatibilityKey(
            "match",
            "translation-dpo-fixture-key." + ExpectedVocabSegment + "." +
            ExpectedContextSegment + "." + ExpectedPreparationVersionSegment,
            out var factoryCalls,
            out var leaseRequests);

        // The comparison of the profile is passed: neither of its two refusal codes is there.
        AssertNoPreparationProfileRefusal(result);

        // The run stopped later for a reason of its own and not because of the profile: the model was not
        // created and the permit to change the model was not taken, so there is no training
        // here in any form.
        Assert.False(result.IsSuccess);
        Assert.Equal(0, factoryCalls);
        Assert.Empty(leaseRequests);
    }

    /// <summary>
    /// The radius of the rule is proven and not promised: with the repository checkpoint
    /// context switched off nothing is loaded and no identity
    /// is declared, so a refusal for the profile does not arise even with a key that
    /// with the context switched on would cause the refusal.
    /// </summary>
    [Fact]
    public void DisabledRepositoryOwnedModelCheckpointContext_RaisesNoPreparationProfileRefusal()
    {
        // The key without a profile is one and the same in both runs. The difference between them
        // is exactly one: the repository checkpoint context is switched on or switched off.
        // Therefore the difference in the outcome proves precisely the radius of the rule and does not
        // rest on suppositions about where the switched-off path goes.
        const string keyWithoutProfile = "translation-dpo-fixture-key";
        var dpoContext = CreateRepositoryOwnedDpoDatasetContext("radius");
        var modelContext = CreateRepositoryOwnedModelCheckpointContext(
            dpoContext,
            "radius",
            keyWithoutProfile);
        var enabledFactoryCalls = 0;
        var disabledFactoryCalls = 0;
        var enabledBroker = new RecordingRefusingLeaseBroker();
        var disabledBroker = new RecordingRefusingLeaseBroker();

        // The control run: the context is switched on, there is no profile in the key, so a refusal
        // for the profile must be there.
        var enabled = TranslationDpoTrainEvaluateRunner.Run(
            GetRepoSeedDataPath(),
            () => CountedTinyModel(ref enabledFactoryCalls),
            () => CountedTinyModel(ref enabledFactoryCalls),
            () => CountedTinyModel(ref enabledFactoryCalls),
            enabledBroker,
            BuildOptions(
                Path.Combine(_tempRoot, "reports", "radius-enabled.json"),
                Path.Combine(_tempRoot, "radius-enabled-checkpoints"),
                dpoContext,
                modelContext));

        // The run under check: the same set of pairs, the same corpus, the same preparation
        // settings, but the checkpoint context is switched off.
        var disabled = TranslationDpoTrainEvaluateRunner.Run(
            GetRepoSeedDataPath(),
            () => CountedTinyModel(ref disabledFactoryCalls),
            () => CountedTinyModel(ref disabledFactoryCalls),
            () => CountedTinyModel(ref disabledFactoryCalls),
            disabledBroker,
            BuildOptions(
                Path.Combine(_tempRoot, "reports", "radius-disabled.json"),
                Path.Combine(_tempRoot, "radius-disabled-checkpoints"),
                dpoContext,
                repositoryOwnedModelCheckpointContext: null));

        // With the context switched on the refusal for the profile is there, and it is precisely for the absence.
        Assert.False(enabled.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .CompatibilityKeyPreparationProfileRequiredErrorCode,
            enabled.ErrorCode);

        // With the context switched off the same refusal is not there at all: the radius of the rule
        // is limited to the path on which the repository checkpoint takes part.
        AssertNoPreparationProfileRefusal(disabled);

        // There is no training in either of the two runs: the model was not created and
        // the permit to change the model was not requested.
        Assert.Equal(0, enabledFactoryCalls);
        Assert.Equal(0, disabledFactoryCalls);
        Assert.Empty(enabledBroker.RequestedTrainingRunIds);
        Assert.Empty(disabledBroker.RequestedTrainingRunIds);
    }

    /// <summary>
    /// The profile is looked for as a set of segments in any place of the key, so
    /// the caller keeps the key parts of its own. Both extreme positions
    /// are checked: the profile before the caller's part and after it.
    /// </summary>
    [Fact]
    public void PreparationProfileSegments_AreFoundAtAnyPositionInTheCompatibilityKey()
    {
        // The profile stands first, the caller's part last.
        var profileFirst = RunWithCompatibilityKey(
            "profile-first",
            ExpectedVocabSegment + "." + ExpectedContextSegment + "." +
            ExpectedPreparationVersionSegment + ".translation-dpo-fixture-key",
            out var profileFirstFactoryCalls,
            out _);

        // The profile stands last, the caller's part first.
        var profileLast = RunWithCompatibilityKey(
            "profile-last",
            "translation-dpo-fixture-key." + ExpectedPreparationVersionSegment +
            "." + ExpectedVocabSegment + "." + ExpectedContextSegment,
            out var profileLastFactoryCalls,
            out _);

        // Both positions pass the comparison: the position of the profile in the key has no significance.
        AssertNoPreparationProfileRefusal(profileFirst);
        AssertNoPreparationProfileRefusal(profileLast);

        // The model was not created in either of the two runs.
        Assert.Equal(0, profileFirstFactoryCalls);
        Assert.Equal(0, profileLastFactoryCalls);
    }

    // An assertion of a general kind: neither of the two refusal codes for the profile.
    private static void AssertNoPreparationProfileRefusal(
        OperationResult<TranslationDpoTrainEvaluateRunReport> result)
    {
        Assert.NotEqual(
            TranslationDpoTrainEvaluateRunner
                .CompatibilityKeyPreparationProfileRequiredErrorCode,
            result.ErrorCode);
        Assert.NotEqual(
            TranslationDpoTrainEvaluateRunner
                .CompatibilityKeyPreparationProfileMismatchErrorCode,
            result.ErrorCode);
    }

    /// <summary>
    /// One run with the repository contexts switched on and with a given compatibility
    /// key. The counter of the model factory calls and the list of the requested permits to
    /// change the model are given outside: they are precisely the seam without a model.
    /// </summary>
    private OperationResult<TranslationDpoTrainEvaluateRunReport>
        RunWithCompatibilityKey(
            string scope,
            string compatibilityKey,
            out int factoryCalls,
            out IReadOnlyList<string> leaseRequests)
    {
        var dpoContext = CreateRepositoryOwnedDpoDatasetContext(scope);
        var modelContext = CreateRepositoryOwnedModelCheckpointContext(
            dpoContext,
            scope,
            compatibilityKey);
        var calls = 0;
        var leaseBroker = new RecordingRefusingLeaseBroker();
        var outputPath = Path.Combine(_tempRoot, "reports", scope + ".json");

        var result = TranslationDpoTrainEvaluateRunner.Run(
            GetRepoSeedDataPath(),
            () => CountedTinyModel(ref calls),
            () => CountedTinyModel(ref calls),
            () => CountedTinyModel(ref calls),
            leaseBroker,
            BuildOptions(
                outputPath,
                Path.Combine(_tempRoot, scope + "-checkpoints"),
                dpoContext,
                modelContext));

        factoryCalls = calls;
        leaseRequests = leaseBroker.RequestedTrainingRunIds;
        return result;
    }

    // A model factory with a counter: creating a model is seeding a shape and not
    // training, and in these tests it must not happen at all.
    private static LlmModel CountedTinyModel(ref int calls)
    {
        calls++;
        return new LlmModel(BuildTinyConfig());
    }

    // The options of the run: the paths are outside the repository, the actual preparation is the standard one.
    private TranslationDpoTrainEvaluateRunnerOptions BuildOptions(
        string outputPath,
        string checkpointDirectory,
        TranslationRepositoryOwnedDpoDatasetContext?
            repositoryOwnedDpoDatasetContext,
        TranslationRepositoryOwnedModelCheckpointContext?
            repositoryOwnedModelCheckpointContext)
        => new(
            OutputPath: outputPath,
            CheckpointDirectory: checkpointDirectory,
            // The directory of the training data artifacts is not obliged to exist: the refusal
            // for the profile comes before the artifact is read.
            TrainingDataArtifactRoot: Path.Combine(
                _tempRoot,
                "training-data-artifacts",
                Guid.NewGuid().ToString("N")),
            TrainStep: 1,
            HeldOutEvaluationStep: 2,
            TokenizationSettings: BuildSettings(),
            ReproducibilityContext: BuildReproducibilityContext(),
            RepositoryOwnedDpoDatasetContext: repositoryOwnedDpoDatasetContext,
            RepositoryOwnedModelCheckpointContext:
                repositoryOwnedModelCheckpointContext);

    // The actually chosen preparation: the standard vocabulary and the standard window of the model,
    // the version of the representation is the default profile of the full material.
    private static TranslationDpoTokenizationSettings BuildSettings()
        => new(VocabSize: 512, ContextLength: 64);

    // A tiny configuration of the model: the role of the model here is only to prove whether
    // it was created, so the sizes are minimal.
    private static ModelConfig BuildTinyConfig()
        => new()
        {
            VocabSize = 512,
            ContextLen = 64,
            HiddenDim = 16,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 32
        };

    // The server context of reproducibility: the same values as in the neighbouring
    // tests, otherwise the run would refuse earlier than the place of the comparison.
    private static DpoTrainingReproducibilityContext BuildReproducibilityContext()
        => DpoTrainingReproducibilityContext.CreateCurrent(
            123456789UL,
            new string('e', 64),
            new DpoTrainingSeededLoraTopology(2, 4f, 0f, ["q_proj", "v_proj"]),
            "translation.policy",
            "translation.reference",
            "translation.fresh-load");

    // The context of the repository set of preference pairs: it must be switched on,
    // because the checkpoint context without it is rejected earlier than the comparison.
    private TranslationRepositoryOwnedDpoDatasetContext
        CreateRepositoryOwnedDpoDatasetContext(string scope)
    {
        var address = RepositoryOwnedTrainingArtifactLayout.CreateDpoDatasetAddress(
            CreateRepositoryOwnedFixtureRoot(scope),
            "translation-domain",
            "dpo-train-evaluate",
            "v" + ComputeTextSha256(scope)[..12]);
        Assert.True(address.IsSuccess, address.ErrorMessage);
        return new TranslationRepositoryOwnedDpoDatasetContext(
            Enabled: true,
            Address: address.Value,
            RequestIdentity: CreateRepositoryOwnedDpoRequestIdentity(scope));
    }

    // The repository checkpoint context with a given compatibility key:
    // it is precisely this key that is the subject of the comparison.
    private TranslationRepositoryOwnedModelCheckpointContext
        CreateRepositoryOwnedModelCheckpointContext(
            TranslationRepositoryOwnedDpoDatasetContext dpoContext,
            string scope,
            string compatibilityKey)
    {
        var dpoAddress = dpoContext.Address!;
        var request = new TranslationRepositoryOwnedModelCheckpointRequest(
            Address: new TranslationRepositoryOwnedModelCheckpointAddress(
                dpoAddress.RepositoryRoot,
                dpoAddress.DomainSlug,
                dpoAddress.DesignPatternSlug,
                "translation-policy-" + ComputeTextSha256("model-" + scope)[..12],
                "v" + ComputeTextSha256("model-version-" + scope)[..12]),
            RuntimeCompatibility: new RepositoryOwnedModelRuntimeCompatibility(
                ConfigSha256: ComputeTextSha256("model-config-" + scope),
                TopologySha256: ComputeTextSha256("model-topology-" + scope),
                TokenizerSha256: ComputeTextSha256("model-tokenizer-" + scope),
                TrainerSha256: ComputeTextSha256("model-trainer-" + scope),
                SchemaSha256: ComputeTextSha256("model-schema-" + scope),
                CompatibilityKey: compatibilityKey),
            AllowColdStart: false,
            ColdStartReason: null,
            ProvenanceRefs:
            [
                "translation-dpo-composition-profile-" +
                ComputeTextSha256("provenance-" + scope)[..16]
            ]);

        // The claim must be correct in form: otherwise the run would refuse on
        // the check of the context and not on the comparison of the profile, and the subject would be replaced.
        var validation = request.Validate();
        Assert.True(validation.IsSuccess, validation.ErrorMessage);
        return new TranslationRepositoryOwnedModelCheckpointContext(
            Enabled: true,
            Request: request);
    }

    // The identity of the request for the set of pairs: the same values as in the neighbouring tests.
    private static RepositoryOwnedDpoDatasetRequestIdentity
        CreateRepositoryOwnedDpoRequestIdentity(string scope)
    {
        var identity = RepositoryOwnedDpoDatasetManifestSealer
            .CreateRequestIdentity(
                [ComputeTextSha256("paid-reference-" + scope)],
                new RepositoryOwnedDpoOpenTeacherIdentity(
                    OpenWeightTeacherFamily.Qwen.ToString(),
                    "qwen-test:9b",
                    new string('c', 64),
                    LegalTrainingTeacherAdmissionAuthority
                        .OllamaModelLayerSha256DigestKind,
                    new string('d', 64)),
                new RepositoryOwnedDpoGenerationPolicyIdentity(
                    "translation-dpo-train-evaluate",
                    "v1",
                    ComputeTextSha256("generation-policy-" + scope)),
                new RepositoryOwnedDpoCreatorIdentity(
                    "translation-dpo-train-evaluate",
                    "v1",
                    ComputeTextSha256("creator-policy-" + scope)));
        Assert.True(identity.IsSuccess, identity.ErrorMessage);
        return identity.Value!;
    }

    // A repository fixture: a directory that the layout of artifacts recognises
    // as the root of a repository. The real repository of the project is not touched here.
    private string CreateRepositoryOwnedFixtureRoot(string scope)
    {
        var root = Path.Combine(
            _tempRoot,
            "repository-owned-fixtures",
            scope + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, "14.ContinuousLearning"));
        Directory.CreateDirectory(Path.Combine(root, "11.DPO"));
        File.WriteAllText(
            Path.Combine(root, "LlmFromScratch.sln"),
            "repository-owned test fixture\n",
            Utf8NoBom);
        return root;
    }

    // The fingerprint of a string: in the same way as the neighbouring tests do it.
    private static string ComputeTextSha256(string value)
        => Convert.ToHexString(SHA256.HashData(Utf8NoBom.GetBytes(value)))
            .ToLowerInvariant();

    // The path of the training corpus in the repository.
    private static string GetRepoSeedDataPath()
        => Path.Combine(GetRepoRoot(), "27.TranslationDomain", "SeedData", SeedFileName);

    // The root of the repository is looked for by the solution file upwards from the build directory.
    private static string GetRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root with LlmFromScratch.sln was not found above the test base directory.");
    }

    /// <summary>
    /// A lease broker that records the request for a permit to change the model and
    /// always refuses. The record proves how far the run got; the refusal
    /// guarantees that not a single training step will be performed.
    /// </summary>
    private sealed class RecordingRefusingLeaseBroker
        : IServerOwnedDpoTrainingLeaseBroker
    {
        private readonly List<string> _requestedTrainingRunIds = [];

        // The list of the requested permits: an empty one means that the trainer was not reached.
        public IReadOnlyList<string> RequestedTrainingRunIds
            => _requestedTrainingRunIds;

        public OperationResult<ServerOwnedLegalTrainingTeacherAdmissionLease>
            AcquireTranslationTrainingLease(
                DpoTrainingContentBatch trainingContent,
                string trainingRunId)
        {
            // The request is recorded before the refusal: this is precisely the seam that proves the path.
            _requestedTrainingRunIds.Add(trainingRunId);
            return OperationResult<ServerOwnedLegalTrainingTeacherAdmissionLease>
                .Fail(
                    "Эта проверка намеренно отказывает в праве на изменение модели: её предмет — тождество профиля подготовки, а не обучение.",
                    "TEST_TRAINING_LEASE_REFUSED_BY_DESIGN");
        }
    }
}
