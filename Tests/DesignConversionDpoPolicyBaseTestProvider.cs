// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using DesignConversionDomain;
using TensorCore.Init;
using TransformerModel;
using TransformerModel.Config;

internal sealed class DesignConversionDpoPolicyBaseTestProvider
    : IDesignConversionDpoPolicyContinuationProvider
{
    private const string ProviderKind = "test_in_memory";
    private const string ConfigurationKind = "test.non_default.policy.v2";
    private const string BaseModelId = "test-org/non-default-policy";
    private const string BaseRevision = "revision-v1";
    internal const ulong CurrentRootInitializationSeed = 0UL;
    internal const string CurrentTrainingConfigurationFingerprint =
        "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private readonly Func<DesignConversionDpoPolicyBaseModelSet,
        OperationResult<DesignConversionDpoPolicyBaseModelSet>>? _transform;

    public int InvocationCount { get; private set; }
    public int ContinuationInvocationCount { get; private set; }
    public DesignConversionDpoPolicyBaseModelSet? LastModelSet { get; private set; }

    public DesignConversionDpoPolicyBaseTestProvider(
        Func<DesignConversionDpoPolicyBaseModelSet,
            OperationResult<DesignConversionDpoPolicyBaseModelSet>>? transform = null)
    {
        _transform = transform;
    }

    public OperationResult<DesignConversionDpoPolicyBasePreparationDescriptor>
        DescribePreparation()
        => OperationResult<DesignConversionDpoPolicyBasePreparationDescriptor>.Ok(
            new DesignConversionDpoPolicyBasePreparationDescriptor(
                CreateIdentity(),
                CreateConfig()));

    public Task<OperationResult<DesignConversionDpoPolicyBaseModelSet>> CreateModelSetAsync(
        CancellationToken cancellationToken)
    {
        InvocationCount++;
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(OperationResult<DesignConversionDpoPolicyBaseModelSet>.Fail(
                "Test provider cancelled.",
                "CANCELLED"));
        }

        var config = CreateConfig();
        // The base weights of the DPO provider must depend only on the published
        // root seed, not on which LlmModel instances neighbouring tests have already built.
        using var deterministicInitialization =
            Initializers.UseDeterministicSeed(CurrentRootInitializationSeed);
        var policy = new LlmModel(config);
        var reference = new LlmModel(config);
        var freshLoadTarget = new LlmModel(config);
        CopyParameters(policy, reference);
        CopyParameters(policy, freshLoadTarget);

        var modelSet = new DesignConversionDpoPolicyBaseModelSet(
            CreateIdentity(),
            policy,
            reference,
            freshLoadTarget)
        {
            RandomContext = CreateCurrentRandomContext()
        };
        LastModelSet = modelSet;
        return Task.FromResult(_transform?.Invoke(modelSet) ??
            OperationResult<DesignConversionDpoPolicyBaseModelSet>.Ok(modelSet));
    }

    public Task<OperationResult<DesignConversionDpoPolicyBaseModelSet>>
        CreateModelSetAsync(
            DesignConversionDpoPolicyBasePreparationDescriptor preparation,
            CancellationToken cancellationToken)
        => PreparationMatches(preparation)
            ? CreateModelSetAsync(cancellationToken)
            : Task.FromResult(OperationResult<DesignConversionDpoPolicyBaseModelSet>.Fail(
                "Test provider preparation descriptor mismatch.",
                IDesignConversionDpoPolicyBaseProvider.PreparationDescriptorUnavailableErrorCode));

    // A separate counter of verification calls: the existing counter of calls to
    // the provider is not touched, otherwise the assertions "exactly one call" and
    // "zero calls" would become false.
    public int VerificationInvocationCount { get; private set; }

    // The verification set for proving that the continuation is unchanged: three
    // independent models by role with the same seeding of the canonical topology
    // with which the bridge's private method built the models before the transfer.
    public Task<OperationResult<DesignConversionDpoPolicyBaseModelSet>>
        CreateContinuationVerificationModelSetAsync(
            ModelConfig config,
            DesignConversionDpoPolicyRandomContext randomContext,
            CancellationToken cancellationToken)
    {
        VerificationInvocationCount++;
        // We honour cancellation before any work on the models.
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(
                OperationResult<DesignConversionDpoPolicyBaseModelSet>.Fail(
                    "Test provider verification model set cancelled.",
                    "CANCELLED"));
        }

        // Each model gets its own role, so their topology seeding is
        // different, while the configuration is one, passed by the bridge.
        var policy = CreateVerificationModel(
            config,
            randomContext,
            DesignConversionDpoPolicyModelRole.Policy);
        var reference = CreateVerificationModel(
            config,
            randomContext,
            DesignConversionDpoPolicyModelRole.Reference);
        var freshLoadTarget = CreateVerificationModel(
            config,
            randomContext,
            DesignConversionDpoPolicyModelRole.FreshLoad);
        // The verification set does not go through the conversion of the set of trainable
        // models and is not written to the last set: it is expendable.
        return Task.FromResult(
            OperationResult<DesignConversionDpoPolicyBaseModelSet>.Ok(
                new DesignConversionDpoPolicyBaseModelSet(
                    CreateIdentity(),
                    policy,
                    reference,
                    freshLoadTarget)
                {
                    RandomContext = randomContext
                }));
    }

    // One verification model is built from the passed configuration and the seeding by role.
    private static LlmModel CreateVerificationModel(
        ModelConfig config,
        DesignConversionDpoPolicyRandomContext randomContext,
        DesignConversionDpoPolicyModelRole role)
    {
        var model = new LlmModel(
            DesignConversionDpoPolicyBaseMetadata.CopyConfig(config));
        DesignConversionDpoPolicyBaseMetadata.AttachSeededCanonicalLoraTopology(
            model,
            randomContext,
            role);
        return model;
    }

    public async Task<OperationResult<DesignConversionDpoPolicyBaseModelSet>>
        CreateContinuedModelSetAsync(
            DesignConversionDpoPolicyContinuationRequest continuationRequest,
            CancellationToken cancellationToken)
    {
        ContinuationInvocationCount++;

        var identity = CreateIdentity();
        var delegateResult = DesignConversionCheckpointBackedDpoPolicyBaseProvider
            .CreateTrustedWithOptions(
                new FailClosedColdCheckpointSource(),
                CreateConfig(),
                identity,
                CreateCurrentProviderOptions());
        if (!delegateResult.IsSuccess)
        {
            return OperationResult<DesignConversionDpoPolicyBaseModelSet>.Fail(
                delegateResult.ErrorMessage,
                delegateResult.ErrorCode);
        }

        var continued = await delegateResult.Value!.CreateContinuedModelSetAsync(
            continuationRequest,
            cancellationToken);
        if (!continued.IsSuccess || continued.Value is null)
            return continued;

        LastModelSet = continued.Value;
        return _transform?.Invoke(continued.Value) ??
            OperationResult<DesignConversionDpoPolicyBaseModelSet>.Ok(continued.Value);
    }

    public Task<OperationResult<DesignConversionDpoPolicyBaseModelSet>>
        CreateContinuedModelSetAsync(
            DesignConversionDpoPolicyBasePreparationDescriptor preparation,
            DesignConversionDpoPolicyContinuationRequest continuationRequest,
            CancellationToken cancellationToken)
        => PreparationMatches(preparation)
            ? CreateContinuedModelSetAsync(continuationRequest, cancellationToken)
            : Task.FromResult(OperationResult<DesignConversionDpoPolicyBaseModelSet>.Fail(
                "Test provider preparation descriptor mismatch.",
                IDesignConversionDpoPolicyBaseProvider.PreparationDescriptorUnavailableErrorCode));

    private static bool PreparationMatches(
        DesignConversionDpoPolicyBasePreparationDescriptor? preparation)
        => preparation is not null &&
           string.IsNullOrEmpty(preparation.ProviderBindingRef) &&
           preparation.ProviderBindingGeneration == 0 &&
           preparation.ToIdentity() == CreateIdentity() &&
           string.Equals(
               preparation.ConfigSha256,
               DesignConversionDpoPolicyBaseMetadata.ComputeConfigSha256(CreateConfig()),
               StringComparison.Ordinal);

    public static ModelConfig CreateConfig()
        => new()
        {
            VocabSize = 300,
            ContextLen = 17,
            HiddenDim = 12,
            NumLayers = 1,
            NumHeads = 3,
            NumKvHeads = 1,
            FfnHiddenDim = 20,
            RopeTheta = 7_777f,
            RmsNormEps = 2e-5f
        };

    internal static DesignConversionDpoPolicyBaseProviderOptions
        CreateCurrentProviderOptions()
        => new(
            CurrentRootInitializationSeed,
            CurrentTrainingConfigurationFingerprint);

    internal static DesignConversionDpoPolicyRandomContext
        CreateCurrentRandomContext()
        => DesignConversionDpoPolicyRandomContextContract.CreateCurrent(
            CurrentRootInitializationSeed,
            CurrentTrainingConfigurationFingerprint);

    public static void CopyParameters(LlmModel source, LlmModel destination)
    {
        var sourceEntries = source.GetCheckpointParameterEntries();
        var destinationEntries = destination.GetCheckpointParameterEntries();
        if (sourceEntries.Count != destinationEntries.Count)
            throw new InvalidOperationException("Test model parameter counts differ.");

        for (var index = 0; index < sourceEntries.Count; index++)
            sourceEntries[index].Parameter.Value.Data.CopyTo(destinationEntries[index].Parameter.Value.Data, 0);
    }

    private static string Hash(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static DesignConversionDpoPolicyBaseIdentity CreateIdentity()
        => new(
            ProviderKind,
            ConfigurationKind,
            BaseModelId,
            BaseRevision,
            Hash("independent-test-base-artifact-v1"));

    private sealed class FailClosedColdCheckpointSource
        : IDesignConversionDpoPolicyCheckpointSource
    {
        public Task<OperationResult<Stream>> OpenCheckpointSnapshotAsync(
            CancellationToken cancellationToken)
            => Task.FromResult(OperationResult<Stream>.Fail(
                "Test continuation delegate cold source must not be opened.",
                "TEST_CONTINUATION_DELEGATE_COLD_SOURCE_OPENED"));
    }
}
