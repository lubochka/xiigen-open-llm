// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using ContinuousLearning;
using DesignConversionDomain;

public sealed class DesignConversionLocalIndependentQwenRuntimeCanaryTests
{
    internal const string EnabledEnvironmentName =
        "XIIGEN_RUN_LOCAL_QWEN_JUDGE_CANARY";

    [LocalQwenJudgeCanaryFact]
    public async Task LocalQwenJudge_FourCallsChooseSameQualityAndReverseDirectionOnSwap()
    {
        RequireWindowsRuntime();
        RequireExplicitAcceptance();

        // The canary does not guess the model from the Ollama list: it uses the same
        // three exact pins that are mandatory for a production launch.
        var modelId = RequiredEnvironment(
            ContinuousLearningModelServerConfigurationLoader
                .ModelIdEnvironmentName);
        var manifestDigest = RequiredEnvironment(
            ContinuousLearningModelServerConfigurationLoader
                .OllamaManifestDigestEnvironmentName);
        var modelLayerDigest = RequiredEnvironment(
            ContinuousLearningModelServerConfigurationLoader
                .OllamaModelLayerDigestEnvironmentName);
        var configuration = ContinuousLearningTp1DpoConfiguration.Create(
            modelId,
            manifestDigest,
            modelLayerDigest,
            maxTeacherCalls: 4,
            EvidenceRef('a'),
            EvidenceRef('b'),
            Enumerable.Range(1, 32).Select(static value => (byte)value).ToArray());
        Assert.True(configuration.IsSuccess, configuration.ErrorMessage);
        var created = DesignConversionLocalIndependentPreferenceEvaluator.Create(
            configuration.Value!);
        Assert.True(created.IsSuccess, created.ErrorMessage);
        using var evaluator = created.Value!;
        using var totalDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(9));
        var directions = new List<string>();

        for (var index = 0; index < 4; index++)
        {
            var generatedIsGood = index < 2;
            var pair = DesignConversionLocalIndependentPreferenceEvaluatorTests
                .CreatePair(
                    $"real-qwen-canary-{index}",
                    generatedIsGood,
                    neutralizeQualityMetadata: true);
            var observedAtUtc = DateTimeOffset.UtcNow;
            var issued = await evaluator.IssueAsync(
                DesignConversionDpoGenerator.Sha256Ref(
                    $"real-qwen-canary-root-{index}"),
                pair,
                observedAtUtc,
                totalDeadline.Token);

            Assert.True(
                issued.IsSuccess,
                $"Вызов {index + 1} из 4 завершился ошибкой {issued.ErrorCode}: " +
                issued.ErrorMessage);
            var receipt = Assert.IsType<
                DesignConversionIndependentPreferenceEvidence>(issued.Value);
            var expectedDirection = generatedIsGood
                ? DesignConversionIndependentPreferenceEvidenceContract.GeneratedSide
                : DesignConversionIndependentPreferenceEvidenceContract.IncumbentSide;
            Assert.Equal(expectedDirection, receipt.PreferredDirection);
            Assert.Equal(
                LocalQwenOllamaInferenceProfileAuthority.Evaluation.ProfileId,
                receipt.EvaluationProfileId);
            Assert.Equal(
                LocalQwenOllamaInferenceProfileAuthority.Evaluation
                    .ConfigurationSha256,
                receipt.EvaluationProfileConfigurationSha256);
            Assert.True(
                evaluator.TryConsumeEvidence(
                    DesignConversionDpoGenerator.Sha256Ref(
                        $"real-qwen-canary-root-{index}"),
                    pair,
                    DateTimeOffset.UtcNow,
                    out var consumed));
            Assert.Equal(receipt.ReceiptSha256, consumed.ReceiptSha256);
            Assert.False(
                evaluator.TryConsumeEvidence(
                    DesignConversionDpoGenerator.Sha256Ref(
                        $"real-qwen-canary-root-{index}"),
                    pair,
                    DateTimeOffset.UtcNow,
                    out _));
            directions.Add(receipt.PreferredDirection);
        }

        Assert.Equal(
            new[] { "generated", "generated", "incumbent", "incumbent" },
            directions);
        // The test deliberately does not pass receipts to the pair generator or the trainer:
        // the real call measures only the independence of the decision and the one-shot custody.
    }

    private static string RequiredEnvironment(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Для включённого Qwen canary обязательна производственная переменная {name}.");
        }
        return value;
    }

    private static void RequireWindowsRuntime()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new InvalidOperationException(
                "Включённый Qwen canary обязан падать вне Windows, а не " +
                "маскироваться runtime skip.");
        }
    }

    private static void RequireExplicitAcceptance()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable(EnabledEnvironmentName),
                "1",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Для включённого Qwen canary обязательна явная переменная {EnabledEnvironmentName}=1.");
        }
    }

    private static string EvidenceRef(char value)
        => $"sha256:{new string(value, 64)}";
}

file sealed class LocalQwenJudgeCanaryFactAttribute : FactAttribute
{
    public LocalQwenJudgeCanaryFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            // A skip at discovery time is an anti-cheating boundary: an ordinary
            // Linux/WSL run sees NotExecuted, not a runtime `$XunitDynamicSkip$`
            // failure. With a real Windows opt-in the test body itself checks, fail-closed,
            // the model pins and the answer quality.
            Skip = "WINDOWS_ONLY_RUNTIME: локальный Qwen/Ollama canary запускается на Windows.";
            return;
        }

        if (!string.Equals(
                Environment.GetEnvironmentVariable(
                    DesignConversionLocalIndependentQwenRuntimeCanaryTests
                        .EnabledEnvironmentName),
                "1",
                StringComparison.Ordinal))
        {
            // The absence of an opt-in is not a green result and not a reason to poke
            // the model: the row stays visible as NotExecuted until explicit acceptance.
            Skip = "OPTIONAL_LOCAL_RUNTIME: задайте " +
                DesignConversionLocalIndependentQwenRuntimeCanaryTests
                    .EnabledEnvironmentName +
                "=1 для четырёх реальных вызовов Qwen.";
        }
    }
}
