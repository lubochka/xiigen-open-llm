// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The diagnostic panel for position 04 of the queue (the card N62-R1, experiment N62-R1-01).
//
// Why it exists. The original experiment compared two arms by the weights and by the allocated
// memory and itself wrote into the bridge: "Evaluate/Generate are not called; the quality
// of the answers is not measured here". Therefore the main thing cannot be learned from it: whether
// the student learned anything at all. The audit of 23.10 required first to build a panel over
// the states already saved and NOT to pay for new training.
//
// What the panel does. It takes the same base model, the same tokenizer, the same file
// of lessons and the same answer boundaries as the experiment itself, and reads three states: the base
// before the training and the saved outcomes of both arms. For each lesson it measures
// the likelihood of the right and the wrong answer, their gap, the freely generated
// answer, the match with the exact right answer and the share of matched words.
//
// What the panel does NOT do: not one training step, not one optimizer step,
// not one write into the saved state. This is checked by the product
// meter itself: it compares the snapshot of the weights before and after the reading and refuses if
// the state has moved.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using ModelServer;
using TrainableRouter.Training;
using TransformerModel;

internal static class Program
{
    // The only canonical root of the project.
    private const string Root = "C:/Projects/llm_mvp_core";

    // The description of one saved experiment: where its arms lie, with which file it
    // was trained, at which step the outcome is saved and which qualified start
    // is assigned by the audit for the repeated measurement.
    private sealed record StudyProfile(
        string Name, string Root, string LessonsPath, string LessonsSha256,
        string CheckpointStep, string LearnedStart);

