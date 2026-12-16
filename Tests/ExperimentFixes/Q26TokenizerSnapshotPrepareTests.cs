// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace LlmFromScratch.Tests;

// One ordinary exact preparation. This does not start a training campaign.
public sealed class Q26TokenizerSnapshotPrepareTests
{
    [Fact]
    public async Task OrdinaryPrepareExecution_CapturesTheTokenizerOnceForTheExactList()
    {
        // The same two preferences already prepared by the logical DPO caller.
        var preferences = new[]
        {
            Preference("Classify jwt auth.", "SECURITY", "UI"),
            Preference("Classify figma export failure.", "FIGMA", "AUTH")
        };
        // The same small tokenizer corpus that caller already trains for those rows.
        var tokenizer = Tokenizer();
        // A quiet caller must take the shared snapshot, not the per-pair observer path.
        Assert.Null(LogicalDpoTrainingUnit.BatchTokenizationObserverForTesting);

        using var captures = DpoExactPairMaterial.DpoTokenizerCaptureCountScope.Begin();
        // Bytes allocated by this prepare call alone, before any later check.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var prepared = LogicalDpoTrainingUnit.PrepareExecution(
            preferences, tokenizer, DpoExactPairMaterial.Version);
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        // Two pairs, one Save/Load.
        var prepareCaptureCount = captures.Captures;
        Assert.Equal(1, prepareCaptureCount);
        Assert.Equal(2, prepared.Value!.OptimizerInputs.Count);
        var firstSha = tokenizer.ComputeStateSha256();
        foreach (var input in prepared.Value.OptimizerInputs)
        {
            var material = Assert.IsType<DpoExactPairMaterial>(input.Batch.Batch.ExactMaterial);
            Assert.False(string.IsNullOrWhiteSpace(material.DigestSha256));
            Assert.Equal(firstSha, material.TokenizerSha256);
            Assert.Equal(tokenizer.VocabSize, material.TokenizerVocabSize);
            Assert.True(material.PromptLength >= 1);
            Assert.True(material.ChosenLength > material.PromptLength);
            Assert.True(material.RejectedLength > material.PromptLength);
        }
        Assert.NotEqual(
            prepared.Value.OptimizerInputs[0].Batch.Batch.ExactMaterial!.DigestSha256,
            prepared.Value.OptimizerInputs[1].Batch.Batch.ExactMaterial!.DigestSha256);

        // Restoring an optimizer state without its continuation proof must still fail.
        var trainingStarted = false;
        var previousSink = LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting;
        LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting =
            (_, _) => trainingStarted = true;
        var checkpointDirectory = Path.Combine(
            Path.GetTempPath(), $"q26-fix-ts-{Guid.NewGuid():N}");
        string continuationError;
        try
        {
            var policy = new LlmModel(TinyConfig());
            var reference = new LlmModel(TinyConfig());
            var lease = new RefusalLease();
            var request = new LogicalDpoTrainingRequest(
                policy,
                reference,
                tokenizer,
                checkpointDirectory,
                preferences,
                new LoraConfig
                {
                    Rank = 2,
                    Alpha = 4,
                    Dropout = 0,
                    TargetModules = ["q_proj", "v_proj"]
                },
                AdmissionCapabilities: Admission(lease),
                OptimizerStateToRestore: new AdamWPortableState(
                    AdamWPortableState.CurrentFormatVersion,
                    1,
                    Array.Empty<AdamWPortableParameterState>()))
            {
                PreparedExecution = prepared.Value,
                MaterialVersion = DpoExactPairMaterial.Version
            };
            var refused = await new LogicalDpoTrainingUnit().ExecuteAsync(
                new LogicalUnitRequest<LogicalDpoTrainingRequest>(
                    "q26-missing-continuation-proof",
                    LogicalDpoTrainingUnit.Id,
                    LogicalDpoTrainingUnit.Role,
                    LogicalDpoTrainingUnit.DomainTag,
                    request,
                    new LogicalExecutionFlags(),
                    new Dictionary<string, object>()));
            Assert.False(refused.IsSuccess);
            Assert.Equal(DpoExecutionProfile.MismatchErrorCode, refused.ErrorCode);
            continuationError = refused.ErrorCode!;
            Assert.False(trainingStarted);
            Assert.Equal(0, lease.Permits);
            Assert.False(Directory.Exists(checkpointDirectory));
            // The refusal reads the already prepared pairs. It does not capture again.
            Assert.Equal(prepareCaptureCount, captures.Captures);
        }
        finally
        {
            LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting = previousSink;
            if (Directory.Exists(checkpointDirectory))
                Directory.Delete(checkpointDirectory, recursive: true);
        }

        // The next preparation captures again. The first snapshot was not cached.
        var later = LogicalDpoTrainingUnit.PrepareExecution(
            preferences, tokenizer, DpoExactPairMaterial.Version);
        Assert.True(later.IsSuccess, later.ErrorMessage);
        var laterCaptureCount = captures.Captures;
        Assert.Equal(prepareCaptureCount + 1, laterCaptureCount);
        Assert.Equal(firstSha, later.Value!.OptimizerInputs[0].Batch.Batch.ExactMaterial!.TokenizerSha256);

