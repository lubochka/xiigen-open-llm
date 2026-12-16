// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using LoRA;
using Microsoft.Win32.SafeHandles;
using OrchestratorModel.Logical;
using TensorCore.Layers;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using Domain = SemanticCompiler29.Domain;

public sealed partial class TeachingRegistryPersistenceTests
{
    [Theory]
    [InlineData("schema")]
    [InlineData("tokenizer-hash")]
    [InlineData("policy-hash")]
    [InlineData("runtime-hash")]
    [InlineData("replay-attestation")]
    [InlineData("executable-attestation")]
    [InlineData("unit-registration-order")]
    [InlineData("flow-registration-order")]
    [InlineData("knn-examples")]
    [InlineData("knn-corpus-hash")]
    [InlineData("schema-v1")]
    public void ExecutableRestore_StrippedCurrentManifestFailsClosed(
        string strippedField)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(baseline.GeneratedCapabilities);
        var stripped = strippedField switch
        {
            "schema" => manifest with { SchemaVersion = null },
            "tokenizer-hash" => manifest with { TokenizerSha256 = null },
            "policy-hash" => manifest with { PolicyCheckpointSha256 = null },
            "runtime-hash" => manifest with
            {
                RuntimeProvenanceSha256 = null
            },
            "replay-attestation" => manifest with
            {
                ReplayAttestation = null
            },
            "executable-attestation" => manifest with
            {
                ExecutableManifestAttestation = null
            },
            "unit-registration-order" => manifest with
            {
                UnitRegistrationOrder = null
            },
            "flow-registration-order" => manifest with
            {
                FlowRegistrationOrder = null
            },
            "knn-examples" => manifest with { KnnExamples = null },
            "knn-corpus-hash" => manifest with
            {
                KnnCorpusSha256 = null
            },
            "schema-v1" => manifest with { SchemaVersion = 1 },
            _ => throw new InvalidOperationException()
        };
        var snapshot = baseline with
        {
            GeneratedCapabilities = [stripped]
        };
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            flows);

        Assert.False(result.IsSuccess);
        var expectedErrorCode = strippedField switch
        {
            "unit-registration-order" => "GENERATED_CAPABILITY_RESTORE_INVALID",
            "flow-registration-order" =>
                "GENERATED_CAPABILITY_FLOW_MANIFEST_NOT_FOUND",
            "knn-examples" or "knn-corpus-hash" =>
                "GENERATED_CAPABILITY_MANIFEST_INVALID",
            _ => TeachingRegistryPersistence
                .GeneratedCapabilityExecutableManifestInvalidErrorCode
        };
        Assert.Equal(
            expectedErrorCode,
            result.ErrorCode);
        Assert.Empty(units.ListDescriptors());
        Assert.Empty(flows.ListDescriptors());
    }

    [Fact]
    public void KnnCorpusProjector_DuplicateExampleIdsFailClosed()
    {
        var projection = GeneratedCapabilityKnnCorpusProjector.Project(
            [
                new GeneratedCapabilityKnnExample(
                    "duplicate-example",
                    "first training row",
                    "FIRST",
                    ["IMPLEMENT"],
                    ["software-development"]),
                new GeneratedCapabilityKnnExample(
                    "duplicate-example",
                    "second training row",
                    "SECOND",
                    ["VERIFY"],
                    ["software-development"])
            ]);

        Assert.False(projection.IsSuccess);
        Assert.Equal(
            GeneratedCapabilityKnnCorpusProjector.InvalidErrorCode,
            projection.ErrorCode);
    }

    [Fact]
    public void ExecutableV2_EmptyPredicateIdsCannotBeProjectedOrRestored()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(baseline.GeneratedCapabilities) with
        {
            PredicateIds = []
        };

        var projection = GeneratedCapabilityExecutableManifestProjector
            .ProjectSha256(
                manifest,
                manifest.TokenizerSha256,
                manifest.PolicyCheckpointSha256);
        Assert.False(projection.IsSuccess);

        var snapshot = baseline with
        {
            Flows = [BuildFlowEntry(manifest.FlowId, manifest, 3)],
            GeneratedCapabilities = [manifest]
        };
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();

        var restore = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            flows);

        Assert.False(restore.IsSuccess);
        Assert.Equal(
            TeachingRegistryPersistence
                .GeneratedCapabilityExecutableManifestInvalidErrorCode,
            restore.ErrorCode);
        Assert.Empty(units.ListDescriptors());
        Assert.Empty(flows.ListDescriptors());
    }

    [Fact]
    public void ExecutableRestore_FlowDomainTagsRequireExactOrdinalSequence()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = WithExecutableManifestAttestation(
            WithReplayAttestation(
                Assert.Single(baseline.GeneratedCapabilities) with
                {
                    DomainTags = ["software-development", "integration"]
                }));
        var nonExactBindings = new[]
        {
            new[] { "integration", "software-development" },
            new[] { " software-development", "integration" },
            new[] { "software-development", "integration", "integration" }
        };

        foreach (var domainTags in nonExactBindings)
        {
            var flowEntry = BuildFlowEntry(manifest.FlowId, manifest, 3) with
            {
                DomainTags = domainTags
            };
            var snapshot = baseline with
            {
                Flows = [flowEntry],
                GeneratedCapabilities = [manifest]
            };
            var units = new InMemoryLogicalUnitRegistry();
            var flows = new InMemoryLogicalFlowRegistry();

            var restore = LoadExecutableIntoRegistries(
                snapshot,
                BuildTopologyWithSubPhase41(),
                units,
                flows);

            Assert.False(restore.IsSuccess);
            Assert.Empty(units.ListDescriptors());
            Assert.Empty(flows.ListDescriptors());
        }
    }

    [Fact]
    public void ExecutableRestore_FactoryUsesManifestOwnedSignedDomainTags()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var restore = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            flows);
        Assert.True(restore.IsSuccess, restore.ErrorMessage);

        snapshot.Flows[0].DomainTags[0] = "tampered-after-restore";
        Assert.Equal(
            manifest.DomainTags,
            Assert.Single(flows.ListDescriptors()).DomainTags);

        var binding = flows.ResolveBindingBySubPhase(
            manifest.SubPhaseId,
            new LogicalFlowFactoryRequest(
                "manifest-owned-domain-tags",
                new LogicalExecutionFlags
                {
                    UseLearnedUnitWhenAvailable = false
                },
                units,
                new Dictionary<string, object>()));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);
        var domainTagsField = binding.Value!.Flow.GetType().GetField(
            "_domainTags",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        Assert.NotNull(domainTagsField);
        Assert.Equal(
            manifest.DomainTags,
            Assert.IsType<string[]>(
                domainTagsField.GetValue(binding.Value.Flow)));
    }

    [Theory]
    [InlineData("unit-id")]
    [InlineData("flow-id")]
    [InlineData("trust-state")]
    [InlineData("version")]
    [InlineData("training-text")]
    [InlineData("output-text")]
    [InlineData("predicate-ids")]
    [InlineData("domain-tags")]
    [InlineData("original-prompt")]
    [InlineData("created-at")]
    [InlineData("unit-family")]
    [InlineData("model-config")]
    [InlineData("lora-config")]
    [InlineData("runtime-hash")]
    [InlineData("replay-binding")]
    [InlineData("knn-corpus")]
    public void ExecutableRestore_TamperedSignedManifestFailsBeforeMutation(
        string tamperedField)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(baseline.GeneratedCapabilities);
        var replay = Assert.IsType<
            LogicalCapabilityTrainingReplayAttestation>(
            manifest.ReplayAttestation);
        var tampered = tamperedField switch
        {
            "unit-id" => manifest with { UnitId = manifest.UnitId + "-tampered" },
            "flow-id" => manifest with { FlowId = manifest.FlowId + "-tampered" },
            "trust-state" => manifest with
            {
                TrustState = nameof(LogicalUnitTrustState.Candidate)
            },
            "version" => manifest with { Version = "9.9.9" },
            "training-text" => manifest with
            {
                TrainingText = manifest.TrainingText + " tampered"
            },
            "output-text" => manifest with
            {
                OutputText = manifest.OutputText + " tampered"
            },
            "predicate-ids" => manifest with
            {
                PredicateIds = [.. manifest.PredicateIds, "TAMPERED"]
            },
            "domain-tags" => manifest with
            {
                DomainTags = [.. manifest.DomainTags, "tampered"]
            },
            "original-prompt" => manifest with
            {
                OriginalPrompt = manifest.OriginalPrompt + " tampered"
            },
            "created-at" => manifest with
            {
                CreatedAtUtc = manifest.CreatedAtUtc.AddTicks(1)
            },
            "unit-family" => manifest with
            {
                UnitFamilyId = manifest.UnitFamilyId + "-tampered"
            },
            "model-config" => manifest with
            {
                ContextLen = manifest.ContextLen + 1
            },
            "lora-config" => manifest with
            {
                LoraAlpha = manifest.LoraAlpha + 1f
            },
            "runtime-hash" => manifest with
            {
                RuntimeProvenanceSha256 = new string('0', 64)
            },
            "replay-binding" => manifest with
            {
                ReplayAttestation = replay with
                {
                    SourceBindings =
                        new LogicalCapabilityTrainingSourceBindingComposite(
                            [new string('9', 64)])
                }
            },
            "knn-corpus" => manifest with
            {
                KnnExamples = manifest.KnnExamples!
                    .Select((example, index) => index == 0
                        ? new GeneratedCapabilityKnnExample(
                            example.ExampleId,
                            example.TrainingText,
                            example.OutputText + " tampered",
                            example.PredicateIds,
                            example.DomainTags)
                        : example)
                    .ToArray()
            },
            _ => throw new InvalidOperationException()
        };
        var snapshot = baseline with
        {
            GeneratedCapabilities = [tampered]
        };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        Assert.False(result.IsSuccess);
        Assert.Equal(default, result.Value);
        Assert.Equal(
            registries.UnitDescriptors,
            registries.Units.ListDescriptors());
        Assert.Equal(
            registries.FlowDescriptors,
            registries.Flows.ListDescriptors());
    }

    [Fact]
    public void ExecutableRestore_ValidHmacCannotAuthorizeDifferentKnnCorpus()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var hmacKey = Enumerable.Range(1, 32)
            .Select(static value => checked((byte)value))
            .ToArray();
        var signed = WithServerOwnedHmac(
            Assert.Single(baseline.GeneratedCapabilities),
            hmacKey);
        var changedExamples = signed.KnnExamples!
            .Select((example, index) => index == 0
                ? new GeneratedCapabilityKnnExample(
                    example.ExampleId,
                    example.TrainingText,
                    example.OutputText + " different corpus",
                    example.PredicateIds,
                    example.DomainTags)
                : example)
            .ToArray();
        var changedCorpus = GeneratedCapabilityKnnCorpusProjector.Project(
            changedExamples);
        Assert.True(changedCorpus.IsSuccess, changedCorpus.ErrorMessage);
        var differentCorpus = signed with
        {
            KnnExamples = changedCorpus.Value!.Examples,
            KnnCorpusSha256 = changedCorpus.Value.Sha256
        };
        var snapshot = baseline with
        {
            GeneratedCapabilities = [differentCorpus]
        };
        var verification =
            ServerOwnedLogicalCapabilityReplayVerificationComposition
                .CreateForTesting(_ => Convert.ToBase64String(hmacKey));
        Assert.True(verification.IsSuccess, verification.ErrorMessage);
        var signedDigest =
            GeneratedCapabilityExecutableManifestProjector.ProjectSha256(
                signed,
                signed.TokenizerSha256,
                signed.PolicyCheckpointSha256);
        Assert.True(signedDigest.IsSuccess, signedDigest.ErrorMessage);
        var validHmac = verification.Value!.VerifyExecutableManifest(
            signedDigest.Value!,
            signed.ReplayAttestation!,
            signed.ExecutableManifestAttestation!);
        Assert.True(validHmac.IsSuccess && validHmac.Value);
        var registries = BuildRegistriesWithSentinels();

        var result = TeachingRegistryPersistence.LoadIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows,
            verification.Value!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            TeachingRegistryPersistence
                .GeneratedCapabilityReplayAttestationInvalidErrorCode,
            result.ErrorCode);
        Assert.Equal(
            registries.UnitDescriptors,
            registries.Units.ListDescriptors());
        Assert.Equal(
            registries.FlowDescriptors,
            registries.Flows.ListDescriptors());
    }

    [Fact]
    public void ManifestWrite_EscapeHeavyAggregateFailsBeforePayloadAllocation()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var manifest = Assert.Single(
            BuildValidTrustStateSnapshot(artifacts).GeneratedCapabilities)
            with
            {
                TrainingText = new string('"', 220_000),
                OutputText = new string('"', 220_000),
                OriginalPrompt = new string('"', 220_000)
            };
        using var destination = new MemoryStream();
        var payloadAllocated = false;
        TeachingRegistryPersistence
            .ManifestPayloadAllocationObserverForTesting =
                () => payloadAllocated = true;
        try
        {
            Assert.Throws<InvalidOperationException>(() =>
                TeachingRegistryPersistence.WriteGeneratedCapabilityManifest(
                    manifest,
                    destination));
        }
        finally
        {
            TeachingRegistryPersistence
                .ManifestPayloadAllocationObserverForTesting = null;
        }

        Assert.False(payloadAllocated);
        Assert.Equal(0, destination.Length);
    }

    [Theory]
    [InlineData("token-count")]
    [InlineData("depth")]
    public void ManifestInventory_ComplexityPreflightRunsBeforeFullPayloadAllocation(
        string complexityKind)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var root = Path.Combine(
            Path.GetTempPath(),
            $"manifest-complexity-preflight-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var manifestPath = Path.Combine(
            root,
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var payload = complexityKind switch
        {
            "token-count" => string.Concat(
                "[",
                string.Join(",", Enumerable.Repeat(
                    "0",
                    TeachingRegistryPersistence
                        .MaximumManifestJsonTokenCount)),
                "]"),
            "depth" => string.Concat(
                new string('[', TeachingRegistryPersistence
                    .MaximumManifestJsonDepth + 1),
                "0",
                new string(']', TeachingRegistryPersistence
                    .MaximumManifestJsonDepth + 1)),
            _ => throw new InvalidOperationException()
        };
        File.WriteAllText(manifestPath, payload);
        var payloadAllocated = false;
        var previousObserver = TeachingRegistryPersistence
            .ManifestReadPayloadAllocationObserverForTesting;
        TeachingRegistryPersistence
            .ManifestReadPayloadAllocationObserverForTesting =
                () => payloadAllocated = true;
        try
        {
            var inventory = TeachingRegistryPersistence
                .ReadGeneratedCapabilityManifestInventory(root);

            Assert.False(inventory.IsSuccess);
            Assert.Equal(
                "GENERATED_CAPABILITY_MANIFEST_TOO_LARGE",
                inventory.ErrorCode);
            Assert.False(payloadAllocated);
        }
        finally
        {
            TeachingRegistryPersistence
                .ManifestReadPayloadAllocationObserverForTesting =
                    previousObserver;
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void LegacySchemaV1ManifestIsInventoryOnly()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var legacy = Assert.Single(baseline.GeneratedCapabilities) with
        {
            SchemaVersion = 1,
            UnitRegistrationOrder = null,
            FlowRegistrationOrder = null,
            ExecutableManifestAttestation = null
        };
        var save = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            legacy,
            Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence
                    .GeneratedCapabilityManifestFileName));
        Assert.True(save.IsSuccess, save.ErrorMessage);

        var inventory =
            TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(
                artifacts.Root);
        Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
        Assert.Equal(1, Assert.Single(inventory.Value!.Sources).Manifest.SchemaVersion);

        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var load = LoadExecutableIntoRegistries(
            baseline with { GeneratedCapabilities = [legacy] },
            BuildTopologyWithSubPhase41(),
            units,
            flows);
        Assert.False(load.IsSuccess);
        Assert.Empty(units.ListDescriptors());
        Assert.Empty(flows.ListDescriptors());
    }

    [Fact]
    public void ExecutableRestore_PublicDummyVerifierCannotMintOrEnter()
    {
        var dummy = new PublicDummyReplayAuthority();
        Assert.False(
            typeof(ILogicalCapabilityReplayVerificationIssuer)
                .IsAssignableFrom(dummy.GetType()));
        Assert.DoesNotContain(
            typeof(LogicalCapabilityReplayVerificationCapability)
                .GetMethods(System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Static),
            method => string.Equals(
                method.Name,
                "Issue",
                StringComparison.Ordinal));

        var executableOverloads = typeof(TeachingRegistryPersistence)
            .GetMethods(System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Static)
            .Where(static method =>
                method.Name is "LoadIntoRegistries" or
                    "LoadIntoRegistriesFromHeldArtifacts")
            .Where(static method => method.GetParameters().Any(parameter =>
                parameter.ParameterType ==
                    typeof(LogicalCapabilityReplayVerificationCapability)))
            .ToArray();
        Assert.NotEmpty(executableOverloads);
        Assert.All(executableOverloads, static method =>
            Assert.Equal(
                typeof(LogicalCapabilityReplayVerificationCapability),
                method.GetParameters()[^1].ParameterType));
        Assert.DoesNotContain(
            typeof(TeachingRegistryPersistence)
                .GetMethods(System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Static)
                .Where(static method =>
                    method.Name is "LoadIntoRegistries" or
                        "LoadIntoRegistriesFromHeldArtifacts")
                .SelectMany(static method => method.GetParameters()),
            parameter =>
                parameter.ParameterType == dummy.GetType() ||
                parameter.ParameterType ==
                    typeof(ILogicalCapabilityReplayVerificationIssuer));
    }

    [Fact]
    public void ExecutableRestore_CurrentManifestWithoutCapabilityFailsClosed()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();

        var result = TeachingRegistryPersistence.LoadIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            flows);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            TeachingRegistryPersistence
                .GeneratedCapabilityReplayVerifierRequiredErrorCode,
            result.ErrorCode);
        Assert.Empty(units.ListDescriptors());
        Assert.Empty(flows.ListDescriptors());
    }

    [Fact]
    public void ExecutableManifestProjector_AggregatePayloadBeyondBudgetFailsClosed()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(baseline.GeneratedCapabilities) with
        {
            TrainingText = new string(
                'a',
                GeneratedCapabilityExecutableManifestProjector
                    .MaximumCanonicalPayloadBytes / 2),
            OutputText = new string(
                'b',
                GeneratedCapabilityExecutableManifestProjector
                    .MaximumCanonicalPayloadBytes / 2)
        };

        var result = GeneratedCapabilityExecutableManifestProjector
            .ProjectSha256(
                manifest,
                manifest.TokenizerSha256,
                manifest.PolicyCheckpointSha256);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            GeneratedCapabilityExecutableManifestProjector.InvalidErrorCode,
            result.ErrorCode);
    }

    private sealed class PublicDummyReplayAuthority
        : ILogicalCapabilityTrainingAdmissionAuthority
    {
        public OperationResult<bool> VerifyReplay(
            LogicalCapabilityTrainingReplayAttestation attestation)
            => OperationResult<bool>.Ok(true);

        public OperationResult<ILogicalCapabilityTrainingAdmissionLease>
            AcquireTrainingLease(
                LogicalCapabilityTrainingAdmissionBatch batch)
            => OperationResult<ILogicalCapabilityTrainingAdmissionLease>.Fail(
                "Unavailable.",
                "UNAVAILABLE");
    }

    [Fact]
    public void ManifestFileDispositionInfo_UsesOneByteNativeBoolean()
    {
        var dispositionType = typeof(TeachingRegistryPersistence)
            .GetNestedType(
                "FileDispositionInformation",
                System.Reflection.BindingFlags.NonPublic);

        Assert.NotNull(dispositionType);
        Assert.Equal(1, Marshal.SizeOf(dispositionType!));
    }

    [Fact]
    public void ManifestIdentityCustody_CapabilityContractPublishesOrFailsBeforeMutation()
    {
        const string expectedCode =
            "GENERATED_CAPABILITY_MANIFEST_WINDOWS_IDENTITY_CUSTODY_REQUIRED";
        // The error code is left as the historical one, so that old logs and parsing rules
        // do not break. Now it means not "Windows is mandatory"
        // but "this platform cannot safely retain the identity of the manifest".
        Assert.Equal(
            expectedCode,
            TeachingRegistryPersistence
                .GeneratedCapabilityManifestIdentityCustodyRequiredErrorCode);

        var root = Path.Combine(
            Path.GetTempPath(),
            $"manifest-platform-custody-{Guid.NewGuid():N}");
        var saveRoot = Path.Combine(root, "save-must-not-exist");
        var savePath = Path.Combine(
            saveRoot,
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var inventoryRoot = Path.Combine(root, "inventory");
        try
        {
            var expectedManifest =
                BuildInventoryManifest("platform-save-unit", "PLAN", "4.1");
            var save = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                expectedManifest,
                savePath);
            // We branch by the real capability of the platform and not by the name of the OS:
            // Windows and Linux x64 must prove a safe publication,
            // the other platforms must refuse before the directory is created.
            if (LogicalCapabilityFileCustody.IsCurrentPlatformSupported)
            {
                Assert.True(save.IsSuccess, save.ErrorMessage);
                Assert.Equal(Path.GetFullPath(savePath), save.Value);
                Assert.True(File.Exists(savePath));

                var savedInventory = TeachingRegistryPersistence
                    .ReadGeneratedCapabilityManifestInventory(saveRoot);
                Assert.True(savedInventory.IsSuccess, savedInventory.ErrorMessage);
                var savedSource = Assert.Single(savedInventory.Value!.Sources);
                // A comparison of the whole manifest protects all the meaningful fields of the capability's
                // passport and not only the name of the training block.
                Assert.Equivalent(expectedManifest, savedSource.Manifest, strict: true);
                Assert.Equal(Path.GetFullPath(savePath), savedSource.CanonicalPath);
                return;
            }

            Assert.False(save.IsSuccess);
            Assert.Equal(expectedCode, save.ErrorCode);
            Assert.False(Directory.Exists(saveRoot));

            Directory.CreateDirectory(inventoryRoot);
            var inventoryPath = Path.Combine(
                inventoryRoot,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            using (var destination = File.Create(inventoryPath))
            {
                TeachingRegistryPersistence.WriteGeneratedCapabilityManifest(
                    BuildInventoryManifest(
                        "platform-inventory-unit",
                        "PLAN",
                        "4.1"),
                    destination);
            }

            var inventory = TeachingRegistryPersistence
                .ReadGeneratedCapabilityManifestInventory(inventoryRoot);
            Assert.False(inventory.IsSuccess);
            Assert.Equal(expectedCode, inventory.ErrorCode);

            var capture = TeachingRegistryPersistence.Capture(
                "platform-custody-bundle",
                1,
                new InMemoryLogicalUnitRegistry(),
                new InMemoryLogicalFlowRegistry(),
                inventoryRoot);
            Assert.False(capture.IsSuccess);
            Assert.Equal(expectedCode, capture.ErrorCode);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ManifestWriteBounds_FailBeforeDestinationOrFilesystemMutation()
    {
        var root = Path.Combine(Path.GetTempPath(), $"manifest-write-bound-{Guid.NewGuid():N}");
        var invalidPath = Path.Combine(root, "invalid",
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var oversizedPath = Path.Combine(root, "oversized",
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var valid = BuildInventoryManifest("bounded-unit", "PLAN", "4.1");
        var invalid = valid with { UnitId = "" };
        var oversized = valid with { TrainingText = new string('"', 600_000) };
        using var destination = new MemoryStream([1, 2, 3, 4]);
        var originalLength = destination.Length;
        try
        {
            var invalidSave = TeachingRegistryPersistence
                .SaveGeneratedCapabilityManifest(invalid, invalidPath);
            var oversizedSave = TeachingRegistryPersistence
                .SaveGeneratedCapabilityManifest(oversized, oversizedPath);
            Assert.False(invalidSave.IsSuccess);
            Assert.False(oversizedSave.IsSuccess);
            Assert.Equal("GENERATED_CAPABILITY_MANIFEST_WRITE_FAILED",
                invalidSave.ErrorCode);
            Assert.Equal(invalidSave.ErrorCode, oversizedSave.ErrorCode);
            Assert.Throws<InvalidOperationException>(() =>
                TeachingRegistryPersistence.WriteGeneratedCapabilityManifest(
                    oversized, destination));
            Assert.Equal(originalLength, destination.Length);
            Assert.False(Directory.Exists(root));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void ManifestInventory_RejectsOversizeAndHeldInPlaceWriter()
    {
        if (!OperatingSystem.IsWindows()) return;
        var root = Path.Combine(Path.GetTempPath(), $"manifest-read-bound-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root,
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        try
        {
            File.WriteAllBytes(path,
                new byte[checked((int)TeachingRegistryPersistence.MaximumManifestBytes + 1)]);
            var oversized = TeachingRegistryPersistence
                .ReadGeneratedCapabilityManifestInventory(root);
            Assert.False(oversized.IsSuccess);

            File.Delete(path);
            using (var output = File.Create(path))
                TeachingRegistryPersistence.WriteGeneratedCapabilityManifest(
                    BuildInventoryManifest("writer-unit", "PLAN", "4.1"), output);
            using var writer = new FileStream(path, FileMode.Open,
                FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            var heldWriter = TeachingRegistryPersistence
                .ReadGeneratedCapabilityManifestInventory(root);
            Assert.False(heldWriter.IsSuccess);
            Assert.Equal("GENERATED_CAPABILITY_MANIFEST_READ_FAILED",
                heldWriter.ErrorCode);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
    [Fact]
    public void ManifestInventory_PathReplacementAfterReadFailsClosed()
    {
        if (!OperatingSystem.IsWindows()) return;
        var root = Path.Combine(Path.GetTempPath(), $"manifest-swap-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root,
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var prior = TeachingRegistryPersistence
            .ManifestAfterReadBeforeIdentityReopenObserverForTesting;
        try
        {
            var manifest = BuildInventoryManifest("swap-unit", "PLAN", "4.1");
            using (var destination = File.Create(path))
                TeachingRegistryPersistence.WriteGeneratedCapabilityManifest(
                    manifest, destination);
            var replacement = File.ReadAllBytes(path);
            var invoked = 0;
            TeachingRegistryPersistence
                .ManifestAfterReadBeforeIdentityReopenObserverForTesting = observed =>
                {
                    Assert.Equal(Path.GetFullPath(path), Path.GetFullPath(observed));
                    Interlocked.Increment(ref invoked);
                    File.Delete(observed);
                    File.WriteAllBytes(observed, replacement);
                };

            var inventory = TeachingRegistryPersistence
                .ReadGeneratedCapabilityManifestInventory(root);

            Assert.False(inventory.IsSuccess);
            Assert.Equal("GENERATED_CAPABILITY_MANIFEST_CHANGED_DURING_READ",
                inventory.ErrorCode);
            Assert.Equal(1, invoked);
        }
        finally
        {
            TeachingRegistryPersistence
                .ManifestAfterReadBeforeIdentityReopenObserverForTesting = prior;
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
    [Fact]
    public void SaveGeneratedCapabilityManifest_ExistingFinalPreservesBytes()
    {
        var root = Path.Combine(Path.GetTempPath(), $"f42-manifest-existing-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var sentinel = Encoding.UTF8.GetBytes("sentinel-existing-manifest");
        File.WriteAllBytes(path, sentinel);
        try
        {
            var result = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                BuildInventoryManifest("new-unit", "BUG", "4.1"),
                path);

            Assert.False(result.IsSuccess);
            Assert.Equal("GENERATED_CAPABILITY_MANIFEST_ALREADY_EXISTS", result.ErrorCode);
            Assert.Equal(sentinel, File.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveGeneratedCapabilityManifest_ConcurrentSamePathExactlyOnePublisher()
    {
        var root = Path.Combine(Path.GetTempPath(), $"f42-manifest-concurrent-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        using var gate = new ManualResetEventSlim(false);
        try
        {
            Task<OperationResult<string>> Publish(string unitId) => Task.Run(() =>
            {
                gate.Wait();
                return TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                    BuildInventoryManifest(unitId, "BUG", "4.1"),
                    path);
            });

            var first = Publish("publisher-one");
            var second = Publish("publisher-two");
            gate.Set();
            var results = await Task.WhenAll(first, second);

            Assert.Single(results, result => result.IsSuccess);
            Assert.Single(results, result =>
                !result.IsSuccess &&
                result.ErrorCode == "GENERATED_CAPABILITY_MANIFEST_ALREADY_EXISTS");
            using var stream = File.OpenRead(path);
            var manifest = JsonSerializer.Deserialize<GeneratedCapabilityCheckpointManifest>(stream);
            Assert.NotNull(manifest);
            Assert.Contains(manifest.UnitId, new[] { "publisher-one", "publisher-two" });
            Assert.Single(Directory.GetFiles(
                root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName,
                SearchOption.TopDirectoryOnly));
            Assert.Empty(Directory.GetFiles(root,
                $"{TeachingRegistryPersistence.GeneratedCapabilityManifestFileName}.tmp-*",
                SearchOption.TopDirectoryOnly));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SaveGeneratedCapabilityManifest_DestinationRaceDoesNotOverwriteOrLeakTemp()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var root = Path.Combine(Path.GetTempPath(),
            $"f42-manifest-handle-rename-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root,
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        var sentinel = Encoding.UTF8.GetBytes("foreign-winner");
        var prior = TeachingRegistryPersistence
            .ManifestBeforeHandleRenameObserverForTesting;
        try
        {
            TeachingRegistryPersistence
                .ManifestBeforeHandleRenameObserverForTesting =
                (_, canonicalPath) => File.WriteAllBytes(
                    canonicalPath, sentinel);

            var result = TeachingRegistryPersistence
                .SaveGeneratedCapabilityManifest(
                    BuildInventoryManifest("losing-publisher", "BUG", "4.1"),
                    path);

            Assert.False(result.IsSuccess);
            Assert.Equal(
                "GENERATED_CAPABILITY_MANIFEST_ALREADY_EXISTS",
                result.ErrorCode);
            Assert.Equal(sentinel, File.ReadAllBytes(path));
            Assert.Empty(Directory.GetFiles(root,
                $"{TeachingRegistryPersistence.GeneratedCapabilityManifestFileName}.tmp-*",
                SearchOption.TopDirectoryOnly));
        }
        finally
        {
            TeachingRegistryPersistence
                .ManifestBeforeHandleRenameObserverForTesting = prior;
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SaveGeneratedCapabilityManifest_RejectsAncestorReparseBeforeExternalMutation()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var fixtureRoot = Path.Combine(
            Path.GetTempPath(),
            $"manifest-publication-ancestor-reparse-{Guid.NewGuid():N}");
        var root = Path.Combine(fixtureRoot, "root");
        var outside = Path.Combine(fixtureRoot, "outside");
        var link = Path.Combine(root, "linked-ancestor");
        var outsideChild = Path.Combine(outside, "must-not-be-created");
        var path = Path.Combine(
            link,
            "must-not-be-created",
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        var linkMechanism = DirectoryLinkMechanism.None;
        try
        {
            linkMechanism = CreateDirectoryLinkOrFail(link, outside);

            var result = TeachingRegistryPersistence
                .SaveGeneratedCapabilityManifest(
                    BuildInventoryManifest("ancestor-reparse", "BUG", "4.1"),
                    path);

            Assert.False(result.IsSuccess);
            Assert.Equal(
                "GENERATED_CAPABILITY_MANIFEST_WRITE_FAILED",
                result.ErrorCode);
            Assert.False(Directory.Exists(outsideChild));
            Assert.Empty(Directory.GetFiles(outside, "*", SearchOption.AllDirectories));
        }
        finally
        {
            RemoveDirectoryLinkIfPresent(link, linkMechanism);
            if (Directory.Exists(fixtureRoot))
                Directory.Delete(fixtureRoot, recursive: true);
        }
    }

    [Fact]
    public void SaveGeneratedCapabilityManifest_HoldsDirectoryIdentityAcrossRenameRace()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var fixtureRoot = Path.Combine(
            Path.GetTempPath(),
            $"manifest-publication-directory-race-{Guid.NewGuid():N}");
        var intended = Path.Combine(fixtureRoot, "intended");
        var moved = Path.Combine(fixtureRoot, "moved-intended");
        var replacement = Path.Combine(fixtureRoot, "replacement");
        var path = Path.Combine(
            intended,
            TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
        Directory.CreateDirectory(intended);
        Directory.CreateDirectory(replacement);
        var prior = TeachingRegistryPersistence
            .ManifestBeforeHandleRenameObserverForTesting;
        var originalMoved = false;
        Exception? replacementFailure = null;
        try
        {
            TeachingRegistryPersistence
                .ManifestBeforeHandleRenameObserverForTesting = (_, _) =>
                {
                    try
                    {
                        Directory.Move(intended, moved);
                        originalMoved = true;
                        Directory.Move(replacement, intended);
                    }
                    catch (Exception exception)
                        when (exception is IOException or UnauthorizedAccessException)
                    {
                        replacementFailure = exception;
                    }
                };

            var result = TeachingRegistryPersistence
                .SaveGeneratedCapabilityManifest(
                    BuildInventoryManifest("directory-race", "BUG", "4.1"),
                    path);

            if (originalMoved)
            {
                Assert.False(result.IsSuccess);
                Assert.Equal(
                    "GENERATED_CAPABILITY_MANIFEST_WRITE_FAILED",
                    result.ErrorCode);
                Assert.False(File.Exists(path));
                Assert.Empty(Directory.GetFiles(
                    moved,
                    $"{TeachingRegistryPersistence.GeneratedCapabilityManifestFileName}.tmp-*",
                    SearchOption.TopDirectoryOnly));
            }
            else
            {
                Assert.NotNull(replacementFailure);
                Assert.True(result.IsSuccess, result.ErrorMessage);
                Assert.True(File.Exists(path));
            }
        }
        finally
        {
            TeachingRegistryPersistence
                .ManifestBeforeHandleRenameObserverForTesting = prior;
            if (Directory.Exists(fixtureRoot))
                Directory.Delete(fixtureRoot, recursive: true);
        }
    }

    [Fact]
    public void Capture_DuplicateUnitIdFailsDeterministicallyWithoutPathLeak()
    {
        static (string Code, string Message) RunFixture(bool reverse)
        {
            var root = Path.Combine(Path.GetTempPath(), $"f42-inventory-duplicate-{Guid.NewGuid():N}");
            try
            {
                var children = reverse ? new[] { "z", "a" } : new[] { "a", "z" };
                foreach (var child in children)
                {
                    var directory = Path.Combine(root, child);
                    Directory.CreateDirectory(directory);
                    File.WriteAllText(
                        Path.Combine(directory, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName),
                        JsonSerializer.Serialize(BuildInventoryManifest("duplicate-unit", "BUG", "4.1")));
                }

                var result = TeachingRegistryPersistence.Capture(
                    "duplicate-bundle",
                    1,
                    new InMemoryLogicalUnitRegistry(),
                    new InMemoryLogicalFlowRegistry(),
                    root);
                Assert.False(result.IsSuccess);
                Assert.DoesNotContain(root, result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
                return (result.ErrorCode, result.ErrorMessage);
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }

        var first = RunFixture(reverse: false);
        var second = RunFixture(reverse: true);
        Assert.Equal("GENERATED_CAPABILITY_MANIFEST_DUPLICATE_UNIT_ID", first.Code);
        Assert.Equal(first, second);
        Assert.Contains("source #0002", first.Message, StringComparison.Ordinal);
        Assert.Contains("source #0001", first.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Capture_MalformedManifestReturnsFixedCodeWithoutExceptionText()
    {
        var root = Path.Combine(Path.GetTempPath(), $"f42-inventory-malformed-{Guid.NewGuid():N}");
        var child = Path.Combine(root, "secret-child");
        Directory.CreateDirectory(child);
        var content = "{ definitely-not-json SECRET_PAYLOAD";
        File.WriteAllText(
            Path.Combine(child, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName),
            content);
        try
        {
            var result = TeachingRegistryPersistence.Capture(
                "malformed-bundle",
                1,
                new InMemoryLogicalUnitRegistry(),
                new InMemoryLogicalFlowRegistry(),
                root);

            Assert.False(result.IsSuccess);
            Assert.Equal("GENERATED_CAPABILITY_MANIFEST_INVALID", result.ErrorCode);
            Assert.DoesNotContain(root, result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("SECRET_PAYLOAD", result.ErrorMessage, StringComparison.Ordinal);
            Assert.Null(result.Value);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Capture_RejectsChildDirectoryReparsePointBeforeDescent()
    {
        var fixtureRoot = Path.Combine(Path.GetTempPath(), $"f42-inventory-reparse-{Guid.NewGuid():N}");
        var root = Path.Combine(fixtureRoot, "root");
        var outside = Path.Combine(fixtureRoot, "outside");
        var link = Path.Combine(root, "linked-child");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        File.WriteAllText(
            Path.Combine(outside, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName),
            JsonSerializer.Serialize(BuildInventoryManifest("outside-unit", "BUG", "4.1")));
        var linkMechanism = DirectoryLinkMechanism.None;
        try
        {
            linkMechanism = CreateDirectoryLinkOrFail(link, outside);

            var result = TeachingRegistryPersistence.Capture(
                "reparse-bundle",
                1,
                new InMemoryLogicalUnitRegistry(),
                new InMemoryLogicalFlowRegistry(),
                root);

            Assert.False(result.IsSuccess);
            Assert.Equal("GENERATED_CAPABILITY_MANIFEST_PATH_INVALID", result.ErrorCode);
            Assert.DoesNotContain(fixtureRoot, result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            RemoveDirectoryLinkIfPresent(link, linkMechanism);
            if (Directory.Exists(fixtureRoot))
                Directory.Delete(fixtureRoot, recursive: true);
        }
    }

    [Fact]
    public void LoadIntoRegistries_DuplicateManifestUnitIdFailsBeforeMutation()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(valid.GeneratedCapabilities);
        var snapshot = valid with
        {
            GeneratedCapabilities = [manifest, manifest with { CreatedAtUtc = manifest.CreatedAtUtc.AddSeconds(1) }]
        };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_MANIFEST_DUPLICATE_UNIT_ID",
            "Generated capability manifest UnitId is duplicated.",
            registries);
    }

    [Theory]
    [InlineData("unit")]
    [InlineData("flow")]
    public void LoadIntoRegistries_EveryManifestRequiresOneExactExecutableBinding(
        string omittedBinding)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var snapshot = omittedBinding switch
        {
            "unit" => valid with { Units = [] },
            "flow" => valid with { Flows = [] },
            _ => throw new InvalidOperationException("Unknown test mutation.")
        };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_RESTORE_INVALID",
            "Generated capability snapshot binding is invalid.",
            registries);
    }

    [Fact]
    public void LoadIntoRegistries_CandidateCapabilityRemainsRestorableForTrainingLifecycle()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var candidate = WithExecutableManifestAttestation(
            Assert.Single(valid.GeneratedCapabilities) with
            {
                TrustState = nameof(LogicalUnitTrustState.Candidate)
            });
        var snapshot = valid with
        {
            Units =
            [
                valid.Units[0] with
                {
                    TrustState = nameof(LogicalUnitTrustState.Candidate)
                }
            ],
            GeneratedCapabilities = [candidate]
        };
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            flows);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var descriptor = Assert.Single(units.ListDescriptors());
        Assert.Equal(LogicalUnitTrustState.Candidate, descriptor.TrustState);
        Assert.Single(flows.ListDescriptors());
    }

    [Fact]
    public void LoadIntoRegistries_LegacyFlowMultipleAdapterDomainGroupsFailsBeforeMutation()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var baseline = Assert.Single(valid.GeneratedCapabilities);
        const string flowId = "generated-capability-flow-4-1";
        var bug = baseline with
        {
            UnitId = "legacy-bug",
            DomainTag = "BUG",
            FlowId = flowId,
            UnitRegistrationOrder = 2,
            FlowRegistrationOrder = 4
        };
        var plan = baseline with
        {
            UnitId = "legacy-plan",
            DomainTag = "PLAN",
            FlowId = flowId,
            UnitRegistrationOrder = 3,
            FlowRegistrationOrder = 4
        };
        var snapshot = valid with
        {
            Units = [BuildUnitEntry(bug, 2), BuildUnitEntry(plan, 3)],
            Flows = [BuildFlowEntry(flowId, baseline, 4)],
            GeneratedCapabilities = [bug, plan]
        };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_FLOW_MANIFEST_AMBIGUOUS",
            "Generated capability flow manifest identity is ambiguous.",
            registries);
    }

    [Fact]
    public void LoadIntoRegistries_TaxonomyDomainTagsMismatchFailsBeforeMutation()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(valid.GeneratedCapabilities) with
        {
            FlowId = "generated-capability-flow-4-1",
            DomainTags = ["software-development"]
        };
        var snapshot = valid with
        {
            Flows = [BuildFlowEntry(manifest.FlowId, manifest, 3) with { DomainTags = ["quality-assurance"] }],
            GeneratedCapabilities = [manifest]
        };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_FLOW_MANIFEST_NOT_FOUND",
            "Generated capability flow has no matching manifest.",
            registries);
    }

    [Fact]
    public void LoadIntoRegistries_FlowOrderConflictFailsBeforeUnitOrFlowMutation()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var registries = BuildRegistriesWithSentinels();
        var collidingFlowOrder = Assert.Single(registries.FlowDescriptors).RegistrationOrder;
        var manifest = WithExecutableManifestAttestation(
            Assert.Single(valid.GeneratedCapabilities) with
            {
                FlowRegistrationOrder = collidingFlowOrder
            });
        var snapshot = valid with
        {
            Flows = [BuildFlowEntry(manifest.FlowId, manifest, collidingFlowOrder)],
            GeneratedCapabilities = [manifest]
        };
        var before = CaptureRegistryDescriptorBytes(registries.Units, registries.Flows);

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        Assert.False(result.IsSuccess);
        Assert.Equal(default, result.Value);
        Assert.Equal("LOADED_FLOW_REGISTRATION_ORDER_CONFLICT", result.ErrorCode);
        Assert.Equal(
            "Loaded flow registration order conflicts with another registry tuple.",
            result.ErrorMessage);
        Assert.Equal(before, CaptureRegistryDescriptorBytes(registries.Units, registries.Flows));
        Assert.Equal(registries.UnitDescriptors, registries.Units.ListDescriptors());
        Assert.Equal(registries.FlowDescriptors, registries.Flows.ListDescriptors());
    }

    [Fact]
    public async Task LoadIntoRegistries_CompositeLeaseBlocksConcurrentFlowPublisherUntilBothAppendsComplete()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var registries = BuildRegistriesWithSentinels();
        using var publisherAttempted = new ManualResetEventSlim();
        Task<OperationResult<LogicalFlowDescriptor>>? publisher = null;
        var priorObserver = TeachingRegistryPersistence
            .RestorePublicationLeaseAcquiredObserverForTesting;
        try
        {
            TeachingRegistryPersistence
                .RestorePublicationLeaseAcquiredObserverForTesting = () =>
                {
                    publisher = Task.Run(() =>
                    {
                        publisherAttempted.Set();
                        return registries.Flows.Register(
                            "concurrent-flow",
                            "concurrent-scenario",
                            "1.0.0",
                            new UniversalNineNodeDevelopmentFlow(
                                "4",
                                "4.1",
                                "backend-services",
                                ["software-development"],
                                ["IMPLEMENT"]));
                    });
                    Assert.True(
                        publisherAttempted.Wait(TimeSpan.FromSeconds(5)));
                    Assert.False(
                        SpinWait.SpinUntil(
                            () => publisher!.IsCompleted,
                            TimeSpan.FromMilliseconds(100)));
                };

            var result = LoadExecutableIntoRegistries(
                snapshot,
                BuildTopologyWithSubPhase41(),
                registries.Units,
                registries.Flows);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(2, result.Value);
        }
        finally
        {
            TeachingRegistryPersistence
                .RestorePublicationLeaseAcquiredObserverForTesting =
                priorObserver;
        }

        Assert.NotNull(publisher);
        var publicationResult = await publisher!;
        Assert.True(
            publicationResult.IsSuccess,
            publicationResult.ErrorMessage);
        Assert.Equal(2, registries.Units.ListDescriptors().Count);
        Assert.Equal(3, registries.Flows.ListDescriptors().Count);
        Assert.Contains(
            registries.Flows.ListDescriptors(),
            descriptor => descriptor.FlowId == "concurrent-flow" &&
                descriptor.RegistrationOrder == 4);
    }

    [Fact]
    public void LoadIntoRegistries_LegacyOneFlowForMultipleManifestsFailsAsAmbiguous()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var valid = BuildValidTrustStateSnapshot(artifacts);
        var baseline = Assert.Single(valid.GeneratedCapabilities);
        const string flowId = "generated-capability-flow-4-1";
        var old = baseline with
        {
            UnitId = "legacy-a",
            DomainTag = "BUG",
            FlowId = flowId,
            PredicateIds = ["OLD"],
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
            TrainingStepCount = 100,
            UnitRegistrationOrder = 2,
            FlowRegistrationOrder = 5
        };
        var tiedLow = baseline with
        {
            UnitId = "legacy-b",
            DomainTag = "BUG",
            FlowId = flowId,
            PredicateIds = ["TIED_LOW"],
            CreatedAtUtc = DateTimeOffset.UnixEpoch.AddSeconds(1),
            TrainingStepCount = 2,
            UnitRegistrationOrder = 3,
            FlowRegistrationOrder = 5
        };
        var selected = baseline with
        {
            UnitId = "legacy-z",
            DomainTag = "BUG",
            FlowId = flowId,
            PredicateIds = ["SELECTED"],
            CreatedAtUtc = tiedLow.CreatedAtUtc,
            TrainingStepCount = tiedLow.TrainingStepCount,
            UnitRegistrationOrder = 4,
            FlowRegistrationOrder = 5
        };
        var snapshot = valid with
        {
            Units =
            [
                BuildUnitEntry(old, 2),
                BuildUnitEntry(tiedLow, 3),
                BuildUnitEntry(selected, 4)
            ],
            Flows = [BuildFlowEntry(flowId, baseline, 5)],
            GeneratedCapabilities = [selected, old, tiedLow]
        };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_FLOW_MANIFEST_AMBIGUOUS",
            "Generated capability flow manifest identity is ambiguous.",
            registries);
    }
    [Fact]
    public void UnitRegistry_LoadEntries_PreservesRegistrationOrderAndResolveLatest()
    {
        var registry = new InMemoryLogicalUnitRegistry();
        var loadedUnit = new StaticStringUnit("loaded-unit", "loaded output");
        var descriptor = new LogicalUnitDescriptor(
            "loaded-unit",
            "generated-capability",
            "4.1",
            "1.0.0",
            LogicalUnitTrustState.Probationary,
            true,
            typeof(string),
            typeof(string),
            7);

        // State the historical replace behaviour explicitly now that an omitted flag merges instead.
        var load = registry.LoadEntries([new LogicalUnitRegistryLoadedEntry(descriptor, loadedUnit)], replaceExisting: true);

        Assert.True(load.IsSuccess, load.ErrorMessage);
        Assert.Equal(7, Assert.Single(registry.ListDescriptors()).RegistrationOrder);
        Assert.True(registry.ResolveLatest<string, string>("generated-capability", "4.1").IsSuccess);

        var next = registry.Register<string, string>(
            "next-unit",
            "generated-capability",
            "4.1",
            "1.0.1",
            LogicalUnitTrustState.Probationary,
            true,
            new StaticStringUnit("next-unit", "next output"));

        Assert.True(next.IsSuccess, next.ErrorMessage);
        Assert.True(next.Value!.RegistrationOrder > 7);
    }

    [Fact]
    public void UnitRegistry_LoadEntries_WithoutReplaceArgument_KeepsLiveRegistrations()
    {
        var registry = RegistryWithOneLiveProbationaryUnit();

        var load = registry.LoadEntries([LoadedProbationaryStringUnitEntry("loaded-unit", 7)]);

        Assert.True(load.IsSuccess, load.ErrorMessage);
        Assert.Equal(
            new[] { "live-unit", "loaded-unit" },
            registry.ListDescriptors().Select(descriptor => descriptor.UnitId).ToArray());
    }

    [Fact]
    public void UnitRegistry_LoadEntries_WithExplicitReplace_ReplacesLiveRegistrations()
    {
        var registry = RegistryWithOneLiveProbationaryUnit();

        var load = registry.LoadEntries([LoadedProbationaryStringUnitEntry("loaded-unit", 7)], replaceExisting: true);

        Assert.True(load.IsSuccess, load.ErrorMessage);
        Assert.Equal("loaded-unit", Assert.Single(registry.ListDescriptors()).UnitId);
    }

    private static InMemoryLogicalUnitRegistry RegistryWithOneLiveProbationaryUnit()
    {
        var registry = new InMemoryLogicalUnitRegistry();
        var live = registry.Register<string, string>(
            "live-unit", "generated-capability", "4.1", "1.0.0",
            LogicalUnitTrustState.Probationary, true, new StaticStringUnit("live-unit", "live output"));
        Assert.True(live.IsSuccess, live.ErrorMessage);
        return registry;
    }

    private static LogicalUnitRegistryLoadedEntry LoadedProbationaryStringUnitEntry(string unitId, long registrationOrder) =>
        new(
            new LogicalUnitDescriptor(
                unitId, "generated-capability", "4.1", "1.0.1",
                LogicalUnitTrustState.Probationary, true, typeof(string), typeof(string), registrationOrder),
            new StaticStringUnit(unitId, "loaded output"));

    [Fact]
    public void FlowRegistry_LoadEntries_PreservesRegistrationOrderAndResolveBinding()
    {
        var registry = new InMemoryLogicalFlowRegistry();
        var descriptor = new LogicalFlowDescriptor(
            "loaded-flow-4-1",
            "loaded-scenario-4-1",
            "1.0.0",
            typeof(string),
            "4",
            "4.1",
            "backend-services",
            ["software-development"],
            9);

        // State the historical replace behaviour explicitly now that an omitted flag merges instead.
        var load = registry.LoadEntries([
            new LogicalFlowRegistryLoadedEntry(
                descriptor,
                new UniversalNineNodeDevelopmentFlow("4", "4.1", "backend-services", ["software-development"], ["IMPLEMENT"]))
        ], replaceExisting: true);

        Assert.True(load.IsSuccess, load.ErrorMessage);
        Assert.Equal(9, Assert.Single(registry.ListDescriptors()).RegistrationOrder);
        Assert.True(registry.ResolveBindingBySubPhase("4.1").IsSuccess);

        var next = registry.Register(
            "next-flow",
            "next-scenario",
            "1.0.1",
            new UniversalNineNodeDevelopmentFlow("4", "4.2", "frontend", ["software-development"], ["IMPLEMENT"]));

        Assert.True(next.IsSuccess, next.ErrorMessage);
        Assert.True(next.Value!.RegistrationOrder > 9);
    }

    [Fact]
    public void FlowRegistry_LoadEntries_WithoutReplaceArgument_KeepsLiveRegistrations() =>
        Assert.Equal(
            new[] { "live-flow", "loaded-flow" },
            FlowIdsAfterLoadingOneEntry(useExplicitReplace: false));

    [Fact]
    public void FlowRegistry_LoadEntries_WithExplicitReplace_ReplacesLiveRegistrations() =>
        Assert.Equal(
            new[] { "loaded-flow" },
            FlowIdsAfterLoadingOneEntry(useExplicitReplace: true));

    private static string[] FlowIdsAfterLoadingOneEntry(bool useExplicitReplace)
    {
        var registry = new InMemoryLogicalFlowRegistry();
        var live = registry.Register(
            "live-flow",
            "live-scenario",
            "1.0.0",
            new UniversalNineNodeDevelopmentFlow("4", "4.1", "backend-services", ["software-development"], ["IMPLEMENT"]));
        Assert.True(live.IsSuccess, live.ErrorMessage);
        LogicalFlowRegistryLoadedEntry[] loaded = [
            new(
                new LogicalFlowDescriptor(
                    "loaded-flow", "loaded-scenario", "1.0.1", typeof(string),
                    "4", "4.1", "backend-services", ["software-development"], 9),
                new UniversalNineNodeDevelopmentFlow("4", "4.1", "backend-services", ["software-development"], ["IMPLEMENT"]))];
        var load = useExplicitReplace
            ? registry.LoadEntries(loaded, replaceExisting: true)
            : registry.LoadEntries(loaded);
        Assert.True(load.IsSuccess, load.ErrorMessage);
        return registry.ListDescriptors().Select(descriptor => descriptor.FlowId).ToArray();
    }

    [Fact]
    public void LoadRegistry_WithLegacyLearnedFlag_FailsBeforeMutation()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var snapshot = baseline with
        {
            Units =
            [
                Assert.Single(baseline.Units) with { IsLearned = true }
            ]
        };
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            flows);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "GENERATED_CAPABILITY_RESTORE_INVALID",
            result.ErrorCode);
        Assert.Empty(units.ListDescriptors());
        Assert.Empty(flows.ListDescriptors());
    }

    [Fact]
    public void LoadRegistry_WithExplicitProvenance_ReconstructsCompleteModelConfig()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var legacySnapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = WithExplicitArtifactProvenance(
            Assert.Single(legacySnapshot.GeneratedCapabilities),
            artifacts);
        var snapshot = legacySnapshot with { GeneratedCapabilities = [manifest] };
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
        var units = new InMemoryLogicalUnitRegistry();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            new InMemoryLogicalFlowRegistry());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var resolved = units.ResolveLatestById<string, string>(manifest.UnitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);
        var retrievalUnit = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(resolved.Value!.Unit);
        var embeddingField = typeof(TransformerEmbeddingKnnLogicalUnit<string>).GetField(
            "_embeddingModel",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(embeddingField);
        var embeddingModel = embeddingField.GetValue(retrievalUnit);
        Assert.NotNull(embeddingModel);
        var encoderField = embeddingModel.GetType().GetField(
            "_encoder",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(encoderField);
        var restoredModel = Assert.IsType<LlmModel>(encoderField.GetValue(embeddingModel));

        Assert.Equal(artifacts.ModelConfig.VocabSize, restoredModel.Config.VocabSize);
        Assert.Equal(artifacts.ModelConfig.ContextLen, restoredModel.Config.ContextLen);
        Assert.Equal(artifacts.ModelConfig.HiddenDim, restoredModel.Config.HiddenDim);
        Assert.Equal(artifacts.ModelConfig.NumLayers, restoredModel.Config.NumLayers);
        Assert.Equal(artifacts.ModelConfig.NumHeads, restoredModel.Config.NumHeads);
        Assert.Equal(artifacts.ModelConfig.NumKvHeads, restoredModel.Config.NumKvHeads);
        Assert.Equal(artifacts.ModelConfig.FfnHiddenDim, restoredModel.Config.FfnHiddenDim);
        Assert.Equal(artifacts.ModelConfig.RopeTheta, restoredModel.Config.RopeTheta);
        Assert.Equal(artifacts.ModelConfig.RmsNormEps, restoredModel.Config.RmsNormEps);
    }

    [Theory]
    [InlineData("tokenizer")]
    [InlineData("policy")]
    public void LoadRegistry_WithExplicitProvenanceHashMismatch_FailsBeforeMutation(string artifact)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var legacySnapshot = BuildValidTrustStateSnapshot(artifacts);
        var validManifest = WithExplicitArtifactProvenance(
            Assert.Single(legacySnapshot.GeneratedCapabilities),
            artifacts);
        var mismatchedHash = new string('0', 64);
        var manifest = artifact switch
        {
            "tokenizer" => validManifest with { TokenizerSha256 = mismatchedHash },
            "policy" => validManifest with { PolicyCheckpointSha256 = mismatchedHash },
            _ => throw new InvalidOperationException($"Unknown artifact '{artifact}'.")
        };
        var snapshot = legacySnapshot with { GeneratedCapabilities = [manifest] };
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            TeachingRegistryPersistence
                .GeneratedCapabilityExecutableManifestInvalidErrorCode,
            "Generated capability executable manifest schema or provenance is invalid.",
            registries);
    }

    [Theory]
    [InlineData("rope-theta")]
    [InlineData("rms-norm-eps")]
    public void LoadRegistry_WithRuntimeConfigEnvelopeTampering_FailsBeforeMutation(string field)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var legacySnapshot = BuildValidTrustStateSnapshot(artifacts);
        var validManifest = WithExplicitArtifactProvenance(
            Assert.Single(legacySnapshot.GeneratedCapabilities),
            artifacts);
        var manifest = field switch
        {
            "rope-theta" => validManifest with
            {
                RopeTheta = validManifest.RopeTheta!.Value + 1f
            },
            "rms-norm-eps" => validManifest with
            {
                RmsNormEps = validManifest.RmsNormEps!.Value * 2f
            },
            _ => throw new InvalidOperationException($"Unknown field '{field}'.")
        };
        var snapshot = legacySnapshot with { GeneratedCapabilities = [manifest] };
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            TeachingRegistryPersistence
                .GeneratedCapabilityExecutableManifestInvalidErrorCode,
            "Generated capability executable manifest schema or provenance is invalid.",
            registries);
    }

    [Theory]
    [InlineData("alpha")]
    [InlineData("dropout")]
    [InlineData("target-set")]
    [InlineData("target-order")]
    public void LoadRegistry_WithRuntimeLoraEnvelopeTampering_FailsBeforeMutation(string field)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var legacySnapshot = BuildValidTrustStateSnapshot(artifacts);
        var validManifest = WithExplicitArtifactProvenance(
            Assert.Single(legacySnapshot.GeneratedCapabilities),
            artifacts);
        var manifest = field switch
        {
            "alpha" => validManifest with { LoraAlpha = validManifest.LoraAlpha + 1f },
            "dropout" => validManifest with { LoraDropout = 0.25f },
            "target-set" => validManifest with { LoraTargetModules = ["q_proj"] },
            "target-order" => validManifest with
            {
                LoraTargetModules = validManifest.LoraTargetModules.Reverse().ToArray()
            },
            _ => throw new InvalidOperationException($"Unknown field '{field}'.")
        };
        var snapshot = legacySnapshot with { GeneratedCapabilities = [manifest] };
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            TeachingRegistryPersistence
                .GeneratedCapabilityExecutableManifestInvalidErrorCode,
            "Generated capability executable manifest schema or provenance is invalid.",
            registries);
    }

    [Fact]
    public void LoadRegistry_LoadsVerifiedHeldCheckpointWhenPathIsReplacedAfterHash()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var legacySnapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = WithExplicitArtifactProvenance(
            Assert.Single(legacySnapshot.GeneratedCapabilities),
            artifacts);
        var snapshot = legacySnapshot with { GeneratedCapabilities = [manifest] };
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);

        var originalModel = new LlmModel(artifacts.ModelConfig);
        _ = LoraApplicator.Apply(originalModel, artifacts.LoraConfig);
        originalModel.LoadCheckpoint(artifacts.PolicyCheckpointPath);
        var originalState = SnapshotCheckpointState(originalModel);

        var replacementPath = Path.Combine(artifacts.Root, "replacement-policy.bin");
        var replacementModel = new LlmModel(artifacts.ModelConfig);
        _ = LoraApplicator.Apply(replacementModel, artifacts.LoraConfig);
        FillParametersDeterministically(replacementModel.Parameters(), 0.875f);
        replacementModel.SaveCheckpoint(replacementPath);
        Assert.False(CheckpointStatesEqual(
            originalState,
            SnapshotCheckpointState(replacementModel)));

        var observer = new PersistenceCheckpointSwapObserver(
            artifacts.PolicyCheckpointPath,
            replacementPath);
        var units = new InMemoryLogicalUnitRegistry();
        var result = TeachingRegistryPersistence.LoadIntoRegistriesForTesting(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            new InMemoryLogicalFlowRegistry(),
            observer,
            IssueReplayVerificationCapability());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.True(observer.WasInvoked);
        if (OperatingSystem.IsWindows())
            Assert.False(observer.ReplacementSucceeded);
        var restoredModel = ResolveRestoredModel(units, manifest.UnitId);
        AssertCheckpointStateEqual(originalState, restoredModel);
    }

    [Fact]
    public void Capture_SameRoleStringStaticUnitWithoutManifest_RemainsDeterministic()
    {
        var units = new InMemoryLogicalUnitRegistry();
        var registration = units.Register<string, string>(
            "static-generated-role-lookalike",
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            "PLAN",
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityVersion,
            LogicalUnitTrustState.Probationary,
            false,
            new StaticStringUnit("static-generated-role-lookalike", "stored static output"));
        Assert.True(registration.IsSuccess, registration.ErrorMessage);

        var result = TeachingRegistryPersistence.Capture(
            "static-lookalike",
            1,
            units,
            new InMemoryLogicalFlowRegistry(),
            checkpointRoot: string.Empty);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var entry = Assert.Single(result.Value!.Units);
        Assert.Equal(TeachingRegistrySnapshotKinds.DeterministicUnit, entry.UnitKind);
        Assert.False(entry.IsLearned);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Capture_GeneratedRetrievalWithoutManifest_FailsWithFixedCodeAndNoSnapshot(
        bool legacyLearnedFlag)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var sourceSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(sourceSnapshot.GeneratedCapabilities);
        var retrievalUnit = BuildGeneratedRetrievalUnit(artifacts, manifest);
        var units = new InMemoryLogicalUnitRegistry();
        var registration = units.Register<string, string>(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.Version,
            LogicalUnitTrustState.Probationary,
            legacyLearnedFlag,
            retrievalUnit);
        Assert.True(registration.IsSuccess, registration.ErrorMessage);

        var result = TeachingRegistryPersistence.Capture(
            "missing-generated-manifest",
            1,
            units,
            new InMemoryLogicalFlowRegistry(),
            checkpointRoot: string.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal("GENERATED_CAPABILITY_CAPTURE_INVALID", result.ErrorCode);
        Assert.Equal("Generated capability registry tuple is invalid.", result.ErrorMessage);
        Assert.Null(result.Value);
    }

    [Theory]
    [InlineData("unit")]
    [InlineData("flow")]
    public void Capture_ManifestRequiresExactLiveUnitAndFlow(
        string omittedBinding)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var sourceSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(sourceSnapshot.GeneratedCapabilities);
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);

        var units = new InMemoryLogicalUnitRegistry();
        if (!string.Equals(omittedBinding, "unit", StringComparison.Ordinal))
        {
            var unitRegistration = units.Register<string, string>(
                manifest.UnitId,
                manifest.UnitRole,
                manifest.DomainTag,
                manifest.Version,
                LogicalUnitTrustState.Probationary,
                false,
                BuildGeneratedRetrievalUnit(artifacts, manifest));
            Assert.True(unitRegistration.IsSuccess, unitRegistration.ErrorMessage);
        }

        var flows = new InMemoryLogicalFlowRegistry();
        if (!string.Equals(omittedBinding, "flow", StringComparison.Ordinal))
        {
            var flowRegistration = flows.RegisterFactory<string>(
                manifest.FlowId,
                manifest.ScenarioId,
                manifest.Version,
                manifest.PhaseId,
                manifest.SubPhaseId,
                manifest.TaskType,
                manifest.DomainTags,
                new GeneratedCapabilityFlowFactory(
                    manifest.PhaseId,
                    manifest.SubPhaseId,
                    manifest.TaskType,
                    manifest.DomainTags,
                    manifest.PredicateIds,
                    manifest.DomainTag,
                    manifest.OriginalPrompt));
            Assert.True(flowRegistration.IsSuccess, flowRegistration.ErrorMessage);
        }

        var result = TeachingRegistryPersistence.Capture(
            "incomplete-live-binding",
            1,
            units,
            flows,
            artifacts.Root);

        Assert.False(result.IsSuccess);
        Assert.Equal("GENERATED_CAPABILITY_CAPTURE_INVALID", result.ErrorCode);
        Assert.Equal(
            "Generated capability registry tuple is invalid.",
            result.ErrorMessage);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Capture_ManifestBackedStaticExecutable_FailsWithFixedCodeAndNoSnapshot()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);

        var units = new InMemoryLogicalUnitRegistry();
        var registration = units.Register<string, string>(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.Version,
            LogicalUnitTrustState.Probationary,
            false,
            new StaticStringUnit(manifest.UnitId, "not a transformer KNN retrieval unit"));
        Assert.True(registration.IsSuccess, registration.ErrorMessage);

        var result = TeachingRegistryPersistence.Capture(
            "invalid-executable",
            1,
            units,
            new InMemoryLogicalFlowRegistry(),
            artifacts.Root);

        Assert.False(result.IsSuccess);
        Assert.Equal("GENERATED_CAPABILITY_CAPTURE_INVALID", result.ErrorCode);
        Assert.Equal("Generated capability registry tuple is invalid.", result.ErrorMessage);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Capture_ManifestBackedLegacyLearnedFlagFailsClosed()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var sourceSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(sourceSnapshot.GeneratedCapabilities);
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);

        var retrievalUnit = BuildGeneratedRetrievalUnit(artifacts, manifest);
        var units = new InMemoryLogicalUnitRegistry();
        var registration = units.Register<string, string>(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.Version,
            LogicalUnitTrustState.Probationary,
            isLearned: true,
            retrievalUnit);
        Assert.True(registration.IsSuccess, registration.ErrorMessage);
        Assert.True(registration.Value!.IsLearned);
        var flows = new InMemoryLogicalFlowRegistry();
        var flowRegistration = flows.RegisterFactory<string>(
            manifest.FlowId,
            manifest.ScenarioId,
            manifest.Version,
            manifest.PhaseId,
            manifest.SubPhaseId,
            manifest.TaskType,
            manifest.DomainTags,
            new GeneratedCapabilityFlowFactory(
                manifest.PhaseId,
                manifest.SubPhaseId,
                manifest.TaskType,
                manifest.DomainTags,
                manifest.PredicateIds,
                manifest.DomainTag,
                manifest.OriginalPrompt));
        Assert.True(flowRegistration.IsSuccess, flowRegistration.ErrorMessage);

        var result = TeachingRegistryPersistence.Capture(
            "legacy-retrieval",
            1,
            units,
            flows,
            artifacts.Root);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "GENERATED_CAPABILITY_CAPTURE_INVALID",
            result.ErrorCode);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Capture_ManifestBackedRetrievalWithMismatchedTuple_FailsWithFixedCode()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var sourceSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(sourceSnapshot.GeneratedCapabilities);
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);

        var retrievalUnit = BuildGeneratedRetrievalUnit(artifacts, manifest);
        var units = new InMemoryLogicalUnitRegistry();
        var registration = units.Register<string, string>(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            "9.9.9",
            LogicalUnitTrustState.Probationary,
            isLearned: false,
            retrievalUnit);
        Assert.True(registration.IsSuccess, registration.ErrorMessage);

        var result = TeachingRegistryPersistence.Capture(
            "mismatched-retrieval",
            1,
            units,
            new InMemoryLogicalFlowRegistry(),
            artifacts.Root);

        Assert.False(result.IsSuccess);
        Assert.Equal("GENERATED_CAPABILITY_CAPTURE_INVALID", result.ErrorCode);
        Assert.Equal("Generated capability registry tuple is invalid.", result.ErrorMessage);
        Assert.Null(result.Value);
    }

    // Control 1 of repair A27-K2: an answer selection module with a NON-EMPTY catalogue of ranking rules
    // must not be silently recorded as restorable, because the manifest of the snapshot does not store the catalogue.
    [Fact]
    public void Capture_RetrievalUnitWithConfiguredPrincipleCatalogue_FailsWithUnsupportedModeAndNoSnapshot()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var manifest = BuildFirstOrderCapabilityManifest(artifacts);
        SaveCapabilityManifestBesideCheckpoints(artifacts, manifest);

        // We train the module in the ordinary way and then switch on the optional ranking add-on.
        var trained = BuildGeneratedRetrievalUnit(artifacts, manifest);
        var catalog = KnnCandidatePrincipleCatalog.Create(
            manifest.DomainTag,
            [KnnDomainCandidatePrincipleProfiles.RussianTimeFrame(manifest.DomainTag)]);
        Assert.True(catalog.IsSuccess, catalog.ErrorMessage);
        var configured = trained.WithCandidatePrinciples(catalog.Value!);
        Assert.True(configured.IsSuccess, configured.ErrorMessage);
        // The mode is really configured, otherwise the control would check the wrong module.
        Assert.Equal(1, configured.Value!.CandidatePrincipleCount);

        var result = CaptureSingleCapability(
            artifacts,
            manifest,
            configured.Value!,
            "configured-principle-catalogue");

        // The refusal must be explicit and named and not a general failure of the binding.
        Assert.False(result.IsSuccess);
        Assert.Equal("UNSUPPORTED_PRINCIPLE_CATALOGUE_MODE", result.ErrorCode);
        Assert.Equal(
            "Generated capability candidate principle catalogue cannot be captured durably yet.",
            result.ErrorMessage);
        // There is no snapshot at all: a partial or an "almost" saved snapshot is not created.
        Assert.Null(result.Value);
    }

    // Controls 2 and 3 of repair A27-K2: an empty catalogue and an absent catalogue must
    // be saved exactly as before, and the restoration must give the former answer.
    [Fact]
    public async Task Capture_RetrievalUnitWithEmptyOrAbsentCatalogue_StaysIdenticalAndRestorable()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var manifest = BuildFirstOrderCapabilityManifest(artifacts);
        SaveCapabilityManifestBesideCheckpoints(artifacts, manifest);

        // Control 3: a module without a catalogue at all is the former working path of the product.
        var withoutCatalogue = BuildGeneratedRetrievalUnit(artifacts, manifest);
        Assert.Equal(0, withoutCatalogue.CandidatePrincipleCount);
        var absent = CaptureSingleCapability(
            artifacts,
            manifest,
            withoutCatalogue,
            "absent-principle-catalogue");
        Assert.True(absent.IsSuccess, absent.ErrorMessage);

        // Control 2: an empty catalogue is also the former behaviour and not a configured mode.
        var emptyCatalog = KnnCandidatePrincipleCatalog.CreateEmpty(manifest.DomainTag);
        Assert.True(emptyCatalog.IsSuccess, emptyCatalog.ErrorMessage);
        var configuredEmpty = BuildGeneratedRetrievalUnit(artifacts, manifest)
            .WithCandidatePrinciples(emptyCatalog.Value!);
        Assert.True(configuredEmpty.IsSuccess, configuredEmpty.ErrorMessage);
        Assert.Equal(0, configuredEmpty.Value!.CandidatePrincipleCount);
        var empty = CaptureSingleCapability(
            artifacts,
            manifest,
            configuredEmpty.Value!,
            "empty-principle-catalogue");
        Assert.True(empty.IsSuccess, empty.ErrorMessage);

        // Both snapshots must describe one and the same state: an empty catalogue changes nothing.
        Assert.Equivalent(absent.Value!.Units, empty.Value!.Units, strict: true);
        Assert.Equivalent(absent.Value!.Flows, empty.Value!.Flows, strict: true);
        Assert.Equivalent(
            absent.Value!.GeneratedCapabilities,
            empty.Value!.GeneratedCapabilities,
            strict: true);

        // The restoration from a saved snapshot must return the former empty mode.
        var restoredUnits = new InMemoryLogicalUnitRegistry();
        var restore = LoadExecutableIntoRegistries(
            empty.Value!,
            BuildTopologyWithSubPhase41(),
            restoredUnits,
            new InMemoryLogicalFlowRegistry());
        Assert.True(restore.IsSuccess, restore.ErrorMessage);
        var resolved = restoredUnits.ResolveLatestById<string, string>(manifest.UnitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);
        var restored = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(resolved.Value!.Unit);
        Assert.Equal(0, restored.CandidatePrincipleCount);

        // The answer after the restoration must match the answer of the live module.
        var live = await withoutCatalogue.ExecuteAsync(BuildRetrievalRequest(manifest));
        var afterRestore = await restored.ExecuteAsync(BuildRetrievalRequest(manifest));
        Assert.True(live.IsSuccess, live.ErrorMessage);
        Assert.True(afterRestore.IsSuccess, afterRestore.ErrorMessage);
        Assert.Equal(manifest.OutputText, afterRestore.Value!.Output);
        Assert.Equal(live.Value!.Output, afterRestore.Value!.Output);
    }

    // Control 4 of repair A27-K2: a snapshot written before this repair is read as before
    // and means exactly the former empty ranking mode.
    [Fact]
    public void LoadIntoRegistries_PreRepairSnapshotWithoutCatalogue_RestoresTheEmptyMode()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        // This manifest is built in the form before the repair: it has no field of the rule catalogue at all.
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var units = new InMemoryLogicalUnitRegistry();

        var restore = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            units,
            new InMemoryLogicalFlowRegistry());

        // An old snapshot must load without a single new requirement.
        Assert.True(restore.IsSuccess, restore.ErrorMessage);
        var resolved = units.ResolveLatestById<string, string>(manifest.UnitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);
        var restored = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(resolved.Value!.Unit);
        // The former empty mode: not a single ranking rule.
        Assert.Equal(0, restored.CandidatePrincipleCount);
        // And the list of component parts does not advertise a ranking that was not performed.
        Assert.DoesNotContain("KDP01:CANDIDATE_PRINCIPLE_RANKING", restored.Manifest.IngredientIds);
    }

    // Put the capability's passport next to the checkpoints, otherwise the manifest of the snapshot is empty.
    private static void SaveCapabilityManifestBesideCheckpoints(
        LoadableTrustStateArtifacts artifacts,
        GeneratedCapabilityCheckpointManifest manifest)
    {
        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
    }

    // Take the verified passport of the capability and move both registration orders to the first,
    // so that the live registries of these controls consist of exactly one capability.
    private static GeneratedCapabilityCheckpointManifest BuildFirstOrderCapabilityManifest(
        LoadableTrustStateArtifacts artifacts)
    {
        var manifest = Assert.Single(BuildValidTrustStateSnapshot(artifacts).GeneratedCapabilities);
        // After the change of the fields the executable manifest is signed anew, as in the other controls.
        return WithExecutableManifestAttestation(manifest with
        {
            UnitRegistrationOrder = 1,
            FlowRegistrationOrder = 1
        });
    }

    // Register exactly one capability in the live registries and try to save a snapshot.
    private static OperationResult<TeachingRegistrySnapshot> CaptureSingleCapability(
        LoadableTrustStateArtifacts artifacts,
        GeneratedCapabilityCheckpointManifest manifest,
        TransformerEmbeddingKnnLogicalUnit<string> retrievalUnit,
        string bundleId)
    {
        var units = new InMemoryLogicalUnitRegistry();
        var unitRegistration = units.Register<string, string>(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.Version,
            LogicalUnitTrustState.Probationary,
            isLearned: false,
            retrievalUnit);
        Assert.True(unitRegistration.IsSuccess, unitRegistration.ErrorMessage);

        var flows = new InMemoryLogicalFlowRegistry();
        var flowRegistration = flows.RegisterFactory<string>(
            manifest.FlowId,
            manifest.ScenarioId,
            manifest.Version,
            manifest.PhaseId,
            manifest.SubPhaseId,
            manifest.TaskType,
            manifest.DomainTags,
            new GeneratedCapabilityFlowFactory(
                manifest.PhaseId,
                manifest.SubPhaseId,
                manifest.TaskType,
                manifest.DomainTags,
                manifest.PredicateIds,
                manifest.DomainTag,
                manifest.OriginalPrompt));
        Assert.True(flowRegistration.IsSuccess, flowRegistration.ErrorMessage);

        return TeachingRegistryPersistence.Capture(bundleId, 1, units, flows, artifacts.Root);
    }

    // One and the same query for the live and for the restored module, so that the answers are compared honestly.
    private static LogicalUnitRequest<string> BuildRetrievalRequest(
        GeneratedCapabilityCheckpointManifest manifest)
        => new(
            "capture-principle-mode-run",
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.TrainingText,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

    [Theory]
    [InlineData("wrong-kind")]
    [InlineData("wrong-role")]
    [InlineData("wrong-input-type")]
    [InlineData("wrong-version")]
    [InlineData("learned-flag")]
    public void LoadRegistry_WithInvalidGeneratedBinding_FailsBeforeEitherRegistryMutation(string mutation)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var validSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var validEntry = Assert.Single(validSnapshot.Units);
        var invalidEntry = mutation switch
        {
            "wrong-kind" => validEntry with { UnitKind = TeachingRegistrySnapshotKinds.DeterministicUnit },
            "wrong-role" => validEntry with { UnitRole = "different-role" },
            "wrong-input-type" => validEntry with { InputTypeName = typeof(int).AssemblyQualifiedName! },
            "wrong-version" => validEntry with { Version = "9.9.9" },
            "learned-flag" => validEntry with { IsLearned = true },
            _ => throw new InvalidOperationException($"Unknown mutation '{mutation}'.")
        };
        var snapshot = validSnapshot with { Units = [invalidEntry] };
        var registries = BuildRegistriesWithSentinels();

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_RESTORE_INVALID",
            "Generated capability snapshot binding is invalid.",
            registries);
    }

    [Fact]
    public void LoadRegistry_WithBlankUnitTrustState_FailsWithTrustStateInvalid()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var validSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var snapshot = validSnapshot with
        {
            Units = [Assert.Single(validSnapshot.Units) with { TrustState = "" }]
        };
        var registries = BuildRegistriesWithSentinels();

        Assert.Same(validSnapshot.GeneratedCapabilities, snapshot.GeneratedCapabilities);

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "TEACHING_UNIT_TRUST_STATE_INVALID",
            "Teaching unit trust state is invalid.",
            registries);
    }

    [Fact]
    public void LoadRegistry_WithUnknownManifestTrustState_FailsWithCapabilityTrustStateInvalid()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var validSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var snapshot = validSnapshot with
        {
            GeneratedCapabilities =
            [
                Assert.Single(validSnapshot.GeneratedCapabilities) with { TrustState = "Unknown" }
            ]
        };
        var registries = BuildRegistriesWithSentinels();

        Assert.Same(validSnapshot.Units, snapshot.Units);

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_TRUST_STATE_INVALID",
            "Generated capability trust state is invalid.",
            registries);
    }

    [Fact]
    public void LoadRegistry_WithUnitAndManifestTrustMismatch_FailsWithMismatchCode()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var validSnapshot = BuildValidTrustStateSnapshot(artifacts);
        var snapshot = validSnapshot with
        {
            GeneratedCapabilities =
            [
                Assert.Single(validSnapshot.GeneratedCapabilities) with
                {
                    TrustState = nameof(LogicalUnitTrustState.Trusted)
                }
            ]
        };
        var registries = BuildRegistriesWithSentinels();

        Assert.Same(validSnapshot.Units, snapshot.Units);

        var result = LoadExecutableIntoRegistries(
            snapshot,
            BuildTopologyWithSubPhase41(),
            registries.Units,
            registries.Flows);

        AssertFailedLoadWithoutRegistryMutation(
            result,
            "GENERATED_CAPABILITY_TRUST_STATE_MISMATCH",
            "Generated capability trust state does not match its teaching unit.",
            registries);
    }

    [Fact]
    public async Task CapabilityTrainer_WritesLoadableGeneratedCapabilityArtifacts()
    {
        var checkpointRoot = Path.Combine(Path.GetTempPath(), $"capability-artifacts-{Guid.NewGuid():N}");
        try
        {
            var topology = BuildTopologyWithSubPhase41();
            var flows = new InMemoryLogicalFlowRegistry();
            var units = new InMemoryLogicalUnitRegistry();
            var branch = BuildKnowledgeEdgeBranch("4.1");
            var trainer = new DefaultLogicalCapabilityTrainer(
                checkpointRoot,
                admissionAuthority: new RecordingLogicalCapabilityTrainingAdmissionAuthority());

            var result = await trainer.TrainAndRegisterAsync(new LogicalCapabilityTrainingRequest(
                "artifact-run",
                BuildRequest("artifact-run"),
                [branch],
                topology,
                flows,
                units)
            {
                Domain = Domain.PLAN
            });

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.True(result.Value!.CapabilityRegistered);

            var manifestPath = Assert.Single(Directory.GetFiles(
                checkpointRoot,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName,
                SearchOption.AllDirectories));
            var snapshot = TeachingRegistryPersistence.Capture("bundle-artifact", 1, units, flows, checkpointRoot);

            Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);
            var manifest = Assert.Single(snapshot.Value!.GeneratedCapabilities);
            var generatedUnit = Assert.Single(units.ListDescriptors(), descriptor =>
                descriptor.UnitRole == DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole);
            Assert.Equal(generatedUnit.UnitId, manifest.UnitId);
            Assert.Equal(Assert.Single(flows.ListDescriptors()).FlowId, manifest.FlowId);
            Assert.True(File.Exists(manifest.TokenizerPath));
            Assert.True(File.Exists(manifest.PolicyCheckpointPath));
            Assert.Equal(Path.GetFullPath(manifestPath), Path.GetFullPath(Directory.GetFiles(
                checkpointRoot,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName,
                SearchOption.AllDirectories).Single()));
        }
        finally
        {
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    [Fact]
    public async Task SnapshotLoad_MakesPriorRowVisibleWithoutCapabilityGeneration()
    {
        var checkpointRoot = Path.Combine(Path.GetTempPath(), $"snapshot-load-{Guid.NewGuid():N}");
        try
        {
            var topology = BuildTopologyWithSubPhase41();
            var rowOneFlows = new InMemoryLogicalFlowRegistry();
            var rowOneUnits = new InMemoryLogicalUnitRegistry();
            var trainer = new DefaultLogicalCapabilityTrainer(
                checkpointRoot,
                admissionAuthority: new RecordingLogicalCapabilityTrainingAdmissionAuthority());
            var training = await trainer.TrainAndRegisterAsync(new LogicalCapabilityTrainingRequest(
                "row-1-run",
                BuildRequest("row-1-run"),
                [BuildKnowledgeEdgeBranch("4.1")],
                topology,
                rowOneFlows,
                rowOneUnits)
            {
                Domain = Domain.PLAN
            });
            Assert.True(training.IsSuccess, training.ErrorMessage);

            var snapshot = TeachingRegistryPersistence.Capture("bundle-snapshot", 1, rowOneUnits, rowOneFlows, checkpointRoot);
            Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

            var loadedFlows = new InMemoryLogicalFlowRegistry();
            var loadedUnits = new InMemoryLogicalUnitRegistry();
            var load = LoadExecutableIntoRegistries(
                snapshot.Value!,
                topology,
                loadedUnits,
                loadedFlows);
            Assert.True(load.IsSuccess, load.ErrorMessage);

            var binding = loadedFlows.ResolveBindingBySubPhase(
                "4.1",
                new LogicalFlowFactoryRequest(
                    "row-2-run",
                    new LogicalExecutionFlags(),
                    loadedUnits,
                    new Dictionary<string, object>()));
            Assert.True(binding.IsSuccess, binding.ErrorMessage);

            var result = await binding.Value!.Flow.ExecuteAsync(new LogicalFlowRequest<string>(
                "row-2-run",
                binding.Value.FlowId,
                binding.Value.ScenarioId,
                "Implement the backend service and provider connector.",
                new LogicalExecutionFlags(),
                new Dictionary<string, object>()));

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal("PASS", result.Value!.OverallVerdict);
            Assert.Equal("True", result.Value.Metrics["retrieval_unit_selected"]);
            Assert.Equal("False", result.Value.Metrics["learned_unit_selected"]);
            Assert.False(result.Value.Metrics.ContainsKey("learned_unit_id"));
            Assert.False(result.Value.Metrics.ContainsKey("learned_unit_confidence"));
        }
        finally
        {
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    [Fact]
    public async Task GeneratedCapabilityManifest_OriginalPromptRoundTripsIntoRestoredFlow()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(baseline.GeneratedCapabilities) with
        {
            OriginalPrompt = "implement the backend service",
            OutputText = "RESTORED_OUTPUT: use the provider connector."
        };

        var roundTrip = await RoundTripGeneratedFlowAsync(
            artifacts,
            baseline,
            manifest,
            manifest.OriginalPrompt,
            includeRuntimeTopology: true);

        Assert.Contains(
            "For your request: \"implement the backend service\"",
            roundTrip.Before.FinalHumanResult,
            StringComparison.Ordinal);
        Assert.Equal(roundTrip.Before.FinalHumanResult, roundTrip.After.FinalHumanResult);
        Assert.Equal(manifest.OriginalPrompt, roundTrip.PersistedManifest.OriginalPrompt);
    }

    [Fact]
    public async Task GeneratedCapabilityManifest_MultilinePromptSuppressionSurvivesRestoreExactly()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        const string multilinePromptAndOutput = "implement the\r\nbackend service";
        var manifest = Assert.Single(baseline.GeneratedCapabilities) with
        {
            OriginalPrompt = multilinePromptAndOutput,
            OutputText = multilinePromptAndOutput
        };

        var roundTrip = await RoundTripGeneratedFlowAsync(
            artifacts,
            baseline,
            manifest,
            multilinePromptAndOutput,
            includeRuntimeTopology: true);

        Assert.Equal(roundTrip.Before.FinalHumanResult, roundTrip.After.FinalHumanResult);
        Assert.StartsWith(
            multilinePromptAndOutput,
            roundTrip.After.FinalHumanResult,
            StringComparison.Ordinal);
        Assert.Equal(
            roundTrip.After.FinalHumanResult.IndexOf(multilinePromptAndOutput, StringComparison.Ordinal),
            roundTrip.After.FinalHumanResult.LastIndexOf(multilinePromptAndOutput, StringComparison.Ordinal));
        Assert.DoesNotContain(
            "For your request:",
            roundTrip.After.FinalHumanResult,
            StringComparison.Ordinal);
    }

    [Fact]
    public void SnapshotLoad_MissingOptionalOriginalPromptRestoresAsEmpty()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(baseline.GeneratedCapabilities);
        var snapshot = baseline with
        {
            Flows = [BuildFlowEntry(manifest.FlowId, manifest, 3)]
        };
        var snapshotPath = Path.Combine(artifacts.Root, "legacy-snapshot-without-original-prompt.json");
        var legacyJson = JsonNode.Parse(JsonSerializer.Serialize(snapshot))!.AsObject();
        var legacyManifest = legacyJson["GeneratedCapabilities"]!.AsArray()[0]!.AsObject();
        Assert.True(legacyManifest.Remove("OriginalPrompt"));
        File.WriteAllText(snapshotPath, legacyJson.ToJsonString());

        var loadedSnapshot = TeachingRegistryPersistence.Load(snapshotPath);

        Assert.True(loadedSnapshot.IsSuccess, loadedSnapshot.ErrorMessage);
        var restoredManifest = Assert.Single(loadedSnapshot.Value!.GeneratedCapabilities);
        Assert.Equal(string.Empty, restoredManifest.OriginalPrompt);
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var load = LoadExecutableIntoRegistries(
            loadedSnapshot.Value,
            BuildTopologyWithSubPhase41(),
            units,
            flows);
        Assert.True(load.IsSuccess, load.ErrorMessage);
        Assert.Single(units.ListDescriptors());
        Assert.Single(flows.ListDescriptors());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LoadIntoRegistries_OptionalOriginalPromptRestoresWithoutPromptAnnotation(
        string optionalPrompt)
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var manifest = WithExecutableManifestAttestation(
            Assert.Single(baseline.GeneratedCapabilities) with
            {
                OriginalPrompt = optionalPrompt
            });
        var snapshot = baseline with
        {
            Flows = [BuildFlowEntry(manifest.FlowId, manifest, 3)],
            GeneratedCapabilities = [manifest]
        };

        var execution = await LoadAndExecuteGeneratedFlowAsync(
            snapshot,
            BuildTopologyWithSubPhase41(),
            "runtime request with no persisted prompt",
            includeRuntimeTopology: true);

        Assert.True(execution.IsSuccess, execution.ErrorMessage);
        Assert.StartsWith(manifest.OutputText, execution.Value!.FinalHumanResult, StringComparison.Ordinal);
        Assert.DoesNotContain("For your request:", execution.Value.FinalHumanResult, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecutableRestore_LiveTopologyDriftCannotInfluenceLearnedOutput()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var liveTopology = new InMemoryLogicalTopologyRegistry();
        var liveSubPhase = liveTopology.AddOrUpdateSubPhase(
            new LogicalSubPhase(
                manifest.SubPhaseId,
                manifest.PhaseId,
                "UNSIGNED_LIVE_NAME",
                "UNSIGNED_LIVE_PURPOSE",
                manifest.DomainTags,
                ["UNSIGNED_LIVE_PREDICATE"],
                ["unsigned-live-topology"]));
        Assert.True(liveSubPhase.IsSuccess, liveSubPhase.ErrorMessage);

        var execution = await LoadAndExecuteGeneratedFlowAsync(
            snapshot,
            liveTopology,
            "execute the restored signed capability",
            includeRuntimeTopology: true);

        Assert.True(execution.IsSuccess, execution.ErrorMessage);
        Assert.Contains(
            $"Sub-phase {manifest.SubPhaseId} ({manifest.TaskType})",
            execution.Value!.FinalHumanResult,
            StringComparison.Ordinal);
        Assert.Contains(
            $"Focus areas: {string.Join(", ", manifest.PredicateIds)}",
            execution.Value.FinalHumanResult,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "UNSIGNED_LIVE_NAME",
            execution.Value.FinalHumanResult,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "UNSIGNED_LIVE_PURPOSE",
            execution.Value.FinalHumanResult,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "UNSIGNED_LIVE_PREDICATE",
            execution.Value.FinalHumanResult,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ManifestInventory_WrongTypeOriginalPromptFailsClosedWithoutPromptLeak()
    {
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var manifest = Assert.Single(BuildValidTrustStateSnapshot(artifacts).GeneratedCapabilities);
        var manifestJson = JsonNode.Parse(JsonSerializer.Serialize(manifest))!.AsObject();
        manifestJson["OriginalPrompt"] = new JsonObject
        {
            ["secret"] = "DO_NOT_LEAK_THIS_PROMPT"
        };
        File.WriteAllText(
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName),
            manifestJson.ToJsonString());

        var result = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(artifacts.Root);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal("GENERATED_CAPABILITY_MANIFEST_INVALID", result.ErrorCode);
        Assert.Equal(
            "Generated capability manifest source #0001 is invalid.",
            result.ErrorMessage);
        Assert.DoesNotContain("DO_NOT_LEAK_THIS_PROMPT", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TeachingSessionBuilder_LoadsPriorSnapshotBeforeNextRow()
    {
        var checkpointRoot = Path.Combine(Path.GetTempPath(), $"teaching-session-{Guid.NewGuid():N}");
        var snapshotPath = Path.Combine(checkpointRoot, "bundle-registry-snapshot.json");
        var admissionAuthority =
            new RecordingLogicalCapabilityTrainingAdmissionAuthority();
        var replayVerification =
            LogicalCapabilityReplayVerificationCapability.Issue(
                admissionAuthority);
        Assert.True(
            replayVerification.IsSuccess,
            replayVerification.ErrorMessage);
        try
        {
            var rowOneSession = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                "bundle-teaching-session",
                checkpointRoot,
                snapshotPath,
                admissionAuthority,
                replayVerification.Value!);
            Assert.True(rowOneSession.IsSuccess, rowOneSession.ErrorMessage);
            var rowOneSubPhase = rowOneSession.Value!.Topology
                .ResolveSubPhase("4.1");
            Assert.True(rowOneSubPhase.IsSuccess, rowOneSubPhase.ErrorMessage);

            var rowOne = await new DefaultLogicalCapabilityTrainer(
                checkpointRoot,
                admissionAuthority: admissionAuthority).TrainAndRegisterAsync(
                new LogicalCapabilityTrainingRequest(
                    "row-one-teaching-session",
                    BuildRequest("row-one-teaching-session"),
                    [BuildKnowledgeEdgeBranch(
                        "4.1",
                        rowOneSubPhase.Value!.SubPhase)],
                    rowOneSession.Value.Topology,
                    rowOneSession.Value.Flows,
                    rowOneSession.Value.Units)
                {
                    Domain = Domain.PLAN
                });
            Assert.True(rowOne.IsSuccess, rowOne.ErrorMessage);
            Assert.True(rowOne.Value!.CapabilityRegistered);

            var saved = rowOneSession.Value.SaveSnapshot(1);
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            Assert.True(File.Exists(snapshotPath));

            var rowTwoSession = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                "bundle-teaching-session",
                checkpointRoot,
                snapshotPath,
                admissionAuthority,
                replayVerification.Value!);
            Assert.True(rowTwoSession.IsSuccess, rowTwoSession.ErrorMessage);

            Assert.Contains(rowTwoSession.Value!.Units.ListDescriptors(), descriptor =>
                descriptor.UnitRole == DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole &&
                descriptor.DomainTag == Domain.PLAN.ToString());
            Assert.Contains(rowTwoSession.Value.Flows.ListDescriptors(), descriptor =>
                descriptor.FlowId.StartsWith(DefaultLogicalCapabilityTrainer.GeneratedCapabilityFlowIdPrefix, StringComparison.Ordinal) &&
                descriptor.SubPhaseId == "4.1");

            var rowTwo = await rowTwoSession.Value.Assistant.RunAsync(
                "Implement the backend service and provider connector for the integration layer.");

            Assert.True(rowTwo.IsSuccess, rowTwo.ErrorMessage);
            Assert.Equal("PASS", rowTwo.Value!.OverallVerdict);
            Assert.Equal("True", rowTwo.Value.Metrics["retrieval_unit_selected"]);
            Assert.Equal("False", rowTwo.Value.Metrics["learned_unit_selected"]);
            Assert.False(rowTwo.Value.Metrics.ContainsKey("learned_unit_id"));
            Assert.False(rowTwo.Value.Metrics.ContainsKey("learned_unit_confidence"));
        }
        finally
        {
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    private static GeneratedCapabilityCheckpointManifest BuildInventoryManifest(
        string unitId,
        string domainTag,
        string subPhaseId)
    {
        return new GeneratedCapabilityCheckpointManifest(
            unitId,
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            domainTag,
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityVersion,
            nameof(LogicalUnitTrustState.Probationary),
            $"generated-capability-flow-{subPhaseId.Replace('.', '-')}",
            $"generated-capability-{subPhaseId.Replace('.', '-')}",
            subPhaseId.Split('.')[0],
            subPhaseId,
            "test-task",
            "training text",
            "PASS",
            $"example-{unitId}",
            ["IMPLEMENT"],
            ["software-development"],
            "policy.bin",
            "tokenizer.json",
            512,
            64,
            32,
            4,
            4,
            2,
            64,
            2,
            4,
            0,
            ["q_proj", "v_proj"],
            DateTimeOffset.UnixEpoch,
            UnitFamilyId: $"generated-capability-{domainTag.ToLowerInvariant()}");
    }

    private static TeachingUnitRegistryEntry BuildUnitEntry(
        GeneratedCapabilityCheckpointManifest manifest,
        long registrationOrder)
    {
        return new TeachingUnitRegistryEntry(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.Version,
            manifest.TrustState,
            false,
            typeof(string).AssemblyQualifiedName!,
            typeof(string).AssemblyQualifiedName!,
            registrationOrder,
            TeachingRegistrySnapshotKinds.GeneratedCapabilityUnit);
    }

    private static TeachingFlowRegistryEntry BuildFlowEntry(
        string flowId,
        GeneratedCapabilityCheckpointManifest manifest,
        long registrationOrder)
    {
        return new TeachingFlowRegistryEntry(
            flowId,
            manifest.ScenarioId,
            manifest.Version,
            typeof(string).AssemblyQualifiedName!,
            manifest.PhaseId,
            manifest.SubPhaseId,
            manifest.TaskType,
            manifest.DomainTags,
            registrationOrder,
            TeachingRegistrySnapshotKinds.GeneratedCapabilityFlow);
    }

    [Fact]
    public void OrdinaryGeneratedCapabilityCorrection_ContinuesTransformerOwnerFromProductRestore()
    {
        // This counts retrieval-memory builds only. It is not a DPO or LoRA optimizer update.
        var retrievalTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting =
            () => retrievalTrains++;
        LoadableTrustStateArtifacts? artifacts = null;
        IDisposable? admissionLease = null;
        try
        {
            // Reuse the existing tiny saved owner. This does not fit a new model.
            artifacts = CreateLoadableTrustStateArtifacts();
            var snapshot = BuildTwoRowTrustBoundarySnapshot(artifacts);
            var sourceManifest = Assert.Single(snapshot.GeneratedCapabilities);
            var manifestPath = Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            var saved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                sourceManifest,
                manifestPath);
            Assert.True(saved.IsSuccess, saved.ErrorMessage);

            var units = new InMemoryLogicalUnitRegistry();
            var flows = new InMemoryLogicalFlowRegistry();
            var writer = new TransformerEmbeddingKnnAddressedCorrectionWriter(units);
            var authority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            var lease = authority.AcquireTrainingLease(null!);
            Assert.True(lease.IsSuccess, lease.ErrorMessage);
            admissionLease = lease.Value;
            var capabilities = lease.Value!.IssueAdmissionCapabilities();
            Assert.True(capabilities.IsSuccess, capabilities.ErrorMessage);
            writer.RememberBundleSeal(capabilities.Value!);

            // The session application receives this same writer. The generic store is not hand-filled.
            var application = new AnsweredDeliveryCorrectionApplication<string>(
                units,
                new KnnAddressedCorrectionLessonStore<string>(),
                Path.Combine(artifacts.Root, "answered-delivery-journal"),
                writer);
            Assert.Same(writer, application.TransformerOwnerWriter);

            // Product restore admits the owner. This is not RegisterOwner on the generic store.
            var loaded = TeachingRegistryPersistence.LoadIntoRegistries(
                snapshot,
                BuildTopologyWithSubPhase41(),
                units,
                flows,
                deliveryLedger: null,
                transformerOwnerWriter: writer,
                replayVerificationCapability: IssueReplayVerificationCapability());
            Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
            Assert.Equal(1, retrievalTrains);

            var restored = units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var restoredOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(restored.Value!.Unit);
            var restoredRuntime = restoredOwner.GetServingRuntime();
            var owner = new AddressedCorrectionOwnerIdentity(
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.UnitId,
                restored.Value.Descriptor.UnitRole,
                restored.Value.Descriptor.Version,
                restored.Value.Descriptor.RegistrationOrder,
                "trust-boundary-before-correction");
            var material = new AddressedCorrectionAnsweredMaterial<string>(
                "trust-boundary-delivery",
                "Implement the backend service.",
                "PASS",
                "PASS",
                ["IMPLEMENT"]);

            // The generic writer still refuses this family before it reads a corpus.
            var genericWriter = new RegistryAddressedCorrectionWriter<string>(
                units,
                new KnnAddressedCorrectionLessonStore<string>());
            var familyRefusal = genericWriter.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.OwnerFamilyNotContinuableErrorCode,
                familyRefusal.ErrorCode);
            Assert.Equal(1, retrievalTrains);

            // A separate writer records the refusals. It does not replace the restored admission.
            var probe = new TransformerEmbeddingKnnAddressedCorrectionWriter(new InMemoryLogicalUnitRegistry());
            var missingModel = probe.AdmitOwner(
                restoredOwner,
                sourceManifest,
                manifestPath,
                model: null,
                tokenizer: restoredRuntime.Tokenizer);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.RuntimeRequiredErrorCode,
                missingModel.ErrorCode);
            var missingModelTrain = probe.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.RuntimeRequiredErrorCode,
                missingModelTrain.ErrorCode);

            var missingTokenizer = probe.AdmitOwner(
                restoredOwner,
                sourceManifest,
                manifestPath,
                restoredRuntime.Model,
                tokenizer: null);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.RuntimeRequiredErrorCode,
                missingTokenizer.ErrorCode);
            var missingTokenizerTrain = probe.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.RuntimeRequiredErrorCode,
                missingTokenizerTrain.ErrorCode);

            var unsupportedPolicy = probe.AdmitOwner(
                restoredOwner,
                sourceManifest,
                manifestPath,
                restoredRuntime.Model,
                restoredRuntime.Tokenizer,
                KnnAnswerSnapshot.DeclaredShared<string>(),
                candidatePrinciples: null);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.UnsupportedPolicyErrorCode,
                unsupportedPolicy.ErrorCode);
            var unsupportedTrain = probe.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.UnsupportedPolicyErrorCode,
                unsupportedTrain.ErrorCode);
            Assert.Equal(1, retrievalTrains);

            // The routed session writer trains the corrected full corpus through the product admission.
            var trained = application.RoutedCorrectionWriter.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.True(trained.IsSuccess, trained.ErrorMessage);
            var correctedOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                trained.Value!.CorrectedUnit);
            Assert.Equal(2, correctedOwner.Manifest.TrainingExampleCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Same(restoredRuntime.Model, correctedOwner.GetServingRuntime().Model);
            Assert.Same(restoredRuntime.Tokenizer, correctedOwner.GetServingRuntime().Tokenizer);
            Assert.Equal(2, retrievalTrains);

            var published = application.RoutedCorrectionWriter.PublishCorrectedOwner(
                trained.Value,
                CancellationToken.None);
            Assert.True(published.IsSuccess, published.ErrorMessage);
            Assert.Equal("1.0.1", published.Value!.Version);
            Assert.NotEqual(owner.RegistrationOrder, published.Value.RegistrationOrder);

            var latest = units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(latest.IsSuccess, latest.ErrorMessage);
            Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(latest.Value!.Unit);
            Assert.False(latest.Value.Descriptor.IsLearned);
            Assert.Equal(published.Value.Version, latest.Value.Descriptor.Version);
            Assert.Equal(published.Value.RegistrationOrder, latest.Value.Descriptor.RegistrationOrder);
            Assert.Equal(
                1,
                units.ListDescriptors().Count(descriptor => descriptor.UnitId == sourceManifest.UnitId));

            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(artifacts.Root);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var correctedManifest = inventory.Value!.ByUnitId[sourceManifest.UnitId];
            Assert.Equal("1.0.1", correctedManifest.Version);
            Assert.Equal(published.Value.RegistrationOrder, correctedManifest.UnitRegistrationOrder);
            Assert.Equal("PASS", correctedManifest.OutputText);
            Assert.Equal(2, correctedManifest.KnnExamples!.Count);
            Assert.Contains(
                correctedManifest.KnnExamples,
                example => example.ExampleId == "trust-boundary-example" && example.OutputText == "review then sign");
            Assert.Contains(
                correctedManifest.KnnExamples,
                example => example.ExampleId == "trust-boundary-neighbor" && example.OutputText == "archive");
            Assert.Equal(2, retrievalTrains);
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            admissionLease?.Dispose();
            artifacts?.Dispose();
        }
    }

    // Ordinary session: one addressed correction gets its own publication right.
    // The builder does not call RememberBundleSeal, and this case does not fit a new model.
    [Fact]
    public async Task OrdinarySession_PublishesAddressedCorrectionWithItsOwnLease()
    {
        // Retrieval-memory builds are counted apart from DPO and LoRA optimizer updates.
        var retrievalTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting =
            () => retrievalTrains++;
        LoadableTrustStateArtifacts? artifacts = null;
        try
        {
            // The previous two-row owner. This helper does not start a new capability fit.
            artifacts = CreateLoadableTrustStateArtifacts();
            var snapshot = BuildTwoRowTrustBoundarySnapshot(artifacts);
            var sourceManifest = Assert.Single(snapshot.GeneratedCapabilities);
            var originalExecutable = sourceManifest.ExecutableManifestAttestation;
            var originalReplay = sourceManifest.ReplayAttestation;
            Assert.NotNull(originalExecutable);
            Assert.NotNull(originalReplay);
            Assert.False(string.IsNullOrWhiteSpace(sourceManifest.KnnCorpusSha256));

            // Boundary with no retrieval Train: issue, release, null, and revoked.
            var boundaryAuthority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            var boundaryAdmission = new AddressedCorrectionPublicationAdmission(
                sourceManifest.UnitId,
                sourceManifest.Version,
                originalExecutable!.ExecutableManifestSha256,
                originalReplay,
                originalExecutable,
                "trust-boundary-delivery",
                sourceManifest.TrainingText,
                sourceManifest.OutputText,
                sourceManifest.ExampleId,
                "review then sign",
                sourceManifest.KnnCorpusSha256);
            var issued = boundaryAuthority.AcquireAddressedCorrectionPublicationLease(
                boundaryAdmission);
            Assert.True(issued.IsSuccess, issued.ErrorMessage);
            Assert.Equal(1, boundaryAuthority.PublicationLeaseCount);
            Assert.Equal(0, boundaryAuthority.LeaseCount);
            issued.Value!.Dispose();
            Assert.Equal(1, boundaryAuthority.PublicationLeaseReleaseCount);
            var sealedAfterRelease = issued.Value.SealThisPublication(
                originalExecutable.ExecutableManifestSha256,
                sourceManifest.KnnCorpusSha256!,
                sourceManifest.UnitId,
                sourceManifest.Version,
                "trust-boundary-delivery",
                sourceManifest.ExampleId,
                "review then sign",
                originalReplay!);
            Assert.Equal(
                AddressedCorrectionPublicationAdmission.LeaseRevokedErrorCode,
                sealedAfterRelease.ErrorCode);

            var nullAdmission = boundaryAuthority.AcquireAddressedCorrectionPublicationLease(null);
            Assert.Equal(
                AddressedCorrectionPublicationAdmission.RequiredErrorCode,
                nullAdmission.ErrorCode);
            Assert.Equal(1, boundaryAuthority.PublicationLeaseCount);

            var revokedAuthority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            revokedAuthority.RevokeAddressedCorrectionPublication();
            var revoked = revokedAuthority.AcquireAddressedCorrectionPublicationLease(
                boundaryAdmission);
            Assert.Equal(
                AddressedCorrectionPublicationAdmission.LeaseRevokedErrorCode,
                revoked.ErrorCode);
            Assert.Equal(0, revokedAuthority.PublicationLeaseCount);
            Assert.Equal(0, revokedAuthority.LeaseCount);

            var nullWriter = new TransformerEmbeddingKnnAddressedCorrectionWriter(
                new InMemoryLogicalUnitRegistry(),
                admissionAuthority: null);
            var supplierRefusal = nullWriter.TrainCorrectedOwner(
                null!,
                null!,
                null!,
                sourceManifest.ExampleId,
                "review then sign",
                CancellationToken.None);
            Assert.Equal(
                TransformerEmbeddingKnnAddressedCorrectionWriter.PublicationSupplierRequiredErrorCode,
                supplierRefusal.ErrorCode);
            Assert.Equal(0, retrievalTrains);

            // The ordinary builder opens the saved owner. No manual bundle seal is stored.
            // The lifecycle seeder already owns the low flow orders, so this saved flow takes a free one.
            const long sessionFlowOrder = 10_000;
            var sessionManifest = WithExecutableManifestAttestation(sourceManifest with
            {
                FlowRegistrationOrder = sessionFlowOrder
            });
            var sessionSnapshot = snapshot with
            {
                Flows = [Assert.Single(snapshot.Flows) with { RegistrationOrder = sessionFlowOrder }],
                GeneratedCapabilities = [sessionManifest]
            };
            var manifestPath = Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            var manifestSaved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                sessionManifest,
                manifestPath);
            Assert.True(manifestSaved.IsSuccess, manifestSaved.ErrorMessage);
            var snapshotPath = Path.Combine(artifacts.Root, "bundle-registry-snapshot.json");
            var snapshotSaved = TeachingRegistryPersistence.Save(sessionSnapshot, snapshotPath);
            Assert.True(snapshotSaved.IsSuccess, snapshotSaved.ErrorMessage);

            var authority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            using var publicationBarrier = new CandidatePublicationBarrierAuthority(authority);
            var manifestBeforePublish = File.ReadAllText(manifestPath);
            var replayVerification = LogicalCapabilityReplayVerificationCapability.Issue(authority);
            Assert.True(replayVerification.IsSuccess, replayVerification.ErrorMessage);
            var session = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                sessionSnapshot.BundleId,
                artifacts.Root,
                snapshotPath,
                publicationBarrier,
                replayVerification.Value!);
            Assert.True(session.IsSuccess, session.ErrorMessage);
            Assert.Equal(1, retrievalTrains);
            Assert.Equal(0, authority.LeaseCount);
            Assert.Equal(0, authority.PublicationLeaseCount);

            var restored = session.Value!.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var restoredOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                restored.Value!.Unit);
            var restoredRuntime = restoredOwner.GetServingRuntime();
            var application = session.Value.ShownAnswerConfirmation;
            Assert.NotNull(application);
            var owner = new AddressedCorrectionOwnerIdentity(
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.UnitId,
                restored.Value.Descriptor.UnitRole,
                restored.Value.Descriptor.Version,
                restored.Value.Descriptor.RegistrationOrder,
                "ordinary-session-before-correction");
            var material = new AddressedCorrectionAnsweredMaterial<string>(
                "trust-boundary-delivery",
                "Implement the backend service.",
                "PASS",
                "PASS",
                ["IMPLEMENT"]);

            var trained = application!.RoutedCorrectionWriter.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.True(trained.IsSuccess, trained.ErrorMessage);
            Assert.Equal(2, retrievalTrains);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(0, authority.PublicationLeaseReleaseCount);
            Assert.Equal(0, authority.LeaseCount);
            Assert.Equal(0, authority.PermitCount);

            var correctedOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                trained.Value!.CorrectedUnit);
            Assert.Equal(2, correctedOwner.Manifest.TrainingExampleCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Same(restoredRuntime.Model, correctedOwner.GetServingRuntime().Model);
            Assert.Same(restoredRuntime.Tokenizer, correctedOwner.GetServingRuntime().Tokenizer);

            // The first publisher owns the candidate before entering its external seal callback.
            var firstPublish = Task.Run(() => application.RoutedCorrectionWriter.PublishCorrectedOwner(
                trained.Value, CancellationToken.None));
            OperationResult<AddressedCorrectionOwnerIdentity> published;
            try
            {
                await publicationBarrier.SealEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));
                var competingPublish = await Task.Run(() => application.RoutedCorrectionWriter.PublishCorrectedOwner(
                    trained.Value, CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(30));
                Assert.Equal(RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                    competingPublish.ErrorCode);
                var competingRelease = await Task.Run(() => application.RoutedCorrectionWriter.ReleaseOwnPreparedCandidate(
                    trained.Value)).WaitAsync(TimeSpan.FromSeconds(30));
                Assert.True(competingRelease.IsSuccess, competingRelease.ErrorMessage);
                Assert.False(competingRelease.Value);
                Assert.Equal(1, publicationBarrier.SealCalls);
                Assert.Equal(0, publicationBarrier.DisposeCalls);
                Assert.Equal(0, authority.PublicationLeaseReleaseCount);
                Assert.Equal(File.ReadAllText(manifestPath), manifestBeforePublish);
                Assert.Equal(owner.RegistrationOrder,
                    session.Value.Units.ResolveLatestById<string, string>(owner.UnitId).Value!.Descriptor.RegistrationOrder);
            }
            finally
            {
                publicationBarrier.ContinueSeal.Set();
                published = await firstPublish.WaitAsync(TimeSpan.FromSeconds(30));
            }
            Assert.True(published.IsSuccess, published.ErrorMessage);
            Assert.Equal(1, publicationBarrier.DisposeCalls);
            var repeatedPublish = application.RoutedCorrectionWriter.PublishCorrectedOwner(
                trained.Value, CancellationToken.None);
            Assert.Equal(RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                repeatedPublish.ErrorCode);
            Assert.Equal(1, publicationBarrier.SealCalls);
            Assert.Equal("1.0.1", published.Value!.Version);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            Assert.Equal(2, retrievalTrains);
            Assert.Equal(0, authority.LeaseCount);

            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(
                artifacts.Root);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var correctedManifest = inventory.Value!.ByUnitId[sourceManifest.UnitId];
            Assert.Equal("1.0.1", correctedManifest.Version);
            Assert.Equal(sourceManifest.TokenizerSha256, correctedManifest.TokenizerSha256);
            Assert.Equal(sourceManifest.PolicyCheckpointSha256, correctedManifest.PolicyCheckpointSha256);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);
            Assert.Contains(
                correctedManifest.KnnExamples!,
                example => example.ExampleId == "trust-boundary-example" &&
                           example.OutputText == "review then sign");
            Assert.Contains(
                correctedManifest.KnnExamples!,
                example => example.ExampleId == "trust-boundary-neighbor" &&
                           example.OutputText == "archive");

            var savedAfterCorrection = session.Value.SaveSnapshot(2);
            Assert.True(savedAfterCorrection.IsSuccess, savedAfterCorrection.ErrorMessage);
            var reopened = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                sessionSnapshot.BundleId,
                artifacts.Root,
                snapshotPath,
                authority,
                replayVerification.Value!);
            Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
            var reread = reopened.Value!.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(reread.IsSuccess, reread.ErrorMessage);
            Assert.Equal(published.Value.Version, reread.Value!.Descriptor.Version);
            Assert.Equal(published.Value.RegistrationOrder, reread.Value.Descriptor.RegistrationOrder);
            var rereadOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(reread.Value.Unit);
            Assert.Equal(2, rereadOwner.Manifest.TrainingExampleCount);
            Assert.Equal(0, rereadOwner.Manifest.DpoStepCount);
            Assert.Equal(0, rereadOwner.Manifest.LoraAdapterCount);
            // The reopen rebuilds retrieval memory and does not issue another publication right.
            Assert.Equal(3, retrievalTrains);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            Assert.Equal(0, authority.LeaseCount);
            Assert.Equal(0, authority.PermitCount);
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            artifacts?.Dispose();
        }
    }

    // The same ordinary session prepares one candidate, then publish is already cancelled.
    // The named refusal must release that one publication right and leave the saved version in place.
    [Fact]
    public void OrdinarySession_CancelledPublishReleasesPreparedCandidateLeaseBeforeWrite()
    {
        // Retrieval-memory builds are counted apart from DPO and LoRA optimizer updates.
        var retrievalTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting =
            () => retrievalTrains++;
        LoadableTrustStateArtifacts? artifacts = null;
        try
        {
            // The previous two-row owner. This helper does not start a new capability fit.
            artifacts = CreateLoadableTrustStateArtifacts();
            var snapshot = BuildTwoRowTrustBoundarySnapshot(artifacts);
            var sourceManifest = Assert.Single(snapshot.GeneratedCapabilities);
            const long sessionFlowOrder = 10_000;
            var sessionManifest = WithExecutableManifestAttestation(sourceManifest with
            {
                FlowRegistrationOrder = sessionFlowOrder
            });
            var sessionSnapshot = snapshot with
            {
                Flows = [Assert.Single(snapshot.Flows) with { RegistrationOrder = sessionFlowOrder }],
                GeneratedCapabilities = [sessionManifest]
            };
            var manifestPath = Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            var manifestSaved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                sessionManifest,
                manifestPath);
            Assert.True(manifestSaved.IsSuccess, manifestSaved.ErrorMessage);
            var snapshotPath = Path.Combine(artifacts.Root, "bundle-registry-snapshot.json");
            var snapshotSaved = TeachingRegistryPersistence.Save(sessionSnapshot, snapshotPath);
            Assert.True(snapshotSaved.IsSuccess, snapshotSaved.ErrorMessage);

            var authority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            var replayVerification = LogicalCapabilityReplayVerificationCapability.Issue(authority);
            Assert.True(replayVerification.IsSuccess, replayVerification.ErrorMessage);
            var session = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                sessionSnapshot.BundleId,
                artifacts.Root,
                snapshotPath,
                authority,
                replayVerification.Value!);
            Assert.True(session.IsSuccess, session.ErrorMessage);

            var restored = session.Value!.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var restoredOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                restored.Value!.Unit);
            var application = session.Value.ShownAnswerConfirmation;
            Assert.NotNull(application);
            var owner = new AddressedCorrectionOwnerIdentity(
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.UnitId,
                restored.Value.Descriptor.UnitRole,
                restored.Value.Descriptor.Version,
                restored.Value.Descriptor.RegistrationOrder,
                "ordinary-session-before-cancelled-publish");
            var material = new AddressedCorrectionAnsweredMaterial<string>(
                "trust-boundary-delivery",
                "Implement the backend service.",
                "PASS",
                "PASS",
                ["IMPLEMENT"]);
            var publishedVersionBefore = restored.Value.Descriptor.Version;

            var trained = application!.RoutedCorrectionWriter.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.True(trained.IsSuccess, trained.ErrorMessage);
            var trainsAfterPrepare = retrievalTrains;
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(0, authority.PublicationLeaseReleaseCount);
            var correctedOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                trained.Value!.CorrectedUnit);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);

            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            var published = application.RoutedCorrectionWriter.PublishCorrectedOwner(
                trained.Value,
                cancelled.Token);

            Assert.False(published.IsSuccess);
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.CancelledErrorCode,
                published.ErrorCode);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            Assert.Equal(trainsAfterPrepare, retrievalTrains);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);

            // A terminal refusal consumes the candidate as well as releasing its lease.
            var retry = application.RoutedCorrectionWriter.PublishCorrectedOwner(trained.Value, CancellationToken.None);
            Assert.Equal(RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode, retry.ErrorCode);
            Assert.False(application.RoutedCorrectionWriter.ReleaseOwnPreparedCandidate(trained.Value).Value);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);

            var latest = session.Value.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(latest.IsSuccess, latest.ErrorMessage);
            Assert.Equal(publishedVersionBefore, latest.Value!.Descriptor.Version);
            Assert.Equal(owner.RegistrationOrder, latest.Value.Descriptor.RegistrationOrder);
            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(
                artifacts.Root);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var savedManifest = inventory.Value!.ByUnitId[sourceManifest.UnitId];
            Assert.Equal(publishedVersionBefore, savedManifest.Version);
            Assert.DoesNotContain(
                savedManifest.KnnExamples!,
                example => example.OutputText == "review then sign");
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            artifacts?.Dispose();
        }
    }

    // The same ordinary session lets the coordinator prepare one candidate.
    // The coordinator's second owner lookup then fails. That exit keeps the original refusal,
    // releases the one prepared publication right, and does not write a manifest or train again.
    [Fact]
    public async Task OrdinarySession_FailedOwnerRecheckReleasesPreparedCandidateLeaseBeforeWrite()
    {
        // Retrieval-memory builds are counted apart from DPO and LoRA optimizer updates.
        var retrievalTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting =
            () => retrievalTrains++;
        LoadableTrustStateArtifacts? artifacts = null;
        try
        {
            // The previous two-row owner. This helper does not start a new capability fit.
            artifacts = CreateLoadableTrustStateArtifacts();
            var snapshot = BuildTwoRowTrustBoundarySnapshot(artifacts);
            var sourceManifest = Assert.Single(snapshot.GeneratedCapabilities);
            const long sessionFlowOrder = 10_000;
            var sessionManifest = WithExecutableManifestAttestation(sourceManifest with
            {
                FlowRegistrationOrder = sessionFlowOrder
            });
            var sessionSnapshot = snapshot with
            {
                Flows = [Assert.Single(snapshot.Flows) with { RegistrationOrder = sessionFlowOrder }],
                GeneratedCapabilities = [sessionManifest]
            };
            var manifestPath = Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            var manifestSaved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                sessionManifest,
                manifestPath);
            Assert.True(manifestSaved.IsSuccess, manifestSaved.ErrorMessage);
            var snapshotPath = Path.Combine(artifacts.Root, "bundle-registry-snapshot.json");
            var snapshotSaved = TeachingRegistryPersistence.Save(sessionSnapshot, snapshotPath);
            Assert.True(snapshotSaved.IsSuccess, snapshotSaved.ErrorMessage);

            var authority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            var replayVerification = LogicalCapabilityReplayVerificationCapability.Issue(authority);
            Assert.True(replayVerification.IsSuccess, replayVerification.ErrorMessage);
            var session = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                sessionSnapshot.BundleId,
                artifacts.Root,
                snapshotPath,
                authority,
                replayVerification.Value!);
            Assert.True(session.IsSuccess, session.ErrorMessage);

            var restored = session.Value!.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var restoredOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                restored.Value!.Unit);
            var application = session.Value.ShownAnswerConfirmation;
            Assert.NotNull(application);
            var owner = new AddressedCorrectionOwnerIdentity(
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.UnitId,
                restored.Value.Descriptor.UnitRole,
                restored.Value.Descriptor.Version,
                restored.Value.Descriptor.RegistrationOrder,
                "ordinary-session-before-failed-owner-recheck");
            var material = new AddressedCorrectionAnsweredMaterial<string>(
                "trust-boundary-delivery",
                "Implement the backend service.",
                "PASS",
                "PASS",
                ["IMPLEMENT"]);
            var publishedVersionBefore = restored.Value.Descriptor.Version;
            var trainsAfterOpen = retrievalTrains;
            Assert.Equal(0, authority.PublicationLeaseCount);
            Assert.Equal(0, authority.PublicationLeaseReleaseCount);
            Assert.Equal(0, restoredOwner.Manifest.DpoStepCount);
            Assert.Equal(0, restoredOwner.Manifest.LoraAdapterCount);

            // The first lookup reads the live owner. The second lookup fails before publication.
            var trainsAtFailedRecheck = 0;
            var directory = new SecondOwnerLookupFailsDirectory(
                new LogicalUnitRegistryAddressedCorrectionDirectory<string>(session.Value.Units),
                () => trainsAtFailedRecheck = retrievalTrains);
            var coordinator = new KnnAddressedCorrectionCoordinator<string>(
                directory,
                application!.RoutedCorrectionWriter,
                Path.Combine(artifacts.Root, "failed-owner-recheck-journal"));
            var refusal = await coordinator.ApplyAsync(new AddressedCorrection<string>(
                "ordinary-session-failed-recheck-run",
                "ordinary-session-failed-recheck-feedback",
                owner,
                new AddressedCorrectionResponseEvidence(
                    "ordinary-session-failed-recheck-run",
                    owner.UnitId,
                    owner.DomainTag,
                    owner.Version,
                    owner.RegistrationOrder,
                    owner.TrainedStateIdentity),
                material,
                "trust-boundary-example",
                "review then sign"));

            Assert.False(refusal.IsSuccess);
            Assert.Equal(
                KnnAddressedCorrectionCoordinator<string>.OwnerMovedBeforePublicationErrorCode,
                refusal.ErrorCode);
            Assert.Equal(
                $"Выбранного владельца '{owner.UnitId}' перед публикацией в справочнике нет: " +
                SecondOwnerLookupFailsDirectory.Diagnostic,
                refusal.ErrorMessage);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            // The prepare builds retrieval memory once. The failed exit does not build it again.
            Assert.Equal(trainsAfterOpen + 1, trainsAtFailedRecheck);
            Assert.Equal(trainsAtFailedRecheck, retrievalTrains);
            Assert.Equal(0, restoredOwner.Manifest.DpoStepCount);
            Assert.Equal(0, restoredOwner.Manifest.LoraAdapterCount);

            var latest = session.Value.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(latest.IsSuccess, latest.ErrorMessage);
            Assert.Equal(publishedVersionBefore, latest.Value!.Descriptor.Version);
            Assert.Equal(owner.RegistrationOrder, latest.Value.Descriptor.RegistrationOrder);
            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(
                artifacts.Root);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var savedManifest = inventory.Value!.ByUnitId[sourceManifest.UnitId];
            Assert.Equal(publishedVersionBefore, savedManifest.Version);
            Assert.DoesNotContain(
                savedManifest.KnnExamples!,
                example => example.OutputText == "review then sign");
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            artifacts?.Dispose();
        }
    }

    // The same ordinary session prepares one candidate, then the second owner lookup fails.
    // The journal root is an existing file, so the attempt write fails. That exit still releases
    // the one publication lease and drops the pending candidate. A failed write is not a saved
    // repeat-training record.
    [Fact]
    public async Task OrdinarySession_FailedOwnerRecheckJournalWriteFailureReleasesPreparedCandidate()
    {
        // Retrieval-memory builds are counted apart from DPO and LoRA optimizer updates.
        var retrievalTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting =
            () => retrievalTrains++;
        LoadableTrustStateArtifacts? artifacts = null;
        try
        {
            // The previous two-row owner. This helper does not start a new capability fit.
            artifacts = CreateLoadableTrustStateArtifacts();
            var snapshot = BuildTwoRowTrustBoundarySnapshot(artifacts);
            var sourceManifest = Assert.Single(snapshot.GeneratedCapabilities);
            const long sessionFlowOrder = 10_000;
            var sessionManifest = WithExecutableManifestAttestation(sourceManifest with
            {
                FlowRegistrationOrder = sessionFlowOrder
            });
            var sessionSnapshot = snapshot with
            {
                Flows = [Assert.Single(snapshot.Flows) with { RegistrationOrder = sessionFlowOrder }],
                GeneratedCapabilities = [sessionManifest]
            };
            var manifestPath = Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            var manifestSaved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                sessionManifest,
                manifestPath);
            Assert.True(manifestSaved.IsSuccess, manifestSaved.ErrorMessage);
            var snapshotPath = Path.Combine(artifacts.Root, "bundle-registry-snapshot.json");
            var snapshotSaved = TeachingRegistryPersistence.Save(sessionSnapshot, snapshotPath);
            Assert.True(snapshotSaved.IsSuccess, snapshotSaved.ErrorMessage);

            var authority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            var replayVerification = LogicalCapabilityReplayVerificationCapability.Issue(authority);
            Assert.True(replayVerification.IsSuccess, replayVerification.ErrorMessage);
            var session = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                sessionSnapshot.BundleId,
                artifacts.Root,
                snapshotPath,
                authority,
                replayVerification.Value!);
            Assert.True(session.IsSuccess, session.ErrorMessage);

            var restored = session.Value!.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var restoredOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                restored.Value!.Unit);
            var application = session.Value.ShownAnswerConfirmation;
            Assert.NotNull(application);
            var owner = new AddressedCorrectionOwnerIdentity(
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.UnitId,
                restored.Value.Descriptor.UnitRole,
                restored.Value.Descriptor.Version,
                restored.Value.Descriptor.RegistrationOrder,
                "ordinary-session-before-failed-journal-write");
            var material = new AddressedCorrectionAnsweredMaterial<string>(
                "trust-boundary-delivery",
                "Implement the backend service.",
                "PASS",
                "PASS",
                ["IMPLEMENT"]);
            var publishedVersionBefore = restored.Value.Descriptor.Version;
            var unitRegistrationOrderBefore = restored.Value.Descriptor.RegistrationOrder;
            var trainsAfterOpen = retrievalTrains;
            Assert.Equal(0, authority.PublicationLeaseCount);
            Assert.Equal(0, authority.PublicationLeaseReleaseCount);
            Assert.Equal(0, restoredOwner.Manifest.DpoStepCount);
            Assert.Equal(0, restoredOwner.Manifest.LoraAdapterCount);

            // The first lookup reads the live owner. The second lookup fails before publication.
            var trainsAtFailedRecheck = 0;
            var directory = new SecondOwnerLookupFailsDirectory(
                new LogicalUnitRegistryAddressedCorrectionDirectory<string>(session.Value.Units),
                () => trainsAtFailedRecheck = retrievalTrains);
            // An existing file cannot be created as the journal directory, so the attempt write fails.
            var journalRoot = Path.Combine(artifacts.Root, "failed-owner-recheck-journal-not-a-directory");
            File.WriteAllText(journalRoot, "journal root is a file");
            var writer = new RememberingPreparedCandidateWriter(application!.RoutedCorrectionWriter);
            var coordinator = new KnnAddressedCorrectionCoordinator<string>(
                directory,
                writer,
                journalRoot);
            var refusal = await coordinator.ApplyAsync(new AddressedCorrection<string>(
                "ordinary-session-failed-journal-run",
                "ordinary-session-failed-journal-feedback",
                owner,
                new AddressedCorrectionResponseEvidence(
                    "ordinary-session-failed-journal-run",
                    owner.UnitId,
                    owner.DomainTag,
                    owner.Version,
                    owner.RegistrationOrder,
                    owner.TrainedStateIdentity),
                material,
                "trust-boundary-example",
                "review then sign"));

            Assert.False(refusal.IsSuccess);
            Assert.Equal(
                AddressedCorrectionDeliveryJournal.WriteFailedErrorCode,
                refusal.ErrorCode);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            // The prepare builds retrieval memory once. The failed journal exit does not build it again.
            Assert.Equal(trainsAfterOpen + 1, trainsAtFailedRecheck);
            Assert.Equal(trainsAtFailedRecheck, retrievalTrains);
            var prepared = writer.PreparedCandidate;
            Assert.NotNull(prepared);
            var correctedOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                prepared!.CorrectedUnit);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);
            Assert.Equal(0, restoredOwner.Manifest.DpoStepCount);
            Assert.Equal(0, restoredOwner.Manifest.LoraAdapterCount);

            // The pending row is gone, so a later publish of this same candidate does not write.
            var laterPublish = writer.PublishCorrectedOwner(prepared, CancellationToken.None);
            Assert.False(laterPublish.IsSuccess);
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                laterPublish.ErrorCode);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            Assert.Equal(trainsAtFailedRecheck, retrievalTrains);

            var latest = session.Value.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(latest.IsSuccess, latest.ErrorMessage);
            Assert.Equal(publishedVersionBefore, latest.Value!.Descriptor.Version);
            Assert.Equal(unitRegistrationOrderBefore, latest.Value.Descriptor.RegistrationOrder);
            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(
                artifacts.Root);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var savedManifest = inventory.Value!.ByUnitId[sourceManifest.UnitId];
            Assert.Equal(publishedVersionBefore, savedManifest.Version);
            Assert.Equal((long?)unitRegistrationOrderBefore, savedManifest.UnitRegistrationOrder);
            Assert.DoesNotContain(
                savedManifest.KnnExamples!,
                example => example.OutputText == "review then sign");
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            artifacts?.Dispose();
        }
    }

    // The same ordinary session prepares one candidate, then the live flow registration is gone.
    // Publication must refuse that flow before the manifest file and the unit registration change.
    [Fact]
    public void OrdinarySession_MissingFlowRegistrationRefusesPreparedCandidateBeforeWrite()
    {
        // Retrieval-memory builds are counted apart from DPO and LoRA optimizer updates.
        var retrievalTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting =
            () => retrievalTrains++;
        LoadableTrustStateArtifacts? artifacts = null;
        try
        {
            // The previous two-row owner. This helper does not start a new capability fit.
            artifacts = CreateLoadableTrustStateArtifacts();
            var snapshot = BuildTwoRowTrustBoundarySnapshot(artifacts);
            var sourceManifest = Assert.Single(snapshot.GeneratedCapabilities);
            const long sessionFlowOrder = 10_000;
            var sessionManifest = WithExecutableManifestAttestation(sourceManifest with
            {
                FlowRegistrationOrder = sessionFlowOrder
            });
            var sessionSnapshot = snapshot with
            {
                Flows = [Assert.Single(snapshot.Flows) with { RegistrationOrder = sessionFlowOrder }],
                GeneratedCapabilities = [sessionManifest]
            };
            var manifestPath = Path.Combine(
                artifacts.Root,
                TeachingRegistryPersistence.GeneratedCapabilityManifestFileName);
            var manifestSaved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
                sessionManifest,
                manifestPath);
            Assert.True(manifestSaved.IsSuccess, manifestSaved.ErrorMessage);
            var snapshotPath = Path.Combine(artifacts.Root, "bundle-registry-snapshot.json");
            var snapshotSaved = TeachingRegistryPersistence.Save(sessionSnapshot, snapshotPath);
            Assert.True(snapshotSaved.IsSuccess, snapshotSaved.ErrorMessage);

            var authority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();
            var replayVerification = LogicalCapabilityReplayVerificationCapability.Issue(authority);
            Assert.True(replayVerification.IsSuccess, replayVerification.ErrorMessage);
            var session = TeachingSessionBuilder.Open(
                new TeachingNullSessionStorage(),
                sessionSnapshot.BundleId,
                artifacts.Root,
                snapshotPath,
                authority,
                replayVerification.Value!);
            Assert.True(session.IsSuccess, session.ErrorMessage);

            var restored = session.Value!.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var restoredOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                restored.Value!.Unit);
            var application = session.Value.ShownAnswerConfirmation;
            Assert.NotNull(application);
            var owner = new AddressedCorrectionOwnerIdentity(
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.DomainTag,
                restored.Value.Descriptor.UnitId,
                restored.Value.Descriptor.UnitRole,
                restored.Value.Descriptor.Version,
                restored.Value.Descriptor.RegistrationOrder,
                "ordinary-session-before-missing-flow");
            var material = new AddressedCorrectionAnsweredMaterial<string>(
                "trust-boundary-delivery",
                "Implement the backend service.",
                "PASS",
                "PASS",
                ["IMPLEMENT"]);
            var publishedVersionBefore = restored.Value.Descriptor.Version;

            var trained = application!.RoutedCorrectionWriter.TrainCorrectedOwner(
                restoredOwner,
                owner,
                material,
                "trust-boundary-example",
                "review then sign",
                CancellationToken.None);
            Assert.True(trained.IsSuccess, trained.ErrorMessage);
            var trainsAfterPrepare = retrievalTrains;
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(0, authority.PublicationLeaseReleaseCount);
            var correctedOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                trained.Value!.CorrectedUnit);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);
            var ownerFlow = Assert.Single(
                session.Value.Flows.ListDescriptors(),
                descriptor => descriptor.FlowId == sourceManifest.FlowId);
            Assert.Equal(publishedVersionBefore, ownerFlow.Version);
            Assert.Equal(sessionFlowOrder, ownerFlow.RegistrationOrder);

            // The second step is publication. The owner's live flow registration is no longer present.
            var cleared = session.Value.Flows.LoadEntries(
                Array.Empty<LogicalFlowRegistryLoadedEntry>(),
                replaceExisting: true);
            Assert.True(cleared.IsSuccess, cleared.ErrorMessage);
            Assert.DoesNotContain(
                session.Value.Flows.ListDescriptors(),
                descriptor => descriptor.FlowId == sourceManifest.FlowId);

            var published = application.RoutedCorrectionWriter.PublishCorrectedOwner(
                trained.Value,
                CancellationToken.None);

            Assert.False(published.IsSuccess);
            Assert.Equal("LOGICAL_FLOW_CONTINUATION_NOT_FOUND", published.ErrorCode);
            Assert.Equal(1, authority.PublicationLeaseCount);
            Assert.Equal(1, authority.PublicationLeaseReleaseCount);
            Assert.Equal(trainsAfterPrepare, retrievalTrains);
            Assert.Equal(0, correctedOwner.Manifest.DpoStepCount);
            Assert.Equal(0, correctedOwner.Manifest.LoraAdapterCount);
            Assert.DoesNotContain(
                session.Value.Flows.ListDescriptors(),
                descriptor => descriptor.FlowId == sourceManifest.FlowId &&
                              descriptor.Version == trained.Value.NextVersion);

            var latest = session.Value.Units.ResolveLatestById<string, string>(sourceManifest.UnitId);
            Assert.True(latest.IsSuccess, latest.ErrorMessage);
            Assert.Equal(publishedVersionBefore, latest.Value!.Descriptor.Version);
            Assert.Equal(owner.RegistrationOrder, latest.Value.Descriptor.RegistrationOrder);
            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(
                artifacts.Root);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var savedManifest = inventory.Value!.ByUnitId[sourceManifest.UnitId];
            Assert.Equal(publishedVersionBefore, savedManifest.Version);
            Assert.DoesNotContain(
                savedManifest.KnnExamples!,
                example => example.OutputText == "review then sign");
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            artifacts?.Dispose();
        }
    }

    // A scheduling barrier around the existing authority; the real admission and seal still run.
    private sealed class CandidatePublicationBarrierAuthority(
        RecordingLogicalCapabilityTrainingAdmissionAuthority inner)
        : ILogicalCapabilityTrainingAdmissionAuthority, IDisposable
    {
        internal readonly TaskCompletionSource<bool> SealEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly ManualResetEventSlim ContinueSeal = new(false);
        private int _sealCalls;
        private int _disposeCalls;
        internal int SealCalls => Volatile.Read(ref _sealCalls);
        internal int DisposeCalls => Volatile.Read(ref _disposeCalls);

        public OperationResult<bool> VerifyReplay(LogicalCapabilityTrainingReplayAttestation attestation)
            => inner.VerifyReplay(attestation);
        public OperationResult<ILogicalCapabilityTrainingAdmissionLease> AcquireTrainingLease(
            LogicalCapabilityTrainingAdmissionBatch batch) => inner.AcquireTrainingLease(batch);
        public OperationResult<IAddressedCorrectionPublicationLease> AcquireAddressedCorrectionPublicationLease(
            AddressedCorrectionPublicationAdmission? admission)
        {
            var acquired = inner.AcquireAddressedCorrectionPublicationLease(admission);
            return acquired.IsSuccess && acquired.Value is not null
                ? OperationResult<IAddressedCorrectionPublicationLease>.Ok(new BarrierLease(this, acquired.Value))
                : acquired;
        }
        public void Dispose() => ContinueSeal.Dispose();

        private sealed class BarrierLease(CandidatePublicationBarrierAuthority owner,
            IAddressedCorrectionPublicationLease innerLease) : IAddressedCorrectionPublicationLease
        {
            public OperationResult<LogicalCapabilityExecutableManifestAttestation> SealThisPublication(
                string executableManifestSha256, string corpusDigest, string ownerUnitId, string ownerVersion,
                string confirmedDeliveryId, string correctedExampleId, string correctedAnswer,
                LogicalCapabilityTrainingReplayAttestation replayAttestation)
            {
                if (Interlocked.Increment(ref owner._sealCalls) == 1)
                {
                    owner.SealEntered.TrySetResult(true);
                    if (!owner.ContinueSeal.Wait(TimeSpan.FromSeconds(30)))
                        throw new TimeoutException("Candidate publisher was not resumed by its test.");
                }
                return innerLease.SealThisPublication(executableManifestSha256, corpusDigest, ownerUnitId,
                    ownerVersion, confirmedDeliveryId, correctedExampleId, correctedAnswer, replayAttestation);
            }
            public void Dispose()
            {
                Interlocked.Increment(ref owner._disposeCalls);
                innerLease.Dispose();
            }
        }
    }

    private static TeachingRegistrySnapshot BuildTwoRowTrustBoundarySnapshot(
        LoadableTrustStateArtifacts artifacts)
    {
        // Start from the saved one-row owner, then add the neighbor without a new fit.
        var snapshot = BuildValidTrustStateSnapshot(artifacts);
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var corpus = GeneratedCapabilityKnnCorpusProjector.Project(
        [
            Assert.Single(manifest.KnnExamples!),
            new GeneratedCapabilityKnnExample(
                "trust-boundary-neighbor",
                "Archive the finished report.",
                "archive",
                ["ARCHIVE"],
                ["software-development"])
        ]);
        Assert.True(corpus.IsSuccess, corpus.ErrorMessage);
        manifest = WithExecutableManifestAttestation(manifest with
        {
            KnnExamples = corpus.Value!.Examples,
            KnnCorpusSha256 = corpus.Value.Sha256
        });
        return snapshot with { GeneratedCapabilities = [manifest] };
    }

    private static InMemoryLogicalTopologyRegistry BuildTopologyWithSubPhase41()
    {
        var topology = new InMemoryLogicalTopologyRegistry();
        var subPhase = topology.AddOrUpdateSubPhase(new LogicalSubPhase(
            "4.1",
            "4",
            "Backend Services",
            "Owns backend service implementation, provider connectors, integration code, and application service changes.",
            ["backend-services"],
            ["IMPLEMENT"],
            ["teaching-registry-persistence-test"]));
        Assert.True(subPhase.IsSuccess, subPhase.ErrorMessage);
        return topology;
    }

    private static TeachingRegistrySnapshot BuildValidTrustStateSnapshot(
        LoadableTrustStateArtifacts artifacts)
    {
        const string unitId = "trust-boundary-generated-unit";
        const string unitRole = DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole;
        const string domainTag = "PLAN";
        const string version = "1.0.0";
        var createdAtUtc = DateTimeOffset.UnixEpoch;

        var snapshot = new TeachingRegistrySnapshot(
            SnapshotId: "trust-boundary-snapshot",
            BundleId: "trust-boundary-bundle",
            RowIndex: 1,
            CreatedAtUtc: createdAtUtc,
            Units:
            [
                new TeachingUnitRegistryEntry(
                    UnitId: unitId,
                    UnitRole: unitRole,
                    DomainTag: domainTag,
                    Version: version,
                    TrustState: nameof(LogicalUnitTrustState.Probationary),
                    IsLearned: false,
                    InputTypeName: typeof(string).AssemblyQualifiedName!,
                    OutputTypeName: typeof(string).AssemblyQualifiedName!,
                    RegistrationOrder: 2,
                    UnitKind: TeachingRegistrySnapshotKinds.GeneratedCapabilityUnit)
            ],
            Flows:
            [
                new TeachingFlowRegistryEntry(
                    FlowId: "generated-capability-flow-trust-boundary",
                    ScenarioId: "trust-boundary-scenario",
                    Version: version,
                    InputTypeName: typeof(string).AssemblyQualifiedName!,
                    PhaseId: "4",
                    SubPhaseId: "4.1",
                    TaskType: "backend-services",
                    DomainTags: ["software-development"],
                    RegistrationOrder: 3,
                    FlowKind: TeachingRegistrySnapshotKinds.GeneratedCapabilityFlow)
            ],
            GeneratedCapabilities:
            [
                new GeneratedCapabilityCheckpointManifest(
                    UnitId: unitId,
                    UnitRole: unitRole,
                    DomainTag: domainTag,
                    Version: version,
                    TrustState: nameof(LogicalUnitTrustState.Probationary),
                    FlowId: "generated-capability-flow-trust-boundary",
                    ScenarioId: "trust-boundary-scenario",
                    PhaseId: "4",
                    SubPhaseId: "4.1",
                    TaskType: "backend-services",
                    TrainingText: "Implement the backend service.",
                    OutputText: "PASS",
                    ExampleId: "trust-boundary-example",
                    PredicateIds: ["IMPLEMENT"],
                    DomainTags: ["software-development"],
                    PolicyCheckpointPath: artifacts.PolicyCheckpointPath,
                    TokenizerPath: artifacts.TokenizerPath,
                    VocabSize: artifacts.ModelConfig.VocabSize,
                    ContextLen: artifacts.ModelConfig.ContextLen,
                    HiddenDim: artifacts.ModelConfig.HiddenDim,
                    NumLayers: artifacts.ModelConfig.NumLayers,
                    NumHeads: artifacts.ModelConfig.NumHeads,
                    NumKvHeads: artifacts.ModelConfig.NumKvHeads,
                    FfnHiddenDim: artifacts.ModelConfig.FfnHiddenDim,
                    LoraRank: artifacts.LoraConfig.Rank,
                    LoraAlpha: artifacts.LoraConfig.Alpha,
                    LoraDropout: artifacts.LoraConfig.Dropout,
                    LoraTargetModules: artifacts.LoraConfig.TargetModules,
                    CreatedAtUtc: createdAtUtc)
            ],
            CheckpointPaths: []);
        var manifest = WithReplayAttestation(
            WithExplicitArtifactProvenance(
                Assert.Single(snapshot.GeneratedCapabilities) with
                {
                    SchemaVersion =
                        GeneratedCapabilityCheckpointManifest
                            .CurrentSchemaVersion,
                    UnitRegistrationOrder = 2,
                    FlowRegistrationOrder = 3
                },
                artifacts));
        manifest = WithExecutableManifestAttestation(manifest);
        return snapshot with
        {
            GeneratedCapabilities = [manifest]
        };
    }

    private static async Task<(
        LogicalFlowResult Before,
        LogicalFlowResult After,
        GeneratedCapabilityCheckpointManifest PersistedManifest)> RoundTripGeneratedFlowAsync(
        LoadableTrustStateArtifacts artifacts,
        TeachingRegistrySnapshot baseline,
        GeneratedCapabilityCheckpointManifest manifest,
        string runtimeInput,
        bool includeRuntimeTopology)
    {
        manifest = WithExecutableManifestAttestation(
            WithReplayAttestation(manifest));
        var topology = BuildTopologyWithSubPhase41();
        var beforeFlow = new GeneratedCapabilityFlow(
            manifest.PhaseId,
            manifest.SubPhaseId,
            manifest.TaskType,
            manifest.DomainTags,
            manifest.PredicateIds,
            manifest.DomainTag,
            new StaticStringUnit(manifest.UnitId, manifest.OutputText),
            includeRuntimeTopology ? topology : null,
            manifest.OriginalPrompt);
        var before = await beforeFlow.ExecuteAsync(BuildGeneratedFlowRequest(manifest, runtimeInput));
        Assert.True(before.IsSuccess, before.ErrorMessage);

        var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(
            manifest,
            Path.Combine(artifacts.Root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
        Assert.True(manifestSave.IsSuccess, manifestSave.ErrorMessage);
        var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(artifacts.Root);
        Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
        var persistedManifest = Assert.Single(inventory.Value!.Sources).Manifest;

        var snapshot = baseline with
        {
            Flows = [BuildFlowEntry(persistedManifest.FlowId, persistedManifest, 3)],
            GeneratedCapabilities = [persistedManifest]
        };
        var snapshotPath = Path.Combine(artifacts.Root, "generated-capability-round-trip.json");
        var snapshotSave = TeachingRegistryPersistence.Save(snapshot, snapshotPath);
        Assert.True(snapshotSave.IsSuccess, snapshotSave.ErrorMessage);
        var snapshotLoad = TeachingRegistryPersistence.Load(snapshotPath);
        Assert.True(snapshotLoad.IsSuccess, snapshotLoad.ErrorMessage);
        Assert.NotNull(snapshotLoad.Value);

        var after = await LoadAndExecuteGeneratedFlowAsync(
            snapshotLoad.Value,
            topology,
            runtimeInput,
            includeRuntimeTopology);
        Assert.True(after.IsSuccess, after.ErrorMessage);
        return (before.Value!, after.Value!, persistedManifest);
    }

    private static async Task<OperationResult<LogicalFlowResult>> LoadAndExecuteGeneratedFlowAsync(
        TeachingRegistrySnapshot snapshot,
        ILogicalTopologyRegistry topology,
        string runtimeInput,
        bool includeRuntimeTopology)
    {
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var load = LoadExecutableIntoRegistries(
            snapshot,
            topology,
            units,
            flows);
        Assert.True(load.IsSuccess, load.ErrorMessage);
        var manifest = Assert.Single(snapshot.GeneratedCapabilities);
        var binding = flows.ResolveBindingBySubPhase(
            manifest.SubPhaseId,
            new LogicalFlowFactoryRequest(
                "restored-generated-capability-run",
                new LogicalExecutionFlags(),
                units,
                new Dictionary<string, object>(),
                includeRuntimeTopology ? topology : null));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);
        return await binding.Value!.Flow.ExecuteAsync(
            BuildGeneratedFlowRequest(manifest, runtimeInput));
    }

    private static LogicalFlowRequest<string> BuildGeneratedFlowRequest(
        GeneratedCapabilityCheckpointManifest manifest,
        string input)
    {
        return new LogicalFlowRequest<string>(
            "restored-generated-capability-run",
            manifest.FlowId,
            manifest.ScenarioId,
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());
    }

    private static LoadableTrustStateArtifacts CreateLoadableTrustStateArtifacts()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"teaching-registry-trust-boundary-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);

        try
        {
            var tokenizer = new BpeTokenizer();
            tokenizer.Train(
                "Implement the backend service and provider connector. PASS",
                vocabSize: 260);
            var tokenizerPath = Path.Combine(root, "tokenizer.json");
            tokenizer.Save(tokenizerPath);

            var modelConfig = new ModelConfig
            {
                VocabSize = tokenizer.VocabSize,
                ContextLen = 32,
                HiddenDim = 8,
                NumLayers = 1,
                NumHeads = 1,
                NumKvHeads = 1,
                FfnHiddenDim = 16,
                RopeTheta = 12_345f,
                RmsNormEps = 2.5e-5f
            };
            var loraConfig = new LoraConfig
            {
                Rank = 2,
                Alpha = 4.0f,
                Dropout = 0.0f,
                TargetModules = ["q_proj", "v_proj"]
            };
            var policyModel = new LlmModel(modelConfig);
            LoraApplicator.Apply(policyModel, loraConfig);
            var policyCheckpointPath = Path.Combine(root, "policy.bin");
            policyModel.SaveCheckpoint(policyCheckpointPath);

            Assert.True(File.Exists(tokenizerPath));
            Assert.True(File.Exists(policyCheckpointPath));
            return new LoadableTrustStateArtifacts(
                root,
                policyCheckpointPath,
                tokenizerPath,
                modelConfig,
                loraConfig);
        }
        catch
        {
            Directory.Delete(root, recursive: true);
            throw;
        }
    }

    private static GeneratedCapabilityCheckpointManifest WithExplicitArtifactProvenance(
        GeneratedCapabilityCheckpointManifest manifest,
        LoadableTrustStateArtifacts artifacts)
    {
        var tokenizerSha256 = BpeTokenizer.ComputeArtifactSha256(artifacts.TokenizerPath);
        var policyCheckpointSha256 = ComputeFileSha256(artifacts.PolicyCheckpointPath);
        var runtimeProvenance = RuntimeProvenance.ComputeSha256(
            artifacts.ModelConfig,
            artifacts.LoraConfig,
            tokenizerSha256,
            policyCheckpointSha256);
        Assert.True(runtimeProvenance.IsSuccess, runtimeProvenance.ErrorMessage);
        return manifest with
        {
            RopeTheta = artifacts.ModelConfig.RopeTheta,
            RmsNormEps = artifacts.ModelConfig.RmsNormEps,
            TokenizerSha256 = tokenizerSha256,
            PolicyCheckpointSha256 = policyCheckpointSha256,
            RuntimeProvenanceSha256 = runtimeProvenance.Value!
        };
    }

    private static string ComputeFileSha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static LlmModel ResolveRestoredModel(
        InMemoryLogicalUnitRegistry units,
        string unitId)
    {
        var resolved = units.ResolveLatestById<string, string>(unitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);
        var retrievalUnit = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(resolved.Value!.Unit);
        var embeddingField = typeof(TransformerEmbeddingKnnLogicalUnit<string>).GetField(
            "_embeddingModel",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(embeddingField);
        var embeddingModel = embeddingField.GetValue(retrievalUnit);
        Assert.NotNull(embeddingModel);
        var encoderField = embeddingModel.GetType().GetField(
            "_encoder",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(encoderField);
        return Assert.IsType<LlmModel>(encoderField.GetValue(embeddingModel));
    }

    private static CheckpointState SnapshotCheckpointState(LlmModel model)
    {
        var entries = model.GetCheckpointParameterEntries();
        return new CheckpointState(
            entries.Select(entry => entry.Key).ToArray(),
            entries.Select(entry => entry.Parameter.Value.Data
                    .Select(BitConverter.SingleToInt32Bits)
                    .ToArray())
                .ToArray());
    }

    private static bool CheckpointStatesEqual(CheckpointState left, CheckpointState right)
        => left.Keys.SequenceEqual(right.Keys, StringComparer.Ordinal)
           && left.ParameterBits.Length == right.ParameterBits.Length
           && left.ParameterBits.Zip(right.ParameterBits)
               .All(pair => pair.First.SequenceEqual(pair.Second));

    private static void AssertCheckpointStateEqual(CheckpointState expected, LlmModel actual)
    {
        var actualState = SnapshotCheckpointState(actual);
        Assert.True(
            CheckpointStatesEqual(expected, actualState),
            "Restored checkpoint state did not match the verified held artifact.");
    }

    private static void FillParametersDeterministically(
        IEnumerable<Parameter> parameters,
        float seed)
    {
        var parameterIndex = 0;
        foreach (var parameter in parameters)
        {
            for (var valueIndex = 0; valueIndex < parameter.Value.Data.Length; valueIndex++)
                parameter.Value.Data[valueIndex] = seed + (parameterIndex * 0.001f) + (valueIndex * 0.00001f);
            parameterIndex++;
        }
    }

    private static TransformerEmbeddingKnnLogicalUnit<string> BuildGeneratedRetrievalUnit(
        LoadableTrustStateArtifacts artifacts,
        GeneratedCapabilityCheckpointManifest manifest)
    {
        var tokenizer = BpeTokenizer.Load(artifacts.TokenizerPath);
        var model = new LlmModel(artifacts.ModelConfig);
        LoraApplicator.Apply(model, artifacts.LoraConfig);
        model.LoadCheckpoint(artifacts.PolicyCheckpointPath);

        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            model,
            tokenizer,
            [
                new TransformerKnnTrainingExample<string>(
                    manifest.ExampleId,
                    manifest.TrainingText,
                    manifest.OutputText,
                    manifest.PredicateIds,
                    manifest.DomainTags)
            ]);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        return trained.Value!;
    }

    private static (
        InMemoryLogicalUnitRegistry Units,
        InMemoryLogicalFlowRegistry Flows,
        LogicalUnitDescriptor[] UnitDescriptors,
        LogicalFlowDescriptor[] FlowDescriptors) BuildRegistriesWithSentinels()
    {
        var units = new InMemoryLogicalUnitRegistry();
        var unitRegistration = units.Register<string, string>(
            "trust-boundary-sentinel-unit",
            "sentinel-role",
            "sentinel-domain",
            "1.0.0",
            LogicalUnitTrustState.Trusted,
            false,
            new StaticStringUnit("trust-boundary-sentinel-unit", "sentinel output"));
        Assert.True(unitRegistration.IsSuccess, unitRegistration.ErrorMessage);

        var flows = new InMemoryLogicalFlowRegistry();
        var flowRegistration = flows.Register(
            "trust-boundary-sentinel-flow",
            "trust-boundary-sentinel-scenario",
            "1.0.0",
            new UniversalNineNodeDevelopmentFlow(
                "4",
                "4.1",
                "backend-services",
                ["software-development"],
                ["IMPLEMENT"]));
        Assert.True(flowRegistration.IsSuccess, flowRegistration.ErrorMessage);

        return (
            units,
            flows,
            units.ListDescriptors().ToArray(),
            flows.ListDescriptors().ToArray());
    }

    private static void AssertFailedLoadWithoutRegistryMutation(
        OperationResult<int> result,
        string expectedErrorCode,
        string expectedErrorMessage,
        (
            InMemoryLogicalUnitRegistry Units,
            InMemoryLogicalFlowRegistry Flows,
            LogicalUnitDescriptor[] UnitDescriptors,
            LogicalFlowDescriptor[] FlowDescriptors) registries)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(default, result.Value);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
        Assert.Equal(expectedErrorMessage, result.ErrorMessage);
        Assert.Equal(registries.UnitDescriptors, registries.Units.ListDescriptors());
        Assert.Equal(registries.FlowDescriptors, registries.Flows.ListDescriptors());
    }

    private static byte[] CaptureRegistryDescriptorBytes(
        InMemoryLogicalUnitRegistry units,
        InMemoryLogicalFlowRegistry flows)
    {
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            Units = units.ListDescriptors().Select(descriptor => new
            {
                descriptor.UnitId,
                descriptor.UnitRole,
                descriptor.DomainTag,
                descriptor.Version,
                TrustState = descriptor.TrustState.ToString(),
                descriptor.IsLearned,
                InputType = descriptor.InputType.AssemblyQualifiedName,
                OutputType = descriptor.OutputType.AssemblyQualifiedName,
                descriptor.RegistrationOrder
            }).ToArray(),
            Flows = flows.ListDescriptors().Select(descriptor => new
            {
                descriptor.FlowId,
                descriptor.ScenarioId,
                descriptor.Version,
                InputType = descriptor.InputType.AssemblyQualifiedName,
                descriptor.PhaseId,
                descriptor.SubPhaseId,
                descriptor.TaskType,
                DomainTags = descriptor.DomainTags.ToArray(),
                descriptor.RegistrationOrder
            }).ToArray()
        });
    }

    private static DirectoryLinkMechanism CreateDirectoryLinkOrFail(
        string linkPath,
        string targetPath)
    {
        try
        {
            Directory.CreateSymbolicLink(linkPath, targetPath);
            return DirectoryLinkMechanism.SymbolicLink;
        }
        catch (Exception exception)
            when (exception is IOException or NotSupportedException or
                PlatformNotSupportedException or UnauthorizedAccessException)
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new InvalidOperationException(
                    $"Environment could not exercise the required directory-link safety branch: " +
                    $"{exception.GetType().Name}: {exception.Message}",
                    exception);
            }

            CreateWindowsJunctionOrFail(linkPath, targetPath, exception);
            return DirectoryLinkMechanism.WindowsJunction;
        }
    }

    private static void CreateWindowsJunctionOrFail(
        string linkPath,
        string targetPath,
        Exception symbolicLinkFailure)
    {
        const uint genericWrite = 0x40000000;
        const uint openExisting = 3;
        const uint backupSemantics = 0x02000000;
        const uint openReparsePoint = 0x00200000;
        const uint setReparsePoint = 0x000900A4;
        const uint mountPointTag = 0xA0000003;

        var directoryAlreadyExisted = Directory.Exists(linkPath);
        Directory.CreateDirectory(linkPath);
        using var handle = CreateFileForJunction(
            linkPath,
            genericWrite,
            (uint)(FileShare.Read | FileShare.Write | FileShare.Delete),
            IntPtr.Zero,
            openExisting,
            backupSemantics | openReparsePoint,
            IntPtr.Zero);
        if (handle.IsInvalid)
        {
            var error = Marshal.GetLastPInvokeError();
            if (!directoryAlreadyExisted)
                Directory.Delete(linkPath);
            throw new InvalidOperationException(
                $"Environment denied both symbolic-link and junction creation (CreateFile Win32={error}).",
                symbolicLinkFailure);
        }

        var printName = Path.TrimEndingDirectorySeparator(Path.GetFullPath(targetPath));
        var substituteName = @"\??\" + printName;
        var substituteBytes = Encoding.Unicode.GetBytes(substituteName);
        var printBytes = Encoding.Unicode.GetBytes(printName);
        var pathBytes = substituteBytes.Length + sizeof(ushort) + printBytes.Length + sizeof(ushort);
        var reparseDataLength = checked((ushort)(8 + pathBytes));
        var buffer = new byte[8 + reparseDataLength];
        using (var memory = new MemoryStream(buffer, writable: true))
        using (var writer = new BinaryWriter(memory, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(mountPointTag);
            writer.Write(reparseDataLength);
            writer.Write((ushort)0);
            writer.Write((ushort)0);
            writer.Write(checked((ushort)substituteBytes.Length));
            writer.Write(checked((ushort)(substituteBytes.Length + sizeof(ushort))));
            writer.Write(checked((ushort)printBytes.Length));
            writer.Write(substituteBytes);
            writer.Write((ushort)0);
            writer.Write(printBytes);
            writer.Write((ushort)0);
        }

        if (!DeviceIoControlForJunction(
                handle,
                setReparsePoint,
                buffer,
                buffer.Length,
                IntPtr.Zero,
                0,
                out _,
                IntPtr.Zero))
        {
            var error = Marshal.GetLastPInvokeError();
            handle.Dispose();
            if (!directoryAlreadyExisted)
                Directory.Delete(linkPath);
            throw new InvalidOperationException(
                $"Environment denied both symbolic-link and junction creation " +
                $"(FSCTL_SET_REPARSE_POINT Win32={error}).",
                symbolicLinkFailure);
        }
    }

    private static void RemoveDirectoryLinkIfPresent(
        string linkPath,
        DirectoryLinkMechanism mechanism)
    {
        if (mechanism == DirectoryLinkMechanism.None)
            return;

        if (mechanism == DirectoryLinkMechanism.WindowsJunction)
        {
            if (!RemoveDirectoryForJunction(linkPath))
            {
                var error = Marshal.GetLastPInvokeError();
                if (error != 3)
                {
                    throw new InvalidOperationException(
                        $"Windows junction cleanup failed (RemoveDirectory Win32={error}).");
                }
            }

            return;
        }

        try
        {
            Directory.Delete(linkPath);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileForJunction(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("kernel32.dll", EntryPoint = "DeviceIoControl", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControlForJunction(
        SafeFileHandle device,
        uint controlCode,
        byte[] inputBuffer,
        int inputBufferSize,
        IntPtr outputBuffer,
        int outputBufferSize,
        out int bytesReturned,
        IntPtr overlapped);

    [DllImport("kernel32.dll", EntryPoint = "RemoveDirectoryW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveDirectoryForJunction(string pathName);

    private enum DirectoryLinkMechanism
    {
        None,
        SymbolicLink,
        WindowsJunction
    }

    private static LogicalOrchestratorRequest BuildRequest(string runId)
    {
        return new LogicalOrchestratorRequest(
            runId,
            AdaptiveLogicalOrchestrator.ScenarioId,
            "Implement the backend service and provider connector for the integration layer.",
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());
    }

    private static LogicalFlowResult BuildKnowledgeEdgeBranch(
        string subPhaseId,
        LogicalSubPhase? attestedSubPhase = null)
    {
        var branch = new LogicalFlowResult(
            AdaptiveLogicalOrchestrator.KnowledgeEdgeFlowId,
            $"generated-capability-{subPhaseId}",
            "KNOWLEDGE_EDGE",
            $"Missing capability for {subPhaseId}.",
            new LogicalFlowSummary(
                "knowledge-edge",
                1,
                0,
                0,
                "knowledge_edge",
                false,
                false,
                false,
                "TRAIN_CAPABILITY",
                1,
                subPhaseId,
                "Missing capability.",
                0,
                0),
            new Dictionary<string, string>
            {
                ["missing_sub_phase"] = subPhaseId,
                ["knowledge_edge"] = true.ToString()
            },
            [],
            []);
        var subPhase = attestedSubPhase ?? new LogicalSubPhase(
            "4.1",
            "4",
            "Backend Services",
            "Owns backend service implementation, provider connectors, integration code, and application service changes.",
            ["backend-services"],
            ["IMPLEMENT"],
            ["teaching-registry-persistence-test"]);
        return branch with
        {
            TrainingContentProvenance = LogicalCapabilityTrainingAuthorityTestFactory
                .IssueSingle(branch,
                    new LogicalTrainingContentDeterministicInputs(
                        "Implement the backend service and provider connector for the integration layer.",
                        Domain.PLAN.ToString(), subPhase.PhaseId,
                        subPhase.SubPhaseId, subPhase.Name, subPhase.Purpose,
                        subPhase.PredicateIds, subPhase.DomainIds))
        };
    }

    private static GeneratedCapabilityCheckpointManifest
        WithReplayAttestation(
            GeneratedCapabilityCheckpointManifest manifest)
    {
        var knnCorpus = GeneratedCapabilityKnnCorpusProjector.Project(
            [new GeneratedCapabilityKnnExample(
                manifest.ExampleId,
                manifest.TrainingText,
                manifest.OutputText,
                manifest.PredicateIds,
                manifest.DomainTags)]);
        Assert.True(knnCorpus.IsSuccess, knnCorpus.ErrorMessage);
        manifest = manifest with
        {
            KnnExamples = knnCorpus.Value!.Examples,
            KnnCorpusSha256 = knnCorpus.Value.Sha256
        };

        var payload = LogicalCapabilityTrainingPreferenceProjector
            .ProjectReplayPayload(
                [new string('a', 64)],
                new string('b', 64),
                manifest.DomainTag,
                manifest.SubPhaseId,
                manifest.ExampleId,
                manifest.TrainingText,
                manifest.OutputText,
                manifest.PredicateIds,
                manifest.DomainTags);
        Assert.True(payload.IsSuccess, payload.ErrorMessage);
        var descriptor = payload.Value!.Descriptor;
        return manifest with
        {
            SchemaVersion =
                GeneratedCapabilityCheckpointManifest.CurrentSchemaVersion,
            ReplayAttestation = new(
                descriptor.SchemaVersion,
                descriptor.OriginalSourceKind,
                descriptor.ReplaySealGroupSha256,
                descriptor.SourceBindings.Snapshot(),
                descriptor.ReplayPayloadSha256,
                descriptor.DpoPreferenceSha256,
                $"sha256:{new string('c', 64)}",
                new string('d', 64))
        };
    }

    private static GeneratedCapabilityCheckpointManifest
        WithServerOwnedHmac(
            GeneratedCapabilityCheckpointManifest manifest,
            byte[] hmacKey)
    {
        var replayPayload = LogicalCapabilityTrainingPreferenceProjector
            .ProjectReplayPayload(
                [new string('a', 64)],
                new string('b', 64),
                manifest.DomainTag,
                manifest.SubPhaseId,
                manifest.ExampleId,
                manifest.TrainingText,
                manifest.OutputText,
                manifest.PredicateIds,
                manifest.DomainTags);
        Assert.True(replayPayload.IsSuccess, replayPayload.ErrorMessage);
        var descriptor = replayPayload.Value!.Descriptor;
        var authorityKeyRef =
            LogicalCapabilityReplayHmacCodec.BuildAuthorityKeyRef(hmacKey);
        var replay = new LogicalCapabilityTrainingReplayAttestation(
            descriptor.SchemaVersion,
            descriptor.OriginalSourceKind,
            descriptor.ReplaySealGroupSha256,
            descriptor.SourceBindings.Snapshot(),
            descriptor.ReplayPayloadSha256,
            descriptor.DpoPreferenceSha256,
            authorityKeyRef,
            LogicalCapabilityReplayHmacCodec.ComputeReplayMac(
                hmacKey,
                descriptor));
        manifest = manifest with
        {
            ReplayAttestation = replay,
            ExecutableManifestAttestation = null
        };
        var executableDigest =
            GeneratedCapabilityExecutableManifestProjector.ProjectSha256(
                manifest,
                manifest.TokenizerSha256,
                manifest.PolicyCheckpointSha256);
        Assert.True(executableDigest.IsSuccess, executableDigest.ErrorMessage);
        return manifest with
        {
            ExecutableManifestAttestation = new(
                LogicalCapabilityExecutableManifestAttestation
                    .CurrentSchemaVersion,
                executableDigest.Value!,
                replay.AuthorityKeyRef,
                replay.MacSha256,
                replay.AuthorityKeyRef,
                LogicalCapabilityReplayHmacCodec
                    .ComputeExecutableManifestMac(
                        hmacKey,
                        executableDigest.Value!,
                        replay))
        };
    }

    private static GeneratedCapabilityCheckpointManifest
        WithExecutableManifestAttestation(
            GeneratedCapabilityCheckpointManifest manifest)
    {
        var executableManifestSha256 =
            GeneratedCapabilityExecutableManifestProjector.ProjectSha256(
                manifest,
                manifest.TokenizerSha256,
                manifest.PolicyCheckpointSha256);
        Assert.True(
            executableManifestSha256.IsSuccess,
            executableManifestSha256.ErrorMessage);
        var replayAttestation = Assert.IsType<
            LogicalCapabilityTrainingReplayAttestation>(
            manifest.ReplayAttestation);
        return manifest with
        {
            ExecutableManifestAttestation = new(
                LogicalCapabilityExecutableManifestAttestation
                    .CurrentSchemaVersion,
                executableManifestSha256.Value!,
                replayAttestation.AuthorityKeyRef,
                replayAttestation.MacSha256,
                $"sha256:{new string('e', 64)}",
                new string('f', 64))
        };
    }

    private static LogicalCapabilityReplayVerificationCapability
        IssueReplayVerificationCapability()
    {
        var result = LogicalCapabilityReplayVerificationCapability.Issue(
            new RecordingLogicalCapabilityTrainingAdmissionAuthority());
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!;
    }

    private static OperationResult<int> LoadExecutableIntoRegistries(
        TeachingRegistrySnapshot snapshot,
        ILogicalTopologyRegistry topology,
        InMemoryLogicalUnitRegistry units,
        InMemoryLogicalFlowRegistry flows)
        => TeachingRegistryPersistence.LoadIntoRegistries(
            snapshot,
            topology,
            units,
            flows,
            IssueReplayVerificationCapability());

    private sealed class StaticStringUnit : ILogicalUnit<string, string>
    {
        private readonly string _unitId;
        private readonly string _output;

        public StaticStringUnit(string unitId, string output)
        {
            _unitId = unitId;
            _output = output;
        }

        public Task<OperationResult<LogicalUnitResult<string>>> ExecuteAsync(
            LogicalUnitRequest<string> request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Ok(new LogicalUnitResult<string>(
                _unitId,
                request.UnitRole,
                request.DomainTag,
                _output,
                0.95,
                ["IMPLEMENT"],
                [request.DomainTag],
                [_unitId],
                [])));
        }
    }

    private sealed record LoadableTrustStateArtifacts(
        string Root,
        string PolicyCheckpointPath,
        string TokenizerPath,
        ModelConfig ModelConfig,
        LoraConfig LoraConfig) : IDisposable
    {
        public void Dispose()
        {
            if (Directory.Exists(Root))
                Directory.Delete(Root, recursive: true);
        }
    }

    private sealed record CheckpointState(string[] Keys, int[][] ParameterBits);

    private sealed class PersistenceCheckpointSwapObserver : ITeachingRegistryArtifactLoadObserver
    {
        private readonly string _targetPath;
        private readonly string _replacementPath;

        internal PersistenceCheckpointSwapObserver(string targetPath, string replacementPath)
        {
            _targetPath = targetPath;
            _replacementPath = replacementPath;
        }

        internal bool WasInvoked { get; private set; }
        internal bool ReplacementSucceeded { get; private set; }

        public void OnArtifactsVerified()
        {
            WasInvoked = true;
            try
            {
                File.Move(_replacementPath, _targetPath, overwrite: true);
                ReplacementSucceeded = true;
            }
            catch (Exception exception)
                when (exception is IOException or UnauthorizedAccessException)
            {
                ReplacementSucceeded = false;
            }
        }
    }

    private sealed class TeachingNullSessionStorage : ISessionStorage
    {
        public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
        {
            return Task.FromResult(OperationResult<bool>.Ok(true));
        }

        public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
        {
            return Task.FromResult(OperationResult<AgentState>.Fail("Not persisted.", "NULL_STORAGE"));
        }

        public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
        {
            return Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));
        }
    }

    // ================================================================================
    // The wiring of the ledger of completed outputs into the STANDARD restoration
    // (the narrow transfer Q12 of card 74, the section "Connect the output ledger in the standard publication and
    // restoration").
    //
    // What is checked here, in human terms. A ready saved state is taken and loaded
    // by an ORDINARY load into the registries, and the output ledger is passed to this load. The registry holds two
    // recipients of one role and one domain: the first, restored from the saved state,
    // answers "review"; the second, published by an ordinary registration after the load, answers
    // "archive". The flow is taken by the STANDARD retrieval from the flow registry and not by a direct call
    // of the factory. One request: the second recipient answers. Then a confirmed correction comes for THIS output,
    // and the lesson must reach exactly the second recipient without touching
    // the first.
    //
    // What these tests are NOT is named directly:
    //   * this is NOT an admission of domain ranking functions: not a single rule catalogue is created;
    //   * this is NOT a measurement of the benefit of training: not a single accuracy is improved or claimed;
    //   * this is NOT a proof of the byte-for-byte safety of the state: the identity of the state is only
    //     composed from the registry and compared;
    //   * the writer of the training is the composition of the accepted round's test; it trains by the NATIVE training of the
    //     nearest-neighbour block and keeps the set of lessons itself, because this block has no native
    //     saving and loading.
    // ================================================================================

    // The user's request. The same request text for two recipients is an ordinary thing, and it cannot
    // be an address.
    private const string AnsweredDeliveryWiringQuery = "approve report";

    // The run identity. It matches the identity that the standard builder of a flow request
    // sets, because the ledger looks for an output by the pair "the run and the output identity".
    private const string AnsweredDeliveryWiringRunId = "restored-generated-capability-run";

    // The identity of the second recipient, the one that actually answers the user.
    private const string AnsweredDeliveryWiringSecondOwnerId = "q12-wiring-second-owner";

    // The identity of the second recipient's lesson: it is precisely this lesson that the user corrects.
    private const string AnsweredDeliveryWiringSecondOwnerExampleId = "q12-wiring-second-owner-row-1";

    [Fact]
    public async Task LoadIntoRegistries_DeliveryLedgerLetsOrdinaryAnswerTrainTheSelectedOwner()
    {
        // The saved state is prepared by the ordinary compositions of this test.
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);

        // The first recipient comes from the saved state and answers the request with "review".
        var restoredManifest = WithExecutableManifestAttestation(
            WithReplayAttestation(
                Assert.Single(baseline.GeneratedCapabilities) with
                {
                    OutputText = "review"
                }));

        // The snapshot of the state describes exactly one restored recipient and its flow.
        var snapshot = baseline with
        {
            Flows = [BuildFlowEntry(restoredManifest.FlowId, restoredManifest, 3)],
            GeneratedCapabilities = [restoredManifest]
        };

        // The product registries and the structure of the subphases: the restored capability lives in them.
        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var topology = BuildTopologyWithSubPhase41();

        // The directory of owners is the product adapter to the same unit registry.
        var directory = new LogicalUnitRegistryAddressedCorrectionDirectory<string>(units);

        // The second recipient's set of lessons before the correction: one lesson with the answer "archive".
        var lessons = new Dictionary<string, List<LogicalKnnTrainingExample<string, string>>>(StringComparer.Ordinal)
        {
            [AnsweredDeliveryWiringSecondOwnerId] =
            [
                new LogicalKnnTrainingExample<string, string>(
                    AnsweredDeliveryWiringSecondOwnerExampleId,
                    AnsweredDeliveryWiringQuery,
                    "archive",
                    [],
                    [restoredManifest.DomainTag],
                    [$"evidence:{AnsweredDeliveryWiringSecondOwnerExampleId}"])
            ],
            // The set of lessons of the RESTORED neighbour. On the successful path it is not needed: the neighbour is
            // not trained even once. It is needed so that a corruption that substituted the neighbour for the addressee
            // is CAUGHT by a comparison of values (by the owner object passed to
            // the training and by the answers of the recipients) and not by a crash on an absent set of lessons.
            [restoredManifest.UnitId] =
            [
                new LogicalKnnTrainingExample<string, string>(
                    "q12-wiring-first-owner-row-1",
                    AnsweredDeliveryWiringQuery,
                    "review",
                    [],
                    [restoredManifest.DomainTag],
                    ["evidence:q12-wiring-first-owner-row-1"])
            ]
        };

        // The writer of the training and of the publication of the accepted round is reused as it is.
        var writer = new ExperimentFixes.Q12NativeTrainingWriter(
            units,
            lessons,
            AnsweredDeliveryWiringQuery);

        // The folder of durable application marks. This check has its own so as not to disturb the others.
        var journalRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-answered-delivery-wiring",
            $"restore-{Guid.NewGuid():N}");

        // The existing coordinator of addressed correction. It is NOT rewritten by this check.
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The output ledger is exactly the path that is wired into the standard restoration.
        var ledger = new KnnAnsweredDeliveryLedger<string>(directory, coordinator);

        try
        {
            // THE STANDARD RESTORATION: the ledger goes into the ordinary load BEFORE the replay verification
            // capability, because the capability must stay the last parameter of the overload.
            var load = TeachingRegistryPersistence.LoadIntoRegistries(
                snapshot,
                topology,
                units,
                flows,
                ledger,
                IssueReplayVerificationCapability());
            Assert.True(load.IsSuccess, load.ErrorMessage);

            // The second recipient of the same role and of the same domain is published by an ordinary registration
            // AFTER the load, so the ordinary output path will choose precisely it.
            var secondOwner = KnnLogicalUnit<string, string>.Train(
                AnsweredDeliveryWiringSecondOwnerId,
                restoredManifest.UnitRole,
                restoredManifest.DomainTag,
                lessons[AnsweredDeliveryWiringSecondOwnerId],
                text => text);
            Assert.True(secondOwner.IsSuccess, secondOwner.ErrorMessage);
            Assert.True(units.Register<string, string>(
                AnsweredDeliveryWiringSecondOwnerId,
                restoredManifest.UnitRole,
                restoredManifest.DomainTag,
                "1.0.0",
                LogicalUnitTrustState.Trusted,
                isLearned: true,
                secondOwner.Value!).IsSuccess);

            // THE STANDARD RETRIEVAL OF THE FLOW: the flow comes from the flow registry by the subphase and not
            // by a direct call of the factory.
            var binding = flows.ResolveBindingBySubPhase(
                restoredManifest.SubPhaseId,
                new LogicalFlowFactoryRequest(
                    AnsweredDeliveryWiringRunId,
                    new LogicalExecutionFlags(),
                    units,
                    new Dictionary<string, object>(StringComparer.Ordinal),
                    topology));
            Assert.True(binding.IsSuccess, binding.ErrorMessage);

            // The assembled flow must be a flow of the trained capability and not the fallback path:
            // otherwise the answer would not come from a trained recipient, and the check would mean nothing.
            var flow = Assert.IsType<GeneratedCapabilityFlow>(binding.Value!.Flow);

            // ONE REQUEST by the ordinary output path: the answer is given by the chosen recipient.
            var served = await flow.ExecuteAsync(
                BuildGeneratedFlowRequest(restoredManifest, AnsweredDeliveryWiringQuery));
            Assert.True(served.IsSuccess, served.ErrorMessage);

            // The output point remembered the output. Step one: the flag must be PRESENT in
            // the metrics of the run. A separate step is needed so that the case "there is no flag"
            // differs from the case "the flag is there but equals False" by a comparison of values and not
            // by an exception thrown by the dictionary indexer: otherwise the instrument does not distinguish two different
            // reasons.
            Assert.True(
                served.Value!.Metrics.TryGetValue("answered_delivery_recorded", out var recordedFlag),
                "В показателях прогона нет признака «выдача запомнена».");

            // Step two: a comparison of the value of the flag itself.
            Assert.Equal(bool.TrueString, recordedFlag);

            // The recorded chosen recipient is the second owner: it is its answer that the user saw.
            // The same two steps: first the presence of the metrics string, then a comparison of the value.
            Assert.True(
                served.Value.Metrics.TryGetValue("answered_delivery_owner_id", out var recordedOwnerId),
                "В показателях прогона нет опознания выбранного получателя.");
            Assert.Equal(AnsweredDeliveryWiringSecondOwnerId, recordedOwnerId);

            // The same chosen recipient is named by the ordinary output metric too.
            Assert.Equal(
                AnsweredDeliveryWiringSecondOwnerId,
                served.Value.Metrics["retrieval_unit_id"]);

            // The identity of PRECISELY THIS output is returned to the calling side by a metric of the run.
            // Formerly a confirmation was addressed by the identity of the flow, and with two outputs of one
            // run such an address pointed to the last of them and not to the one being corrected.
            Assert.True(
                served.Value.Metrics.TryGetValue("answered_delivery_id", out var recordedDeliveryId),
                "В показателях прогона нет опознания состоявшейся выдачи.");
            Assert.False(string.IsNullOrWhiteSpace(recordedDeliveryId));

            // The answers of both recipients BEFORE the correction are read by the ordinary registry path.
            var secondBefore = await AnsweredDeliveryWiringAnswerOf(
                directory,
                AnsweredDeliveryWiringSecondOwnerId,
                restoredManifest.UnitRole,
                restoredManifest.DomainTag);
            var firstBefore = await AnsweredDeliveryWiringAnswerOf(
                directory,
                restoredManifest.UnitId,
                restoredManifest.UnitRole,
                restoredManifest.DomainTag);

            // The expectations before the correction, declared in advance.
            Assert.Equal("archive", secondBefore);
            Assert.Equal("review", firstBefore);

            // The confirmed correction comes FOR THIS OUTPUT and goes to the existing
            // coordinator: the run identity and the output identity are the same as those of the run.
            var receipt = await ledger.ApplyConfirmedCorrectionAsync(
                AnsweredDeliveryWiringRunId,
                recordedDeliveryId!,
                "fb-q12-wiring-restore",
                AnsweredDeliveryWiringSecondOwnerExampleId,
                "archive then notify");
            Assert.True(receipt.IsSuccess, receipt.ErrorMessage);

            // The receipt names the chosen recipient and not the neighbour.
            Assert.Equal(AnsweredDeliveryWiringSecondOwnerId, receipt.Value!.UnitId);
            Assert.Equal(restoredManifest.DomainTag, receipt.Value.DomainTag);

            // The training happened exactly once and received the ACTUAL object of the chosen owner.
            Assert.Equal(1, writer.TrainCallCount);
            Assert.Same(secondOwner.Value, writer.SelectedUnitPassedToTraining);

            // Now we address BOTH recipients again by the ordinary registry path.
            var secondAfter = await AnsweredDeliveryWiringAnswerOf(
                directory,
                AnsweredDeliveryWiringSecondOwnerId,
                restoredManifest.UnitRole,
                restoredManifest.DomainTag);
            var firstAfter = await AnsweredDeliveryWiringAnswerOf(
                directory,
                restoredManifest.UnitId,
                restoredManifest.UnitRole,
                restoredManifest.DomainTag);

            // The first of two: the lesson is ACTUALLY applied: the original action is supplemented with "notify".
            Assert.Equal("archive then notify", secondAfter);
            Assert.NotEqual(secondBefore, secondAfter);

            // The second of two: the restored NEIGHBOUR has not changed by a single character.
            Assert.Equal("review", firstAfter);
            Assert.Equal(firstBefore, firstAfter);

            // The observations are saved as evidence in the project tree.
            WriteAnsweredDeliveryWiringEvidence(
                "03-observed-run-values.md",
                [
                    "# Наблюдённые значения прогона штатного восстановления с журналом выдач",
                    string.Empty,
                    $"путь получения потока: реестр потоков по подфазе {restoredManifest.SubPhaseId}",
                    $"тип собранного потока: {flow.GetType().Name}",
                    $"выбранный получатель, записанный точкой выдачи: {recordedOwnerId}",
                    $"признак «выдача запомнена»: {recordedFlag}",
                    string.Empty,
                    $"второй получатель (ответивший), ответ ДО исправления: {secondBefore}",
                    $"второй получатель (ответивший), ответ ПОСЛЕ исправления: {secondAfter}",
                    $"первый получатель (восстановленный сосед), ответ ДО исправления: {firstBefore}",
                    $"первый получатель (восстановленный сосед), ответ ПОСЛЕ исправления: {firstAfter}",
                    string.Empty,
                    $"квитанция координатора, владелец: {receipt.Value.UnitId}",
                    $"квитанция координатора, опубликованная версия: {receipt.Value.PublishedVersion}",
                    $"обучений исправленного кандидата: {writer.TrainCallCount}",
                    string.Empty,
                    "Сосед не изменился: " + (string.Equals(firstBefore, firstAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
                    "Урок фактически применён: " + (!string.Equals(secondBefore, secondAfter, StringComparison.Ordinal) ? "да" : "НЕТ")
                ]);
        }
        finally
        {
            // The check cleans up the folder of its marks after itself.
            if (Directory.Exists(journalRoot))
                Directory.Delete(journalRoot, recursive: true);
        }
    }

    [Fact]
    public async Task LoadIntoRegistries_WithoutDeliveryLedgerKeepsPreviousBehaviourAndRefusesUnknownDelivery()
    {
        // The same snapshot of the state as in the successful case.
        using var artifacts = CreateLoadableTrustStateArtifacts();
        var baseline = BuildValidTrustStateSnapshot(artifacts);
        var restoredManifest = WithExecutableManifestAttestation(
            WithReplayAttestation(
                Assert.Single(baseline.GeneratedCapabilities) with
                {
                    OutputText = "review"
                }));
        var snapshot = baseline with
        {
            Flows = [BuildFlowEntry(restoredManifest.FlowId, restoredManifest, 3)],
            GeneratedCapabilities = [restoredManifest]
        };

        var units = new InMemoryLogicalUnitRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var topology = BuildTopologyWithSubPhase41();

        // THE FORMER PATH: the output ledger is NOT passed to the standard load.
        var load = TeachingRegistryPersistence.LoadIntoRegistries(
            snapshot,
            topology,
            units,
            flows,
            IssueReplayVerificationCapability());
        Assert.True(load.IsSuccess, load.ErrorMessage);

        // The flow is taken by the same standard retrieval from the flow registry.
        var binding = flows.ResolveBindingBySubPhase(
            restoredManifest.SubPhaseId,
            new LogicalFlowFactoryRequest(
                AnsweredDeliveryWiringRunId,
                new LogicalExecutionFlags(),
                units,
                new Dictionary<string, object>(StringComparer.Ordinal),
                topology));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);
        var flow = Assert.IsType<GeneratedCapabilityFlow>(binding.Value!.Flow);

        // An ordinary output passes without a single refusal.
        var served = await flow.ExecuteAsync(
            BuildGeneratedFlowRequest(restoredManifest, AnsweredDeliveryWiringQuery));
        Assert.True(served.IsSuccess, served.ErrorMessage);

        // Not a single new metrics string appears: the behaviour is exactly the former one.
        Assert.False(served.Value!.Metrics.ContainsKey("answered_delivery_recorded"));
        Assert.False(served.Value.Metrics.ContainsKey("answered_delivery_owner_id"));
        Assert.False(served.Value.Metrics.ContainsKey("answered_delivery_refusal_code"));
        Assert.False(served.Value.Metrics.ContainsKey("answered_delivery_id"));

        // The delivery of a correction for this output receives a NAMED refusal and not a guessed addressee.
        var directory = new LogicalUnitRegistryAddressedCorrectionDirectory<string>(units);
        var writer = new ExperimentFixes.Q12NativeTrainingWriter(
            units,
            new Dictionary<string, List<LogicalKnnTrainingExample<string, string>>>(StringComparer.Ordinal),
            AnsweredDeliveryWiringQuery);
        var journalRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-answered-delivery-wiring",
            $"previous-{Guid.NewGuid():N}");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);
        var ledger = new KnnAnsweredDeliveryLedger<string>(directory, coordinator);

        try
        {
            // The address of the output is knowingly not remembered here: the ledger was not passed to the load, so
            // there is not a single record of an output. The identity of the flow no longer serves as an address, so
            // the identity of an output that is not in the ledger is substituted.
            var refused = await ledger.ApplyConfirmedCorrectionAsync(
                AnsweredDeliveryWiringRunId,
                restoredManifest.FlowId + "#delivery-never-recorded",
                "fb-q12-wiring-previous",
                AnsweredDeliveryWiringSecondOwnerExampleId,
                "archive then notify");

            // The refusal is named by its own code "the output is not remembered".
            Assert.False(refused.IsSuccess);
            Assert.Equal(
                KnnAnsweredDeliveryLedger<string>.UnknownDeliveryErrorCode,
                refused.ErrorCode);

            // Not a single training happened along the way.
            Assert.Equal(0, writer.TrainCallCount);
        }
        finally
        {
            if (Directory.Exists(journalRoot))
                Directory.Delete(journalRoot, recursive: true);
        }
    }

    // Address one recipient by the ordinary path: reading the last version of the owner from the registry
    // by its identity and an ordinary call of its answer.
    private static async Task<string> AnsweredDeliveryWiringAnswerOf(
        LogicalUnitRegistryAddressedCorrectionDirectory<string> directory,
        string unitId,
        string unitRole,
        string domainTag)
    {
        // The owner is read by the same product path by which the coordinator reads it.
        var resolved = directory.ResolveLatestOwnerById(unitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);

        // The answer is requested with the ordinary envelope of a unit request.
        var answered = await resolved.Value!.Unit.ExecuteAsync(new LogicalUnitRequest<string>(
            AnsweredDeliveryWiringRunId,
            unitId,
            unitRole,
            domainTag,
            AnsweredDeliveryWiringQuery,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(answered.IsSuccess, answered.ErrorMessage);

        // What goes out is the actual answer of the recipient.
        return answered.Value!.Output;
    }

    // Save the observed values as evidence next to the declared expectations.
    private static void WriteAnsweredDeliveryWiringEvidence(string fileName, string[] lines)
    {
        // The root of the tree is looked for upwards from the build directory: there is no hard-coded path in the check.
        var root = new DirectoryInfo(AppContext.BaseDirectory);

        // The root is the directory that holds both the capability training project and the evidence.
        while (root is not null &&
               !(Directory.Exists(Path.Combine(root.FullName, "18.CapabilityTraining")) &&
                 Directory.Exists(Path.Combine(root.FullName, "artifacts"))))
            root = root.Parent;

        // Without a found root the evidence is not written, but the check does not fail because of this either.
        if (root is null)
            return;

        // The exact evidence directory of this work order.
        var evidenceDirectory = Path.Combine(
            root.FullName,
            "artifacts",
            "fbe",
            "Q12-ANSWERED-DELIVERY-WIRING",
            "attempt-0001");

        // The directory is created if it does not exist yet.
        Directory.CreateDirectory(evidenceDirectory);

        // The observations are written as simple lines "name: value", so that a human can read them.
        // The line break is set explicitly as one character: the evidence of the project is stored with a line break of the kind
        // LF and not with a Windows line break, otherwise the evidence file does not pass the evidence format gate.
        File.WriteAllText(
            Path.Combine(evidenceDirectory, fileName),
            string.Join('\n', lines) + '\n');
    }

    // Keeps the candidate object the coordinator prepared, so a later publish uses that same object.
    private sealed class RememberingPreparedCandidateWriter : IAddressedCorrectionWriter<string>
    {
        // The session writer that actually trains, publishes, and releases.
        private readonly IAddressedCorrectionWriter<string> _inner;

        internal RememberingPreparedCandidateWriter(IAddressedCorrectionWriter<string> inner)
        {
            _inner = inner;
        }

        // The candidate returned by the one prepare inside Apply.
        internal AddressedCorrectionCandidate<string>? PreparedCandidate { get; private set; }

        public OperationResult<AddressedCorrectionCandidate<string>> TrainCorrectedOwner(
            ILogicalUnit<string, string> selectedUnit,
            AddressedCorrectionOwnerIdentity owner,
            AddressedCorrectionAnsweredMaterial<string> answeredMaterial,
            string correctedExampleId,
            string correctedAnswer,
            CancellationToken cancellationToken)
        {
            var trained = _inner.TrainCorrectedOwner(
                selectedUnit,
                owner,
                answeredMaterial,
                correctedExampleId,
                correctedAnswer,
                cancellationToken);
            // Only a prepared candidate can be published later. A refusal has no pending row.
            if (trained.IsSuccess)
                PreparedCandidate = trained.Value;
            return trained;
        }

        public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
            AddressedCorrectionCandidate<string> candidate,
            CancellationToken cancellationToken)
            => _inner.PublishCorrectedOwner(candidate, cancellationToken);

        // The coordinator releases through this same writer. The real pending row must be removed.
        public OperationResult<bool> ReleaseOwnPreparedCandidate(
            AddressedCorrectionCandidate<string> candidate)
            => _inner.ReleaseOwnPreparedCandidate(candidate);
    }

    // The first lookup is the live session owner. The second lookup fails before publication.
    private sealed class SecondOwnerLookupFailsDirectory : IAddressedCorrectionOwnerDirectory<string>
    {
        // The diagnostic the coordinator must keep in the original refusal.
        internal const string Diagnostic = "Повторный поиск владельца временно недоступен.";

        // The real session directory. Only the first lookup is allowed to succeed.
        private readonly IAddressedCorrectionOwnerDirectory<string> _inner;

        // Counts lookups so the failure is the coordinator's second read, not the first.
        private int _calls;

        // Records the retrieval-memory count at the moment the second lookup fails.
        private readonly Action _onSecondLookup;

        internal SecondOwnerLookupFailsDirectory(
            IAddressedCorrectionOwnerDirectory<string> inner,
            Action onSecondLookup)
        {
            _inner = inner;
            _onSecondLookup = onSecondLookup;
        }

        public OperationResult<ResolvedLogicalUnitRegistryEntry<string, string>> ResolveLatestOwnerById(
            string unitId)
        {
            _calls++;
            if (_calls == 2)
            {
                _onSecondLookup();
                return OperationResult<ResolvedLogicalUnitRegistryEntry<string, string>>.Fail(
                    Diagnostic,
                    "OWNER_RECHECK_UNAVAILABLE");
            }

            return _inner.ResolveLatestOwnerById(unitId);
        }
    }

    // ================================================================================
    // THE OTHER WRITERS OF THE ADDRESSED CORRECTION (the remainder of the card about transferring the construction of the
    // neighbours' owner, the file 74-knn-domain-constructor-transfer.md in the folder
    // docs/plans/replanning-possible-diffs/fixes-based-on-experiments).
    //
    // WHAT IS CHECKED HERE, IN HUMAN TERMS. In the narrow writer of an ordinary owner the right to
    // a prepared candidate is withdrawn even before the package is sealed, and this is already accepted. The GENERAL
    // writer of the nearest-neighbour block did not have the same: it only READ the pending set of lessons and
    // removed it after the registration of the version and the fixing of the set. Therefore two simultaneous
    // confirmations with ONE candidate object both published a version and both fixed one set:
    // two versions of the owner appeared for one lesson. The general writer had no release of its own
    // either, and the fork of two paths gave the release only to the transformer-based writer, so after
    // a terminal refusal of the linkage the general writer's row stayed alive and its candidate stayed
    // fit for publication.
    //
    // WHAT THESE TWO CASES ARE NOT is named directly:
    //   * this is NOT the common atomicity of files and registries and NOT a process crash: both remainders of the card
    //     stay open and are not closed by these tests;
    //   * this is NOT a simultaneous write of DIFFERENT candidates: one candidate object is checked here;
    //   * this is NOT a measurement of the benefit of training: not a single accuracy is computed or claimed here;
    //   * there is no live HTTP host (the product's network service) here in either case.
    // ================================================================================

    // The user's request for the cases of the other writers. The same text is an ordinary thing.
    private const string OtherWritersQuery = "approve report";

    // The role of the owners of these cases.
    private const string OtherWritersOwnerRole = "q12-other-writers-role";

    // The domain topic of the owners of these cases.
    private const string OtherWritersDomainTag = "q12-other-writers-domain";

    // The corrected answer that the user gives.
    private const string OtherWritersCorrectedAnswer = "review then sign";

    // THE ATOMIC WITHDRAWAL OF THE CANDIDATE IN THE GENERAL WRITER.
    //
    // The first case: while the first publisher stands inside the fixing of the set, a second call with the same
    // candidate object must receive a named refusal, the set must be fixed exactly once,
    // and exactly one version of the owner must be registered.
    //
    // The second case: a refusal of the product REGISTRATION itself must leave the candidate fit for
    // a repeated attempt, otherwise the already paid-for native training would have to be repeated.
    [Fact]
    public async Task OtherWriters_GenericPublishTakesOneCandidateAtomicallyAndKeepsRegistryRefusalRetryable()
    {
        // The product unit registry: new versions of the owners are published into it.
        var units = new InMemoryLogicalUnitRegistry();

        // An instrument around the product lesson store. The boundary comes as the interface of the store,
        // so the instrument counts the fixings and stops the first of them without substituting the training.
        using var lessonStore = new OtherWritersLessonCommitBarrierStore(
            new KnnAddressedCorrectionLessonStore<string>());

        // The GENERAL writer of the nearest-neighbour block: it is its atomicity that is checked here.
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore);

        // The owner of the first case and the trained candidate of its correction.
        const string RaceOwnerId = "q12-other-writers-race-owner";
        var raceCandidate = PrepareGenericOwnerCandidate(lessonStore, writer, RaceOwnerId, "1.0.0");

        // The future version of this candidate: the registrations below are counted by it.
        Assert.Equal("1.0.1", raceCandidate.NextVersion);

        // The first publisher goes into a task of its own and stops inside the fixing of the set.
        var firstPublish = Task.Run(() => writer.PublishCorrectedOwner(raceCandidate, CancellationToken.None));
        OperationResult<AddressedCorrectionOwnerIdentity> published;
        try
        {
            // The flag "the first publisher has entered the fixing": it has already registered the version.
            await lessonStore.CommitEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));

            // A second call with THE SAME candidate object: there is no longer a right to it.
            var competingPublish = await Task.Run(() => writer.PublishCorrectedOwner(
                raceCandidate,
                CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                competingPublish.ErrorCode);

            // A release that comes AFTER the beginning of the publication does not revoke the right of the working publisher
            // and withdraws nothing.
            var releaseDuringPublish = await Task.Run(() => writer.ReleaseOwnPreparedCandidate(
                raceCandidate)).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.True(releaseDuringPublish.IsSuccess, releaseDuringPublish.ErrorMessage);
            Assert.False(releaseDuringPublish.Value);

            // The set of lessons is fixed EXACTLY once: there is no second fixing of the same set.
            Assert.Equal(1, lessonStore.CommitCalls);

            // And EXACTLY one version of the owner is registered: there are not two versions for one lesson.
            Assert.Equal(
                1,
                units.ListDescriptors().Count(descriptor =>
                    descriptor.UnitId == RaceOwnerId && descriptor.Version == "1.0.1"));
        }
        finally
        {
            // The first publisher is let go and brings its publication to the end.
            lessonStore.ContinueCommit.Set();
            published = await firstPublish.WaitAsync(TimeSpan.FromSeconds(30));
        }

        // Exactly one publication call won, and it is the first.
        Assert.True(published.IsSuccess, published.ErrorMessage);
        Assert.Equal("1.0.1", published.Value!.Version);
        Assert.Equal(1, lessonStore.CommitCalls);
        Assert.Equal(
            1,
            units.ListDescriptors().Count(descriptor =>
                descriptor.UnitId == RaceOwnerId && descriptor.Version == "1.0.1"));

        // The second case. An unfit version of the owner makes the product registration refuse by name,
        // and the live version does not move.
        const string RefusedOwnerId = "q12-other-writers-registry-refusal-owner";
        var refusedCandidate = PrepareGenericOwnerCandidate(
            lessonStore,
            writer,
            RefusedOwnerId,
            " 1.0.0");

        // The future version of this candidate is unfit for the registry for the same reason: an extra space.
        Assert.Equal(" 1.0.1", refusedCandidate.NextVersion);

        // There are exactly as many fixings before this attempt as the successful case above made.
        var commitsBeforeRefusal = lessonStore.CommitCalls;

        // The first attempt: the registration refuses with its own code, the set of lessons is not fixed.
        var refused = writer.PublishCorrectedOwner(refusedCandidate, CancellationToken.None);
        Assert.Equal("LOGICAL_UNIT_REGISTRATION_VERSION_INVALID", refused.ErrorCode);
        Assert.Equal(commitsBeforeRefusal, lessonStore.CommitCalls);

        // A repeated attempt of THE SAME candidate again reaches the registration: the withdrawn row
        // has returned. The refusal "the trained set is not found" would here mean the loss of the paid-for
        // native training.
        var refusedAgain = writer.PublishCorrectedOwner(refusedCandidate, CancellationToken.None);
        Assert.Equal("LOGICAL_UNIT_REGISTRATION_VERSION_INVALID", refusedAgain.ErrorCode);
        Assert.Equal(commitsBeforeRefusal, lessonStore.CommitCalls);

        // Not a single version of this owner has appeared in the registry after all.
        Assert.Equal(
            0,
            units.ListDescriptors().Count(descriptor => descriptor.UnitId == RefusedOwnerId));
    }

    // THE GENERAL WRITER'S OWN RELEASE AND ITS HANDOVER BY THE FORK.
    //
    // The fork of two paths must give a NON-transformer candidate to the general writer, the general
    // writer must withdraw ONLY its own row, and after the release the publication of this candidate
    // must refuse by name without changing the registry.
    [Fact]
    public void OtherWriters_RoutedForkReleasesGenericPreparedCandidateAndBlocksItsPublication()
    {
        // The product unit registry and the product lesson store of this test.
        var units = new InMemoryLogicalUnitRegistry();
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();

        // The narrow writer of an ordinary owner is needed exactly so that the application point assembles
        // the FORK of two paths: it is precisely its handover to the general writer that is checked here.
        var transformerWriter = new TransformerEmbeddingKnnAddressedCorrectionWriter(units);

        // A directory of its own for durable output marks, so that the test does not disturb the neighbouring ones.
        var journalRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-other-writers-release",
            $"run-{Guid.NewGuid():N}");

        try
        {
            // The application point assembles the fork and gives it out by the same product property.
            var application = new AnsweredDeliveryCorrectionApplication<string>(
                units,
                lessonStore,
                journalRoot,
                transformerWriter);

            // The writer of the linkage is precisely the fork and not the general writer directly.
            var routed = Assert.IsType<AddressedCorrectionOwnerWriter>(
                application.RoutedCorrectionWriter);

            // A candidate of the GENERAL writer: its owner is a real nearest-neighbour block and not
            // an ordinary transformer-based owner, so the fork gives it to the general writer.
            const string OwnerId = "q12-other-writers-release-owner";
            var candidate = PrepareGenericOwnerCandidate(lessonStore, routed, OwnerId, "1.0.0");
            Assert.IsType<KnnLogicalUnit<string, string>>(candidate.CorrectedUnit);

            // There is not a single registration before the release: the publication has not begun yet.
            Assert.Empty(units.ListDescriptors());

            // A RELEASE THROUGH THE FORK. Formerly it answered "there is nothing to withdraw", and the general
            // writer's row stayed alive together with the trained memory of its candidate.
            var released = routed.ReleaseOwnPreparedCandidate(candidate);
            Assert.True(released.IsSuccess, released.ErrorMessage);
            Assert.True(released.Value);

            // After the release the publication of this candidate refuses BY NAME.
            var afterRelease = routed.PublishCorrectedOwner(candidate, CancellationToken.None);
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                afterRelease.ErrorCode);

            // The unit registry was not changed by this path: there is not a single new version of the owner.
            Assert.Empty(units.ListDescriptors());

            // A repeated release has nothing left to withdraw, and it does not touch anyone else's right.
            var releasedAgain = routed.ReleaseOwnPreparedCandidate(candidate);
            Assert.True(releasedAgain.IsSuccess, releasedAgain.ErrorMessage);
            Assert.False(releasedAgain.Value);

            // An empty candidate is handled by the same path and also withdraws nothing.
            var releasedMissing = routed.ReleaseOwnPreparedCandidate(null!);
            Assert.True(releasedMissing.IsSuccess, releasedMissing.ErrorMessage);
            Assert.False(releasedMissing.Value);

            // The owner's set of lessons in force has stayed the former one: a release does not fix.
            var current = lessonStore.ReadOwnerLessons(OwnerId);
            Assert.True(current.IsSuccess, current.ErrorMessage);
            Assert.Equal("archive", Assert.Single(current.Value!).Output);
        }
        finally
        {
            // The check cleans up the folder of its marks after itself.
            if (Directory.Exists(journalRoot))
                Directory.Delete(journalRoot, recursive: true);
        }
    }

    // Prepare one owner of the general writer and a trained candidate of its correction.
    //
    // The candidate itself goes outside: it is precisely its OBJECT that serves as the key of the pending set in the writer,
    // so the tests work with the same object and not with its copy by value.
    private static AddressedCorrectionCandidate<string> PrepareGenericOwnerCandidate(
        IAddressedCorrectionLessonStore<string> lessonStore,
        IAddressedCorrectionWriter<string> writer,
        string unitId,
        string ownerVersion)
    {
        // The identity of the owner's only lesson in force: it is its answer that is corrected.
        var exampleId = unitId + "-row-1";

        // One lesson with a known empty input context, its own topic label and its own provenance.
        var lessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new(
                exampleId,
                OtherWritersQuery,
                "archive",
                [],
                [OtherWritersDomainTag],
                [$"evidence:{exampleId}"])
        };

        // The registration of a set together with the state of continuation: the width 64, the three neighbours and the threshold 0.70
        // are named by the caller, because the store does not substitute them itself.
        var registered = lessonStore.RegisterOwner(
            unitId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            lessons,
            text => text,
            new KnnOwnerContinuation<string>(
                KnnAddressedCorrectionLessonStore<string>.KnnOwnerFamily,
                VectorDimensions: 64,
                K: 3,
                LessonRequestConfidenceThreshold: 0.70,
                AnswerSnapshot: KnnAnswerSnapshot.KnownImmutable<string>()));
        Assert.True(registered.IsSuccess, registered.ErrorMessage);

        // The live owner of the same set: the writer reads its KIND, so as not to pass off another family.
        var ownerUnit = KnnLogicalUnit<string, string>.Train(
            unitId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            lessons,
            text => text);
        Assert.True(ownerUnit.IsSuccess, ownerUnit.ErrorMessage);

        // The identity of the owner's place. The version comes as an input: an ordinary one checks a successful publication,
        // and a version with an extra space checks the named refusal of the product registration.
        var identity = new AddressedCorrectionOwnerIdentity(
            OtherWritersDomainTag,
            OtherWritersDomainTag,
            unitId,
            OtherWritersOwnerRole,
            ownerVersion,
            1,
            unitId + "-before-correction");

        // The material of a completed output: the question of the lesson is taken ONLY from it.
        var material = new AddressedCorrectionAnsweredMaterial<string>(
            unitId + "-delivery",
            OtherWritersQuery,
            "archive",
            "archive",
            []);

        // The native training of the nearest-neighbour block goes through the lesson store.
        var trained = writer.TrainCorrectedOwner(
            ownerUnit.Value!,
            identity,
            material,
            exampleId,
            OtherWritersCorrectedAnswer,
            CancellationToken.None);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The trained candidate goes outside together with its future version.
        return trained.Value!;
    }

    // An instrument around the product lesson store: it counts the fixings of the set and holds the FIRST
    // fixing inside until the test lets the second publisher in. The other members pass to
    // the real store unchanged, so the training here stays native.
    //
    // An addition of the transfer about cancelling a registration: the same instrument can REFUSE the fixing instead of
    // delaying it. The refusal is switched on by a separate flag and is off by default, so the former
    // tests of this instrument see its former behaviour byte for byte: not one of them switches
    // this flag on, and the delay branch stays the same for them.
    private sealed class OtherWritersLessonCommitBarrierStore
        : IAddressedCorrectionLessonStore<string>, IDisposable
    {
        // The refusal code of the fixing by which the test recognises the refusal of precisely this instrument.
        internal const string RefusedCommitErrorCode = "OTHER_WRITERS_LESSON_COMMIT_REFUSED";

        // The real product store: it does the registration, the reading, the training and the fixing.
        private readonly IAddressedCorrectionLessonStore<string> _inner;

        // The flag "the fixing must refuse". It is off by default: the former tests of the instrument
        // do not switch it on, and for them the instrument stays the former barrier with a delay.
        internal bool RefuseCommit { get; set; }

        // An optional action BEFORE the refusal of the fixing. By default there is none, so all
        // the former tests of this instrument see its former behaviour byte for byte. It is assigned only by
        // the new test, which needs to reproduce someone else's replacement of a registry record exactly in the window
        // where the registration of the version has already taken place while the fixing of the set is still refusing.
        internal Action? BeforeRefusedCommit { get; set; }

        // The flag "the first publisher has entered the fixing": by it the test lets the second one in.
        internal readonly TaskCompletionSource<bool> CommitEntered =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        // The permission for the first publisher to continue its fixing.
        internal readonly ManualResetEventSlim ContinueCommit = new(false);

        // The number of entries into the fixing of the set of lessons.
        private int _commitCalls;

        internal OtherWritersLessonCommitBarrierStore(IAddressedCorrectionLessonStore<string> inner)
        {
            // The real store is mandatory: the instrument cannot substitute the native training.
            _inner = inner;
        }

        // The number of fixings visible to the test from another thread.
        internal int CommitCalls => Volatile.Read(ref _commitCalls);

        public OperationResult<int> RegisterOwner(
            string unitId,
            string unitRole,
            string domainTag,
            IReadOnlyList<LogicalKnnTrainingExample<string, string>> lessons,
            Func<string, string> textSelector,
            KnnOwnerContinuation<string>? continuation = null)
            // The registration goes to the real store unchanged.
            => _inner.RegisterOwner(unitId, unitRole, domainTag, lessons, textSelector, continuation);

        public OperationResult<IReadOnlyList<LogicalKnnTrainingExample<string, string>>> ReadOwnerLessons(
            string unitId)
            // The reading of the set in force goes to the real store unchanged.
            => _inner.ReadOwnerLessons(unitId);

        public OperationResult<KnnLogicalUnit<string, string>> RetrainOwner(
            AddressedCorrectionOwnerIdentity owner,
            IReadOnlyList<LogicalKnnTrainingExample<string, string>> lessons,
            CancellationToken cancellationToken)
            // The retraining goes by the native training of the real store.
            => _inner.RetrainOwner(owner, lessons, cancellationToken);

        public OperationResult<int> CommitOwnerLessons(
            string unitId,
            IReadOnlyList<LogicalKnnTrainingExample<string, string>> lessons)
        {
            // The switched-on refusal of the fixing answers with a NAMED refusal instead of the real
            // fixing and without any delay: the case of cancelling a registration is checked by one thread,
            // and there is no overlap of two publishers in it. The entry into the fixing is still counted, because
            // the product did reach the store.
            if (RefuseCommit)
            {
                // The entry is counted: the test sees that the fixing was called and refused.
                Interlocked.Increment(ref _commitCalls);

                // Someone else's action assigned by the test in the window between the successful registration of the version and
                // the refusal of the fixing. By default nothing happens here.
                BeforeRefusedCommit?.Invoke();

                // The real store is not touched on a refusal: the owner's set in force
                // stays the former one, and this is exactly the refusal that the product cancellation repairs.
                return OperationResult<int>.Fail(
                    "Закрепление набора уроков отказано прибором проверки.",
                    RefusedCommitErrorCode);
            }

            // The first entry into the fixing stops here: at this time the test lets
            // the second publisher in and looks at whether it gets the right to the same candidate.
            if (Interlocked.Increment(ref _commitCalls) == 1)
            {
                // The test learns that the first publisher is already inside the fixing.
                CommitEntered.TrySetResult(true);

                // Waiting for the permission to continue. A hung instrument is named directly and is not silent.
                if (!ContinueCommit.Wait(TimeSpan.FromSeconds(30)))
                    throw new TimeoutException("Первый издатель не был выпущен своей проверкой.");
            }

            // The fixing itself is performed by the real store.
            return _inner.CommitOwnerLessons(unitId, lessons);
        }

        // The instrument cleans its permission up after itself.
        public void Dispose() => ContinueCommit.Dispose();
    }

    // THE ORDER OF TWO PUBLISHERS OF ONE OWNER AND THE RETURN OF THE LOSER'S ROW.
    //
    // What is checked here, in human terms. The publication of a correction consists of TWO actions:
    // the new memory of the owner is registered in the unit registry, and the new set of lessons is fixed in
    // the store as the one in force. Both actions must describe ONE AND THE SAME correction. If two
    // confirmations of one owner are published at the same time, the order "registration of the first,
    // registration of the second, fixing of the second, fixing of the first" would leave the memory
    // of the second correction in the registry and the lessons of the first as the set in force: the product would give out a memory
    // trained on one set while considering another one to be in force.
    //
    // The barrier instrument is reused here as it is: it stops the FIRST publisher inside
    // the fixing of the set, and exactly into this window the test lets the second one.
    //
    // WHAT THESE TWO TESTS ARE NOT is named directly:
    //   * this is NOT the atomicity of the pair "registration of the version and fixing of the set": the window between two
    //     actions of one publisher remains, and these tests do not close it;
    //   * this is NOT a simultaneous publication of ONE candidate object: that case is already checked above,
    //     here the candidates are DIFFERENT, one for each confirmation;
    //   * this is NOT a measurement of the benefit of training: not a single accuracy is computed or claimed here;
    //   * there is no live network host of the product here.

    // The second corrected answer: the second confirmation of the same owner gives another answer.
    private const string OtherWritersSecondCorrectedAnswer = "sign then archive";

    // THE FIRST CASE: while the first publisher stands inside the fixing of the set, a second call with ANOTHER
    // candidate of THE SAME owner must receive a named refusal without reaching either the registry or
    // the store. The pair "the last registered memory + the set in force" must stay
    // the pair of the first publisher.
    [Fact]
    public async Task OtherWriters_GenericPublishSerializesOneOwnerAndKeepsPublishedPairConsistent()
    {
        // The product unit registry: new versions of the owners are published into it.
        var units = new InMemoryLogicalUnitRegistry();

        // An instrument around the product lesson store: it counts the fixings and holds the first.
        using var lessonStore = new OtherWritersLessonCommitBarrierStore(
            new KnnAddressedCorrectionLessonStore<string>());

        // The GENERAL writer of the nearest-neighbour block: it is its order of publications that is checked here.
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore);

        // One owner and TWO different confirmations of its correction, both already trained.
        const string OwnerId = "q12-other-writers-owner-serialization";
        var (firstCandidate, secondCandidate) =
            PrepareTwoGenericCandidatesForOneOwner(lessonStore, writer, OwnerId);

        // Both candidates have one future version: neither has moved the live version of the owner yet.
        Assert.Equal("1.0.1", firstCandidate.NextVersion);
        Assert.Equal("1.0.1", secondCandidate.NextVersion);

        // The first publisher goes into a task of its own and stops inside the fixing of the set.
        var firstPublish = Task.Run(() => writer.PublishCorrectedOwner(
            firstCandidate,
            CancellationToken.None));
        OperationResult<AddressedCorrectionOwnerIdentity> firstPublished;
        try
        {
            // The flag "the first publisher has entered the fixing": its version is already registered.
            await lessonStore.CommitEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));

            // A second call with ANOTHER candidate of the same owner: the right to the owner is already taken.
            var competingPublish = await Task.Run(() => writer.PublishCorrectedOwner(
                secondCandidate,
                CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                competingPublish.ErrorCode);

            // EXACTLY one fixing of the set has begun: the second publisher did not reach the store.
            Assert.Equal(1, lessonStore.CommitCalls);

            // And there is EXACTLY one registration of the owner in the registry: the second publisher did not reach the registry.
            Assert.Equal(
                1,
                units.ListDescriptors().Count(descriptor => descriptor.UnitId == OwnerId));
        }
        finally
        {
            // The first publisher is let go and brings its publication to the end.
            lessonStore.ContinueCommit.Set();
            firstPublished = await firstPublish.WaitAsync(TimeSpan.FromSeconds(30));
        }

        // Exactly one publication call won, and it is the first.
        Assert.True(firstPublished.IsSuccess, firstPublished.ErrorMessage);
        Assert.Equal("1.0.1", firstPublished.Value!.Version);

        // There is still one fixing, and there is still one registration of the owner.
        Assert.Equal(1, lessonStore.CommitCalls);
        Assert.Equal(
            1,
            units.ListDescriptors().Count(descriptor => descriptor.UnitId == OwnerId));

        // The owner's set of lessons IN FORCE is the set of the FIRST candidate and not of the second.
        var activeLessons = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(activeLessons.IsSuccess, activeLessons.ErrorMessage);
        Assert.Equal(OtherWritersCorrectedAnswer, Assert.Single(activeLessons.Value!).Output);

        // And the last registered memory is the memory of THE SAME first candidate. This is precisely
        // an uncrossed pair: the memory and the set in force describe one correction.
        var latest = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(latest.IsSuccess, latest.ErrorMessage);
        Assert.Same(firstCandidate.CorrectedUnit, latest.Value!.Unit);
    }

    // THE SECOND CASE: the loser's withdrawn row is RETURNED, so its already paid-for native
    // training is not lost. After the success of the first publisher the same second candidate is published without
    // an overlap, and the surviving pair "the last memory + the set in force" is consistent again, now
    // by the second correction.
    [Fact]
    public async Task OtherWriters_GenericPublishReturnsLoserPendingRowAndPublishesItAfterwards()
    {
        // The same product unit registry and the same instrument around the lesson store.
        var units = new InMemoryLogicalUnitRegistry();
        using var lessonStore = new OtherWritersLessonCommitBarrierStore(
            new KnnAddressedCorrectionLessonStore<string>());
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore);

        // The same owner with two different trained confirmations.
        const string OwnerId = "q12-other-writers-loser-row-returned";
        var (firstCandidate, secondCandidate) =
            PrepareTwoGenericCandidatesForOneOwner(lessonStore, writer, OwnerId);

        // The overlap is assembled in the same way: the first publisher stands inside the fixing.
        var firstPublish = Task.Run(() => writer.PublishCorrectedOwner(
            firstCandidate,
            CancellationToken.None));
        OperationResult<AddressedCorrectionOwnerIdentity> firstPublished;
        try
        {
            // The first publisher is inside the fixing of the set.
            await lessonStore.CommitEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));

            // The second candidate loses the right to the owner and receives a named refusal.
            var competingPublish = await Task.Run(() => writer.PublishCorrectedOwner(
                secondCandidate,
                CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
                competingPublish.ErrorCode);
        }
        finally
        {
            // The first publisher is let go and brings its publication to the end.
            lessonStore.ContinueCommit.Set();
            firstPublished = await firstPublish.WaitAsync(TimeSpan.FromSeconds(30));
        }

        // The first publication succeeded: the right to the owner was released together with its end.
        Assert.True(firstPublished.IsSuccess, firstPublished.ErrorMessage);

        // THE SAME second candidate is published again, now without an overlap. The refusal "the trained set is not
        // found" would here mean that the loser's row is lost together with its training.
        var secondPublished = writer.PublishCorrectedOwner(secondCandidate, CancellationToken.None);
        Assert.True(secondPublished.IsSuccess, secondPublished.ErrorMessage);

        // There are now EXACTLY two fixings: one for each completed correction.
        Assert.Equal(2, lessonStore.CommitCalls);

        // The owner's set of lessons in force is the set of the SECOND candidate.
        var activeLessons = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(activeLessons.IsSuccess, activeLessons.ErrorMessage);
        Assert.Equal(OtherWritersSecondCorrectedAnswer, Assert.Single(activeLessons.Value!).Output);

        // And the last registered memory is the memory of THE SAME second candidate: the surviving pair
        // is consistent. The semantics "the last one wins" is kept and has become honest.
        var latest = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(latest.IsSuccess, latest.ErrorMessage);
        Assert.Same(secondCandidate.CorrectedUnit, latest.Value!.Unit);
    }

    // Prepare ONE owner of the general writer and TWO different trained candidates of its correction.
    //
    // Why so. The owner is registered in the store EXACTLY once, while the training of the correction goes
    // twice with different corrected answers: this is precisely what two confirmations of one
    // owner that came at the same time look like. Both candidates go outside: their OBJECTS serve as the keys
    // of the pending sets in the writer, so the tests work with the same objects.
    private static (AddressedCorrectionCandidate<string> First, AddressedCorrectionCandidate<string> Second)
        PrepareTwoGenericCandidatesForOneOwner(
            IAddressedCorrectionLessonStore<string> lessonStore,
            IAddressedCorrectionWriter<string> writer,
            string unitId)
    {
        // The identity of the owner's only lesson in force: it is its answer that is corrected both times.
        var exampleId = unitId + "-row-1";

        // One lesson with a known empty input context, its own topic label and its own provenance.
        var lessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new(
                exampleId,
                OtherWritersQuery,
                "archive",
                [],
                [OtherWritersDomainTag],
                [$"evidence:{exampleId}"])
        };

        // The registration of a set together with the state of continuation: the width 64, the three neighbours and the threshold 0.70
        // are named by the caller, because the store does not substitute them itself.
        var registered = lessonStore.RegisterOwner(
            unitId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            lessons,
            text => text,
            new KnnOwnerContinuation<string>(
                KnnAddressedCorrectionLessonStore<string>.KnnOwnerFamily,
                VectorDimensions: 64,
                K: 3,
                LessonRequestConfidenceThreshold: 0.70,
                AnswerSnapshot: KnnAnswerSnapshot.KnownImmutable<string>()));
        Assert.True(registered.IsSuccess, registered.ErrorMessage);

        // The live owner of the same set: the writer reads its KIND, so as not to pass off another family.
        var ownerUnit = KnnLogicalUnit<string, string>.Train(
            unitId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            lessons,
            text => text);
        Assert.True(ownerUnit.IsSuccess, ownerUnit.ErrorMessage);

        // The identity of the owner's place. Both confirmations have one version: both came to ONE live
        // version, and it is precisely for this reason that both are trained and both ask for publication.
        var identity = new AddressedCorrectionOwnerIdentity(
            OtherWritersDomainTag,
            OtherWritersDomainTag,
            unitId,
            OtherWritersOwnerRole,
            "1.0.0",
            1,
            unitId + "-before-correction");

        // The material of a completed output: the question of the lesson is taken ONLY from it.
        var material = new AddressedCorrectionAnsweredMaterial<string>(
            unitId + "-delivery",
            OtherWritersQuery,
            "archive",
            "archive",
            []);

        // The first confirmation: the native training of the nearest-neighbour block goes through the store.
        var firstTrained = writer.TrainCorrectedOwner(
            ownerUnit.Value!,
            identity,
            material,
            exampleId,
            OtherWritersCorrectedAnswer,
            CancellationToken.None);
        Assert.True(firstTrained.IsSuccess, firstTrained.ErrorMessage);

        // The second confirmation of THE SAME owner with ANOTHER corrected answer.
        var secondTrained = writer.TrainCorrectedOwner(
            ownerUnit.Value!,
            identity,
            material,
            exampleId,
            OtherWritersSecondCorrectedAnswer,
            CancellationToken.None);
        Assert.True(secondTrained.IsSuccess, secondTrained.ErrorMessage);

        // The candidates must be DIFFERENT objects: otherwise this would be the case, already checked above,
        // of one candidate object and not two confirmations of one owner.
        Assert.NotSame(firstTrained.Value!, secondTrained.Value!);

        // Both candidates go outside in the order of their confirmations.
        return (firstTrained.Value!, secondTrained.Value!);
    }

    // THE THIRD CASE: a late publication receives ITS OWN version number and not the winner's number.
    //
    // What is checked here, in human terms. Both confirmations of one owner are trained against ONE
    // live version, so both carry one and the same future value of the version. The publication
    // of the loser is permitted and stays permitted, but it must take its number from the LIVE
    // registration already moved by the winner. Otherwise TWO records of the owner would appear in the registry
    // under ONE version string, and the published memory of the winner would be silently shadowed by
    // a duplicate of the number: it would become impossible to tell two versions of the owner apart by the number.
    //
    // What this case is NOT is named directly: this is NOT a refusal of a late publication, NOT a comparison
    // of the live registration with the one being corrected and NOT the atomicity of the pair "publication of the version and fixing
    // of the set". There is no overlap of two simultaneous calls here either: the publications go one after another,
    // and exactly the version number is checked.
    [Fact]
    public void OtherWriters_GenericPublishTakesVersionFromLiveOwnerRegistrationNotStaleCandidateField()
    {
        // The product unit registry: new versions of the owner are published into it.
        var units = new InMemoryLogicalUnitRegistry();

        // The product store of the owner's lessons. No instrument with a delay is needed here: this case does not check
        // an overlap of two simultaneous calls.
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();

        // The GENERAL writer of the nearest-neighbour block: it is its number of the version being published that is checked here.
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore);

        // One owner and its two trained confirmations, both against ONE live version.
        const string OwnerId = "q12-other-writers-live-version-source";
        var (firstCandidate, secondCandidate) =
            PrepareTwoGenericCandidatesForOneOwner(lessonStore, writer, OwnerId);

        // The LIVE registration of the owner before the correction. The setup above puts the owner only into
        // the lesson store, while this case checks precisely the LIVE path of the registry, so the original
        // version of the owner is registered here by an ordinary product registration. The memory for it
        // is trained by the native training of the nearest-neighbour block on the same only lesson
        // of the owner that the setup named: this is the memory BEFORE the correction and not someone's candidate.
        var beforeCorrection = KnnLogicalUnit<string, string>.Train(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            [
                new LogicalKnnTrainingExample<string, string>(
                    OwnerId + "-row-1",
                    OtherWritersQuery,
                    "archive",
                    [],
                    [OtherWritersDomainTag],
                    [$"evidence:{OwnerId}-row-1"])
            ],
            text => text);
        Assert.True(beforeCorrection.IsSuccess, beforeCorrection.ErrorMessage);

        // The original version of the owner in the registry is exactly the one to which both confirmations came.
        var registeredBefore = units.Register<string, string>(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            "1.0.0",
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            beforeCorrection.Value!);
        Assert.True(registeredBefore.IsSuccess, registeredBefore.ErrorMessage);

        // THE PREREQUISITE of the case: the future value of the version is ONE for both candidates. It is precisely this
        // match that made the number of the late publication a duplicate.
        Assert.Equal("1.0.1", firstCandidate.NextVersion);
        Assert.Equal("1.0.1", secondCandidate.NextVersion);

        // THE WINNER is published first: the live version of the owner moves from "1.0.0" to "1.0.1".
        var firstPublished = writer.PublishCorrectedOwner(firstCandidate, CancellationToken.None);
        Assert.True(firstPublished.IsSuccess, firstPublished.ErrorMessage);
        Assert.Equal("1.0.1", firstPublished.Value!.Version);

        // THE LATE ONE is published AFTER the winner. There must be no refusal here: the already paid-for
        // native training of the loser is not lost, and this is an accepted behaviour of the product.
        var secondPublished = writer.PublishCorrectedOwner(secondCandidate, CancellationToken.None);
        Assert.True(secondPublished.IsSuccess, secondPublished.ErrorMessage);

        // THE MAIN ASSERTION: the number of the late publication is the NEXT after the winner's number and
        // not its repetition. The candidate's field has stayed the former one: the recount goes at the publication.
        Assert.Equal("1.0.2", secondPublished.Value!.Version);
        Assert.Equal("1.0.1", secondCandidate.NextVersion);

        // And directly: two publications of one owner carry DIFFERENT version numbers.
        Assert.NotEqual(firstPublished.Value.Version, secondPublished.Value.Version);

        // The registry has not a single pair of the owner's records under one version string: there is exactly one record
        // for each number.
        var ownerDescriptors = units.ListDescriptors()
            .Where(descriptor => descriptor.UnitId == OwnerId)
            .ToList();
        Assert.Equal(3, ownerDescriptors.Count);
        Assert.Equal(1, ownerDescriptors.Count(descriptor => descriptor.Version == "1.0.0"));
        Assert.Equal(1, ownerDescriptors.Count(descriptor => descriptor.Version == "1.0.1"));
        Assert.Equal(1, ownerDescriptors.Count(descriptor => descriptor.Version == "1.0.2"));

        // The surviving pair "the last memory + the set in force" is still consistent and describes
        // the SECOND correction: the semantics "the last one wins" has not changed with this change.
        var activeLessons = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(activeLessons.IsSuccess, activeLessons.ErrorMessage);
        Assert.Equal(OtherWritersSecondCorrectedAnswer, Assert.Single(activeLessons.Value!).Output);
        var latest = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(latest.IsSuccess, latest.ErrorMessage);
        Assert.Same(secondCandidate.CorrectedUnit, latest.Value!.Unit);
        Assert.Equal("1.0.2", latest.Value.Descriptor.Version);
    }

    // THE FOURTH CASE: a refusal of fixing the set CANCELS the already made registration of the version.
    //
    // What is checked here, in human terms. The publication of a correction is TWO external actions:
    // the new memory of the owner is registered in the unit registry, and the new set of lessons is fixed in
    // the store as the one in force. Formerly a successful registration with a subsequent refusal of the fixing
    // left the product in a divergence: the version of the owner is already published, while what stayed in force was
    // the FORMER set of lessons. The product would give out a memory trained on one set while considering
    // another one to be in force.
    //
    // Now a refusal of the fixing cancels ITS OWN registration: the live version of the owner stays the former one,
    // the set in force stays the former one, and the withdrawn pending set row is returned, so the already
    // paid-for native training is not lost and THE SAME candidate is published later.
    //
    // WHAT THIS TEST IS NOT is named directly:
    //   * this is NOT the common atomicity of files and registries and NOT a resistance to a process crash;
    //   * this is NOT the case "the cancellation failed": that remainder is named in the product comment of the writer
    //     and is NOT closed by this test;
    //   * this is NOT an overlap of two simultaneous publishers: here there is one thread and one candidate;
    //   * this is NOT a measurement of the benefit of training: not a single accuracy is computed or claimed here;
    //   * there is no live network host of the product here.
    [Fact]
    public void OtherWriters_GenericPublishRollsBackRegisteredVersionWhenLessonCommitFails()
    {
        // The product unit registry: the new version of the owner is published into it.
        var units = new InMemoryLogicalUnitRegistry();

        // The same instrument around the product lesson store as in the tests above. Here it
        // works by its other branch: the fixing REFUSES and is not delayed.
        using var lessonStore = new OtherWritersLessonCommitBarrierStore(
            new KnnAddressedCorrectionLessonStore<string>());

        // The GENERAL writer of the nearest-neighbour block: it is its cancellation of a registration that is checked here.
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore);

        // The owner and ONE trained candidate of its correction: there is no overlap in this case.
        const string OwnerId = "q12-other-writers-commit-failure-rollback";
        var candidate = PrepareGenericOwnerCandidate(lessonStore, writer, OwnerId, "1.0.0");

        // The LIVE registration of the owner BEFORE the correction: it is precisely to it that the product must return.
        // The setup above puts the owner only into the lesson store, while this case checks
        // the LIVE path of the registry, so the original version is registered here by an ordinary product
        // registration. The memory for it is trained by the native training of the nearest-neighbour block on the same
        // only lesson of the owner: this is the memory BEFORE the correction and not someone's candidate.
        var beforeCorrection = KnnLogicalUnit<string, string>.Train(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            [
                new LogicalKnnTrainingExample<string, string>(
                    OwnerId + "-row-1",
                    OtherWritersQuery,
                    "archive",
                    [],
                    [OtherWritersDomainTag],
                    [$"evidence:{OwnerId}-row-1"])
            ],
            text => text);
        Assert.True(beforeCorrection.IsSuccess, beforeCorrection.ErrorMessage);

        // The original version of the owner in the registry is exactly the one to which the confirmation came.
        var registeredBefore = units.Register<string, string>(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            "1.0.0",
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            beforeCorrection.Value!);
        Assert.True(registeredBefore.IsSuccess, registeredBefore.ErrorMessage);

        // THE FIXING REFUSES. The registration of the version does have time to take place: the refusal comes
        // AFTER it, and it is exactly this window between two external actions that is checked here.
        lessonStore.RefuseCommit = true;

        // An ordinary product call of the publication: this test has no other path.
        var refused = writer.PublishCorrectedOwner(candidate, CancellationToken.None);

        // It is precisely the refusal of the fixing that goes outside and not the refusal of an absent trained set.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            OtherWritersLessonCommitBarrierStore.RefusedCommitErrorCode,
            refused.ErrorCode);

        // The fixing was called exactly once: the product reached the store and received a refusal.
        Assert.Equal(1, lessonStore.CommitCalls);

        // The records of this owner in the registry after the refusal: their composition is precisely the proof of the cancellation.
        var ownerDescriptors = units.ListDescriptors()
            .Where(descriptor => descriptor.UnitId == OwnerId)
            .ToList();

        // THE FIRST MAIN ASSERTION: there is NO new version in the registry: the registration is cancelled.
        Assert.DoesNotContain(ownerDescriptors, descriptor => descriptor.Version == "1.0.1");

        // And the owner has EXACTLY one record left, the former one: the cancellation removed only its own.
        Assert.Equal("1.0.0", Assert.Single(ownerDescriptors).Version);

        // THE SECOND MAIN ASSERTION: the live registration of the owner is the FORMER one, that is, the memory before
        // the correction and not the memory of the candidate whose fixing refused.
        var liveAfterRefusal = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(liveAfterRefusal.IsSuccess, liveAfterRefusal.ErrorMessage);
        Assert.Same(beforeCorrection.Value!, liveAfterRefusal.Value!.Unit);
        Assert.NotSame(candidate.CorrectedUnit, liveAfterRefusal.Value.Unit);
        Assert.Equal("1.0.0", liveAfterRefusal.Value.Descriptor.Version);

        // THE THIRD MAIN ASSERTION: the owner's set of lessons in force is the FORMER one, that is, the answer
        // before the correction. The pair "the memory + the set in force" has not diverged.
        var lessonsAfterRefusal = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(lessonsAfterRefusal.IsSuccess, lessonsAfterRefusal.ErrorMessage);
        Assert.Equal("archive", Assert.Single(lessonsAfterRefusal.Value!).Output);

        // THE FOURTH MAIN ASSERTION: the withdrawn pending set row is RETURNED, so the already
        // paid-for native training is not lost and THE SAME candidate is published later. The refusal
        // "the trained set is not found" would here mean the loss of this training.
        lessonStore.RefuseCommit = false;
        var publishedAfterwards = writer.PublishCorrectedOwner(candidate, CancellationToken.None);
        Assert.True(publishedAfterwards.IsSuccess, publishedAfterwards.ErrorMessage);

        // The number is counted from the LIVE registration, and it has stayed "1.0.0": the cancellation returned it.
        Assert.Equal("1.0.1", publishedAfterwards.Value!.Version);

        // There are now exactly two fixings: the refused one and the completed one.
        Assert.Equal(2, lessonStore.CommitCalls);

        // And the surviving pair is consistent: the set in force is the set of this candidate, and the last
        // registered memory is its own memory, under its only version number.
        var activeLessons = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(activeLessons.IsSuccess, activeLessons.ErrorMessage);
        Assert.Equal(OtherWritersCorrectedAnswer, Assert.Single(activeLessons.Value!).Output);
        var latest = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(latest.IsSuccess, latest.ErrorMessage);
        Assert.Same(candidate.CorrectedUnit, latest.Value!.Unit);
        Assert.Equal("1.0.1", latest.Value.Descriptor.Version);
    }

    // THE FIFTH CASE: an unsuccessful cancellation means "this record is no longer in the registry" and not "the version
    // is really published", and the withdrawn pending set row stays withdrawn.
    //
    // What is checked here, in human terms. The publication of a correction is TWO external actions:
    // the new memory of the owner is registered in the unit registry, and the new set of lessons is fixed in
    // the store as the one in force. When the second action has refused, the product cancels its first one. The cancellation
    // removes EXACTLY its own record and answers "no" if this record is no longer in the registry table.
    // The former explanation of the product called such an answer by the words "the version is REALLY published":
    // this was wrong: the record is precisely not there, and the state of another publisher
    // became the live version of the owner. The test reproduces exactly this window: while the fixing of the set refuses, another
    // publisher replaces our just registered record with its own successor, by the same
    // product member of the registry by which the narrow transformer-based correction writer does it.
    //
    // WHAT IS ASSERTED HERE: our version is not in the registry either by the number or by the registration order;
    // the live version of the owner is someone else's and newer; the set of lessons in force has stayed the former one; and
    // the withdrawn pending set row is NOT returned, so a repeated publication of THE SAME
    // candidate receives the named refusal "the trained set is not found" even when
    // the fixing no longer refuses.
    //
    // WHAT THIS TEST IS NOT is named directly:
    //   * this is NOT the closing of an open boundary: the loss of the already paid-for native training of this candidate
    //     is ASSERTED here as the current behaviour of the product and is not repaired;
    //   * this is NOT the common atomicity of files and registries and NOT a resistance to a process crash;
    //   * this is NOT an overlap of two simultaneous threads: someone else's replacement is performed by the same thread inside
    //     the refused fixing, so the order of the actions is set unambiguously and there is no race here;
    //   * this is NOT a comparison of the live registration with the one being corrected: that wording was cancelled by the owner;
    //   * this is NOT a measurement of the benefit of training: not a single accuracy is computed or claimed here;
    //   * this is NOT a proof of a live path of the product to this state: it was created by a direct call
    //     of the member that replaces a registration, while the only caller of this member in the product,
    //     PublishCorrectedOwner of the narrow transformer-based writer, removes exactly the order
    //     by which it was itself admitted and receives from the fork AddressedCorrectionOwnerWriter only
    //     a transformer-based owner, so it cannot name a record of the GENERAL writer; I also looked for
    //     Remove/Withdraw/Unregister on the registry (there are none) and LoadEntries (appending in the product);
    //   * there is no live network host of the product here.
    [Fact]
    public void OtherWriters_GenericPublishKeepsPendingRowWithdrawnWhenAnotherPublisherRemovedRegisteredRow()
    {
        // The product unit registry: the new version of the owner is published into it.
        var units = new InMemoryLogicalUnitRegistry();

        // The same instrument around the product lesson store as in the tests above. Here its refusal branch
        // works, and additionally someone else's action is assigned in the window before the refusal.
        using var lessonStore = new OtherWritersLessonCommitBarrierStore(
            new KnnAddressedCorrectionLessonStore<string>());

        // The GENERAL writer of the nearest-neighbour block: it is the meaning of its unsuccessful cancellation that is checked here.
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore);

        // The owner and ONE trained candidate of its correction: there is no overlap in this case.
        const string OwnerId = "q12-other-writers-rollback-row-already-gone";
        var candidate = PrepareGenericOwnerCandidate(lessonStore, writer, OwnerId, "1.0.0");

        // The LIVE registration of the owner BEFORE the correction. The memory for it is trained by the native training
        // of the nearest-neighbour block on the same only lesson of the owner: this is the memory BEFORE
        // the correction and not someone's candidate.
        var beforeCorrection = KnnLogicalUnit<string, string>.Train(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            [
                new LogicalKnnTrainingExample<string, string>(
                    OwnerId + "-row-1",
                    OtherWritersQuery,
                    "archive",
                    [],
                    [OtherWritersDomainTag],
                    [$"evidence:{OwnerId}-row-1"])
            ],
            text => text);
        Assert.True(beforeCorrection.IsSuccess, beforeCorrection.ErrorMessage);

        // The original version of the owner in the registry is exactly the one to which the confirmation came.
        var registeredBefore = units.Register<string, string>(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            "1.0.0",
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            beforeCorrection.Value!);
        Assert.True(registeredBefore.IsSuccess, registeredBefore.ErrorMessage);

        // The memory of ANOTHER publisher: it is with it that this publisher will replace our record by its own successor.
        var otherPublisherMemory = KnnLogicalUnit<string, string>.Train(
            OwnerId,
            OtherWritersOwnerRole,
            OtherWritersDomainTag,
            [
                new LogicalKnnTrainingExample<string, string>(
                    OwnerId + "-row-1",
                    OtherWritersQuery,
                    OtherWritersSecondCorrectedAnswer,
                    [],
                    [OtherWritersDomainTag],
                    [$"evidence:{OwnerId}-row-1"])
            ],
            text => text);
        Assert.True(otherPublisherMemory.IsSuccess, otherPublisherMemory.ErrorMessage);

        // The registration order of our record: the test reads it from the registry itself in the same window.
        long? removedRegistrationOrder = null;

        // THE WINDOW: the fixing of the set refuses, and exactly before its refusal another publisher removes
        // our just registered record and publishes its own successor.
        lessonStore.RefuseCommit = true;
        lessonStore.BeforeRefusedCommit = () =>
        {
            // Our record is now the freshest one of this owner: it is precisely its order that is removed.
            var ours = units.ResolveLatestById<string, string>(OwnerId);
            Assert.True(ours.IsSuccess, ours.ErrorMessage);
            Assert.Same(candidate.CorrectedUnit, ours.Value!.Unit);
            Assert.Equal("1.0.1", ours.Value.Descriptor.Version);
            removedRegistrationOrder = ours.Value.Descriptor.RegistrationOrder;

            // Someone else's replacement: the pair "the description and the memory object" of our registration leaves the table.
            var replaced = units.PublishReplacingRegistration<string, string>(
                OwnerId,
                ours.Value.Descriptor.RegistrationOrder,
                ours.Value.Descriptor.RegistrationOrder + 1,
                OtherWritersOwnerRole,
                OtherWritersDomainTag,
                "2.0.0",
                LogicalUnitTrustState.Trusted,
                isLearned: true,
                otherPublisherMemory.Value!);
            Assert.True(replaced.IsSuccess, replaced.ErrorMessage);
        };

        // An ordinary product call of the publication: this test has no other path.
        var refused = writer.PublishCorrectedOwner(candidate, CancellationToken.None);

        // It is precisely the refusal of the fixing that goes outside and not the refusal of an absent trained set.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            OtherWritersLessonCommitBarrierStore.RefusedCommitErrorCode,
            refused.ErrorCode);

        // The fixing was called exactly once, and someone else's replacement in its window really took place.
        Assert.Equal(1, lessonStore.CommitCalls);
        Assert.True(removedRegistrationOrder.HasValue);

        // The records of this owner after the refusal: their composition is precisely the proof of the meaning of the answer "no".
        var ownerDescriptors = units.ListDescriptors()
            .Where(descriptor => descriptor.UnitId == OwnerId)
            .ToList();

        // THE FIRST ASSERTION: our record is NOT in the registry, either by the version number or by its registration
        // order. It is precisely this and not "the version is published" that the answer "no" of the cancellation means.
        Assert.DoesNotContain(ownerDescriptors, descriptor => descriptor.Version == "1.0.1");
        Assert.DoesNotContain(
            ownerDescriptors,
            descriptor => descriptor.RegistrationOrder == removedRegistrationOrder!.Value);

        // THE SECOND ASSERTION: the live version of the owner is SOMEONE ELSE'S and newer.
        var liveAfterRefusal = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(liveAfterRefusal.IsSuccess, liveAfterRefusal.ErrorMessage);
        Assert.Same(otherPublisherMemory.Value!, liveAfterRefusal.Value!.Unit);
        Assert.NotSame(candidate.CorrectedUnit, liveAfterRefusal.Value.Unit);
        Assert.Equal("2.0.0", liveAfterRefusal.Value.Descriptor.Version);

        // THE THIRD ASSERTION: the owner's set of lessons in force has stayed the FORMER one, that is, the answer before
        // the correction: our set has not been fixed after all.
        var lessonsAfterRefusal = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(lessonsAfterRefusal.IsSuccess, lessonsAfterRefusal.ErrorMessage);
        Assert.Equal("archive", Assert.Single(lessonsAfterRefusal.Value!).Output);

        // THE MAIN ASSERTION: the withdrawn pending set row is NOT returned. A repeated publication
        // of THE SAME candidate receives the named refusal "the trained set is not found" even when
        // the fixing no longer refuses. This is precisely the named open boundary: the already paid-for
        // native training of this candidate is lost here, and the product does not let its set be fixed on top of a newer
        // state of someone else.
        lessonStore.RefuseCommit = false;
        lessonStore.BeforeRefusedCommit = null;
        var retried = writer.PublishCorrectedOwner(candidate, CancellationToken.None);
        Assert.False(retried.IsSuccess);
        Assert.Equal(
            RegistryAddressedCorrectionWriter<string>.PendingLessonsMissingErrorCode,
            retried.ErrorCode);

        // The repetition did not reach the lesson store: there is still one fixing.
        Assert.Equal(1, lessonStore.CommitCalls);

        // The surviving pair of the other publisher is not touched: the live memory and its version number have stayed the former ones.
        var latestAfterRetry = units.ResolveLatestById<string, string>(OwnerId);
        Assert.True(latestAfterRetry.IsSuccess, latestAfterRetry.ErrorMessage);
        Assert.Same(otherPublisherMemory.Value!, latestAfterRetry.Value!.Unit);
        Assert.Equal("2.0.0", latestAfterRetry.Value.Descriptor.Version);
    }

    // The limit of simultaneously pending sets: when the limit is reached, the preparation of a new candidate
    // REFUSES with a named code and does not create a new row, the already prepared candidate is INTACT, and
    // the release of its row gives a place again. This is NOT a process crash and NOT the atomicity of files.
    [Fact]
    public void OtherWriters_GenericWriterRefusesPreparationWhenPendingCandidateLimitReached()
    {
        // The unit registry, the real lesson store and a writer with a limit of ONE place.
        var units = new InMemoryLogicalUnitRegistry();
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();
        var writer = new RegistryAddressedCorrectionWriter<string>(units, lessonStore, 1);
        // The first owner and its trained candidate take the only place.
        const string FirstOwnerId = "q12-other-writers-pending-limit-first";
        var first = PrepareGenericOwnerCandidate(lessonStore, writer, FirstOwnerId, "1.0.0");
        // The second preparation: the live object of the owner is not needed, the limit stands before the corpus is read.
        var refused = writer.TrainCorrectedOwner(
            null!,
            first.Owner,
            new AddressedCorrectionAnsweredMaterial<string>(
                FirstOwnerId + "-delivery", OtherWritersQuery, "archive", "archive", []),
            FirstOwnerId + "-row-1",
            OtherWritersCorrectedAnswer,
            CancellationToken.None);
        // THE FIRST ASSERTION: the refusal came with PRECISELY the code of the pending sets limit.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            RegistryAddressedCorrectionWriter<string>.PendingCandidateLimitReachedErrorCode,
            refused.ErrorCode);
        // THE SECOND ASSERTION: the row of the first candidate is INTACT: the release finds it and withdraws it.
        var released = writer.ReleaseOwnPreparedCandidate(first);
        Assert.True(released.IsSuccess, released.ErrorMessage);
        Assert.True(released.Value);
        // THE THIRD ASSERTION: the released place again accepts an ordinary preparation.
        var second = PrepareGenericOwnerCandidate(
            lessonStore, writer, "q12-other-writers-pending-limit-second", "1.0.0");
        Assert.Equal("1.0.1", second.NextVersion);
    }
}