    // Position 04 of the queue. Positions 05 and 06 have bit for bit the same weights in all
    // the arms and the same file of lessons, so they do not require a separate reading:
    // the identity is proven by the bytes and not by an assumption.
    private static readonly StudyProfile N62R1 = new(
        Name: "N62-R1-01",
        Root: Root + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01",
        LessonsPath: Root + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/train.jsonl",
        LessonsSha256: "abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41",
        CheckpointStep: "dpo_policy_step_000002.bin",
        LearnedStart: Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1/S0.weights.bin");

    // Position 07 of the queue: the same base and the same tokenizer, but one lesson about
    // the postfix increment and one update per arm.
    private static readonly StudyProfile Lf03 = new(
        Name: "LF-03-01",
        Root: Root + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01",
        LessonsPath: Root + "/experiments-v2/RP01-MICRO/LF-03/train.jsonl",
        LessonsSha256: "5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e",
        CheckpointStep: "dpo_policy_step_000001.bin",
        LearnedStart: Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1/S0.weights.bin");

    // The pins of the passport from the experiment's study.json. The panel must read the same base.
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";

    // The product meter writes its receipts only here and accepts
    // a candidate state only from here as well.
    private const string Parent = Root + "/training-artifacts/experiments/code-documentation-simulation";

    // Where the panel puts its own result; the attempt number is given by an argument.
    private static string Attempt = Root + "/experiments-v2/RP01-MICRO/N62-PANEL-01/results/attempt-0001";

    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static int Main(string[] args)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            // The first measurement goes into attempt 0001, the repeated one after the correction
            // into 0002. The former attempt is not overwritten.
            var attemptName = args.Length > 0 ? args[0] : "attempt-0001";
            var study = args.Length > 1 && args[1] == "lf03" ? Lf03 : N62R1;
            if (attemptName.Length is < 1 or > 32 || !attemptName.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
                throw new ArgumentException("N62_PANEL_ATTEMPT_NAME_INVALID: " + attemptName);
            Attempt = Root + "/experiments-v2/RP01-MICRO/N62-PANEL-01/results/" + attemptName;
            // A repeated launch on top of a ready result is forbidden: the former
            // run is not overwritten and is not "caught up".
            if (Directory.Exists(Attempt))
                throw new InvalidOperationException("N62_PANEL_ATTEMPT_EXISTS: " + Attempt);
            Directory.CreateDirectory(Attempt);

            // The material of the lessons is taken exactly as the one on which the arm was trained, and
            // is compared by the checksum from the passport of the experiment.
            var lessonBytes = File.ReadAllBytes(study.LessonsPath);
            var lessonSha = Sha(lessonBytes);
            if (!lessonSha.StartsWith(study.LessonsSha256, StringComparison.Ordinal))
                throw new InvalidOperationException($"N62_PANEL_INPUT_CHANGED: {lessonSha}");

            // A copy of the material is put next to the result, so that the report can be read
            // without turning to a foreign directory.
            var panelPath = Path.Combine(Attempt, "panel.jsonl");
            File.WriteAllBytes(panelPath, lessonBytes);

            // The candidate states are carried over to the directory that the product
            // meter requires; the original files of the experiment are not touched.
            var staged = Path.Combine(Parent, "n62-panel-01-staged-" + study.Name.ToLowerInvariant());
            Directory.CreateDirectory(staged);
            var candidates = new List<(string State, string? Path, string? Sha)>
            {
                // The base before the training: no candidate is given at all.
                ("W0", null, null),
            };
            foreach (var arm in new[] { "A", "B" })
            {
                var source = Path.Combine(study.Root, arm, "checkpoints", study.CheckpointStep);
                if (!File.Exists(source))
                    throw new FileNotFoundException("N62_PANEL_CHECKPOINT_MISSING", source);
                var destination = Path.Combine(staged, $"{arm}-step-000002.bin");
                if (!File.Exists(destination))
                    File.Copy(source, destination);
                candidates.Add(($"{arm}-SAVED", destination, Sha(File.ReadAllBytes(destination))));
            }

            // The correction: the same measurement on a qualified trained start.
            // It is read only if it physically exists; the panel does not create
            // an invented state.
            if (File.Exists(study.LearnedStart))
            {
                var destination = Path.Combine(staged, "learned-start.bin");
                if (!File.Exists(destination))
                    File.Copy(study.LearnedStart, destination);
                candidates.Add(("LS", destination, Sha(File.ReadAllBytes(destination))));
            }

            // The generation settings are taken from the same checked configuration
            // as in the experiment; the meter limits the length of the answer to 256 tokens.
            var options = Configuration();
            var settings = options.Settings.MaxNewTokens is > 0 and <= 256
                ? options.Settings
                : options.Settings with { MaxNewTokens = 64 };

            // Each state is read by a separate call of the product
            // meter. It computes the likelihoods itself, generates the answers and
            // checks that the weights have not moved.
            var receipts = new List<object>();
            foreach (var (state, path, sha) in candidates)
            {
                var runId = "n62-panel-01-" + attemptName.Replace("attempt-", "a") + "-" +
                            study.Name.ToLowerInvariant().Replace("-", "") + "-" +
                            state.ToLowerInvariant().Replace("-", "");
                var evaluation = new SimulationDpoEvaluationOptions(
                    RepositoryRoot: Root,
                    RunId: runId,
                    PanelPath: panelPath,
                    PanelSha256: lessonSha,
                    CandidatePath: path,
                    CandidateSha256: sha,
                    Settings: settings,
                    LoadModels: LoadModels);

                var result = CodeDocumentationSimulationDpoExperiment.Evaluate(evaluation, CancellationToken.None);
                var receiptPath = result.IsSuccess
                    ? result.Value!
                    : Path.Combine(Parent, runId, "evaluation-receipt.json");
                // A refusal of the meter is saved too: it is an observation and not a reason
                // to stop the panel.
                receipts.Add(new
                {
                    state,
                    runId,
                    candidate = path,
                    candidateSha256 = sha,
                    succeeded = result.IsSuccess,
                    errorCode = result.IsSuccess ? null : result.ErrorCode,
                    receiptPath,
                    receipt = File.Exists(receiptPath)
                        ? JsonDocument.Parse(File.ReadAllText(receiptPath)).RootElement.Clone()
                        : (JsonElement?)null,
                    generations = ReadGenerations(Path.Combine(Parent, runId)),
                });
                Console.WriteLine($"{state}: {(result.IsSuccess ? "ok" : result.ErrorCode)} -> {receiptPath}");
            }

            WriteNew(Path.Combine(Attempt, "states.json"), new
            {
                experiment = "N62-PANEL-01",
                study = study.Name,
                purpose = "diagnostic readout of saved states; zero training",
                lessonsSha256 = lessonSha,
                settings,
                optimizerSteps = 0,
                trainCalls = 0,
                wholeRunSeconds = Elapsed(started),
                states = receipts,
            });
            Console.WriteLine("N62_PANEL_COMPLETE");
            return 0;
        }
        catch (Exception exception)
        {
            // The refusal is saved with its original text: the panel does not mask it.
            Console.Error.WriteLine(exception.ToString());
            try
            {
                Directory.CreateDirectory(Attempt);
                File.WriteAllText(Path.Combine(Attempt, "panel-failure.txt"), exception.ToString(), Utf8);
            }
            catch
            {
                // The impossibility of writing the refusal down must not replace the refusal itself.
            }
            return 1;
        }
    }

    // The checked generation configuration: exactly the one whose checksum
    // the passport of the experiment recorded.
    private static CodeDocumentationGenerationOptions Configuration()
    {
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null,
        }, Root, CancellationToken.None);
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException("N62_PANEL_CONFIG_REFUSED: " + verified.ErrorCode);
        return verified.Value;
    }

    // The same load of the base as in the experiment itself: the policy model and the frozen
    // reference are read from the saved root and compared by the passport.
    private static SimulationDpoModelContext LoadModels(CancellationToken cancellationToken)
    {
        var options = Configuration();

        CodeDocumentationRepositoryOwnedModelCheckpointStart Load()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null)
                throw new InvalidOperationException("N62_PANEL_START_REFUSED: " + loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.Step != 1 || parent.ParentCheckpoint is not null ||
                parent.ManifestSha256 != B0ManifestSha256 || parent.WeightsSha256 != B0WeightsSha256 ||
                loaded.Value.Model.GetCheckpointParameterEntries().Count != 55 ||
                loaded.Value.Model.BaseParameters.Count != 39)
                throw new InvalidOperationException("N62_PANEL_SAVED_ROOT_IDENTITY_MISMATCH");
            return loaded.Value;
        }

        var policy = Load();
        var reference = Load();
        var weights = Path.GetFullPath(Path.Combine(Root, policy.ParentManifest!.RepositoryRelativeWeightsPath));
        if (Sha(File.ReadAllBytes(weights)) != B0WeightsSha256)
            throw new InvalidOperationException("N62_PANEL_SAVED_B0_CHANGED");
        return new(policy.Model, reference.Model, options.Tokenizer, options.StartRequest.LoraConfig!,
            options.StartRequest.AdapterSeedAuthority!, weights, B0WeightsSha256,
            token => { token.ThrowIfCancellationRequested(); return Load().Model; });
    }

    // The meter saves the freely generated answers in separate files;
    // the panel reads them as they are, without making anything up.
    private static List<object> ReadGenerations(string directory)
    {
        var found = new List<object>();
        if (!Directory.Exists(directory))
            return found;
        foreach (var file in Directory.GetFiles(directory, "generation-*.json").OrderBy(x => x, StringComparer.Ordinal))
            found.Add(JsonDocument.Parse(File.ReadAllText(file)).RootElement.Clone());
        return found;
    }

    private static void WriteNew(string path, object payload)
        => File.WriteAllText(path, JsonSerializer.Serialize(payload, Json), Utf8);

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static double Elapsed(long started)
        => (double)(Stopwatch.GetTimestamp() - started) / Stopwatch.Frequency;
}