        // A mutated tokenizer is not served the previous copy.
        tokenizer.Train("abab abab abab abab", 260);
        var mutated = LogicalDpoTrainingUnit.PrepareExecution(
            preferences, tokenizer, DpoExactPairMaterial.Version);
        Assert.True(mutated.IsSuccess, mutated.ErrorMessage);
        var mutatedCaptureCount = captures.Captures;
        Assert.Equal(laterCaptureCount + 1, mutatedCaptureCount);
        Assert.NotEqual(firstSha, mutated.Value!.OptimizerInputs[0].Batch.Batch.ExactMaterial!.TokenizerSha256);
        Assert.Equal(
            tokenizer.ComputeStateSha256(),
            mutated.Value.OptimizerInputs[1].Batch.Batch.ExactMaterial!.TokenizerSha256);

        // One direct pair still captures once for that pair.
        var beforeDirect = captures.Captures;
        var direct = DpoExactPairMaterial.CreateBatch(
            tokenizer,
            preferences[0].Prompt,
            preferences[0].Chosen,
            preferences[0].Rejected,
            DpoTrainerPairCustoms.CreateAdmitted(
                preferences[0].Prompt,
                preferences[0].Chosen,
                preferences[0].Rejected,
                DpoPairSideAuthorKind.DeterministicGenerator,
                DpoPairSideAuthorKind.DeterministicGenerator,
                nameof(LogicalDpoTrainingUnit)).Admission);
        Assert.NotNull(direct.ExactMaterial);
        Assert.Equal(beforeDirect + 1, captures.Captures);

        var report = string.Join(Environment.NewLine, new[]
        {
            "FIX-TS Q26 prepare capture count: " + prepareCaptureCount,
            "FIX-TS Q26 prepare allocated bytes: " + allocatedBytes,
            "FIX-TS Q26 exact material pairs: 2",
            "FIX-TS Q26 missing continuation proof error: " + continuationError,
            "FIX-TS Q26 later prepare capture count: " + laterCaptureCount,
            "FIX-TS Q26 mutated tokenizer capture count: " + mutatedCaptureCount,
            "FIX-TS Q26 historical peak memory +13.17% and prepare time +146.48% were not rerun"
        });
        Console.WriteLine(report);
        var consolePath = Path.Combine(RepositoryRoot(), "artifacts", "fbe", "FIX-TS", "q26-snapshot-console.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(consolePath)!);
        File.WriteAllText(consolePath, report + Environment.NewLine);
    }

    // The two-row fixture already used by LogicalDpoTrainingUnit.PrepareExecution.
    private static LogicalDpoPreferenceExample Preference(string prompt, string chosen, string rejected)
        => new(prompt, chosen, rejected, [1f, 0f])
        {
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
        };

    // Same training text the existing logical-unit caller uses for these rows.
    private static BpeTokenizer Tokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(
            " jwt oauth token authorization tenant layout screen typography button design classify prompt security ui figma export failure frame returned no data auth",
            300);
        return tokenizer;
    }

    // Small enough that the refusal constructs models and still does not train.
    private static ModelConfig TinyConfig() => new()
    {
        VocabSize = 512,
        ContextLen = 128,
        HiddenDim = 16,
        NumLayers = 1,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 32
    };

    private static LogicalCapabilityTrainingAdmissionCapabilities Admission(RefusalLease lease)
    {
        var logical = LogicalDpoMutationAdmissionCapability.Issue(lease);
        Assert.True(logical.IsSuccess, logical.ErrorMessage);
        var attestation = LogicalCapabilityExecutableManifestAttestationCapability.Issue(lease);
        Assert.True(attestation.IsSuccess, attestation.ErrorMessage);
        return new LogicalCapabilityTrainingAdmissionCapabilities(
            logical.Value!,
            DpoMutationAdmissionCapability.Issue(lease),
            attestation.Value!);
    }

    private static string RepositoryRoot()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var current = new DirectoryInfo(start);
            while (current is not null)
            {
                if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                    return current.FullName;
                current = current.Parent;
            }
        }

        throw new DirectoryNotFoundException("Repository root with LlmFromScratch.sln was not found.");
    }

    // Supplies the admission bundle the caller requires, and records if a permit is taken.
    private sealed class RefusalLease :
        ILogicalCapabilityTrainingAdmissionLease,
        ILogicalDpoMutationAdmissionIssuer,
        IDpoMutationAdmissionIssuer,
        ILogicalCapabilityExecutableManifestAttestationIssuer
    {
        public int Permits;

        public OperationResult<IDisposable> AcquireMutationPermit()
        {
            Permits++;
            return OperationResult<IDisposable>.Ok(new CancellationTokenSource());
        }

        OperationResult<IDisposable> ILogicalDpoMutationAdmissionIssuer.AcquireDpoMutationPermit()
            => AcquireMutationPermit();

        IDisposable IDpoMutationAdmissionIssuer.AcquireDpoTrainerMutationPermit()
            => AcquireMutationPermit().Value!;

        OperationResult<LogicalCapabilityExecutableManifestAttestation>
            ILogicalCapabilityExecutableManifestAttestationIssuer.SealExecutableManifest(
                string executableManifestSha256,
                LogicalCapabilityTrainingReplayAttestation replayAttestation)
            => OperationResult<LogicalCapabilityExecutableManifestAttestation>.Fail(
                "Unused synthetic fixture.", "UNUSED");

        public void Dispose() { }
    }
}
