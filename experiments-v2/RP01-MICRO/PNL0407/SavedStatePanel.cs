// The diagnostic panel over the already saved states of experiments 04, 05, 06 and 07.
//
// It TRAINS NOTHING: not a single optimizer step, not a single backward pass,
// not a single write into the saved directories. Only forward passes and reading files.
// It lives inside the experimental copy of ContinuousLearning because it uses
// its very way of loading the state, the one by which the experiments themselves loaded it.

using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;
using DPO;
using ModelServer;
using TensorCore.Core;
using TrainableRouter.Training;
using TransformerModel;

namespace ContinuousLearning;

/// <summary>One state being read: where it is taken from and what it is called in the report.</summary>
public sealed record PanelState(string Name, string Meaning, string? CheckpointPath);

/// <summary>One studied experiment: its lessons and the saved outcomes of the arms.</summary>
public sealed record PanelStudy(
    string Number,
    string Id,
    string LessonsPath,
    string LessonsSha256,
    int LessonCount,
    string ArmACheckpoint,
    string ArmBCheckpoint);

public static class SavedStatePanel
{
    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";

    // The setting and the published base point are the same as those hard-coded in the launchers of the experiments.
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";

    private const string Results =
        RepositoryRoot + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20";

    // The four studied experiments with their saved outcomes.
    private static readonly PanelStudy[] Studies =
    [
        new("04", "N62-R1-01",
            Results + "/N62-R1-01/train.jsonl",
            "abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41", 2,
            Results + "/N62-R1-01/A/checkpoints/dpo_policy_step_000002.bin",
            Results + "/N62-R1-01/B/checkpoints/dpo_policy_step_000002.bin"),
        new("05", "N62-R2-01",
            Results + "/N62-R2-01/train.jsonl",
            "abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41", 2,
            Results + "/N62-R2-01/A/checkpoints/dpo_policy_step_000002.bin",
            Results + "/N62-R2-01/B/checkpoints/dpo_policy_step_000002.bin"),
        new("06", "E-OPT-STEP-01",
            Results + "/E-OPT-STEP-01/train.jsonl",
            "abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41", 2,
            Results + "/E-OPT-STEP-01/A/checkpoints/dpo_policy_step_000002.bin",
            Results + "/E-OPT-STEP-01/B/checkpoints/dpo_policy_step_000002.bin"),
        new("07", "LF-03-01",
            RepositoryRoot + "/experiments-v2/RP01-MICRO/LF-03/train.jsonl",
            "5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e7d6796ba1f6", 1,
            Results + "/LF-03-01/A/checkpoints/dpo_policy_step_000001.bin",
            Results + "/LF-03-01/B/checkpoints/dpo_policy_step_000001.bin")
    ];

    public static void Run(string outputRoot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(outputRoot);
        if (Directory.Exists(outputRoot) || File.Exists(outputRoot))
            throw new InvalidOperationException("PANEL_OUTPUT_EXISTS");
        Directory.CreateDirectory(outputRoot);

        var progress = Path.Combine(outputRoot, "progress.log");
        void Beat(string message) =>
            File.AppendAllText(progress,
                DateTimeOffset.UtcNow.ToString("HH:mm:ss") + " " + message + Environment.NewLine);

        Beat("panel start: reads saved states only, performs no training");

        // The setting and the vocabulary are exactly those used by the experiments themselves.
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, RepositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException("PANEL_CONFIG_UNVERIFIED: " + verified.ErrorCode);
        var options = verified.Value;
        var tokenizer = options.Tokenizer;
        // The encoder is passed as a delegate: the panel does not need to know its concrete type.
        IReadOnlyList<int> Encode(string text) => tokenizer.Encode(text);
        var loraConfig = options.StartRequest.LoraConfig
            ?? throw new InvalidOperationException("PANEL_LORA_CONFIG_MISSING");

        // A fresh model at the published base point. Every call gives a new instance,
        // so the states do not inherit each other.
        LlmModel FreshBase()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null)
                throw new InvalidOperationException("PANEL_START_FAILED: " + loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.ManifestSha256 != B0ManifestSha256)
                throw new InvalidOperationException("PANEL_BASE_IDENTITY_MISMATCH");
            return loaded.Value.Model;
        }

        Beat("loading published base state");
        var baseModel = FreshBase();
        var topology = new FullCheckpointLoraTopology(loraConfig.Rank, loraConfig.TargetModules);
        var baseHash = CombinedHash(baseModel);
        Beat("base state loaded, parameter digest " + baseHash[..12]);

        var studyReports = new List<object>();

        foreach (var study in Studies)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Beat("study " + study.Number + " (" + study.Id + "): reading lessons");

            // The lessons are read by the same native parsing by which the experiment itself read them:
            // an exact fingerprint, an exact number of pairs, no substitutions.
            var rows = CodeDocumentationSimulationDpoExperiment.Inspect(
                study.LessonsPath, study.LessonsSha256, study.LessonCount,
                SimulationDpoDomain.CodeDocumentation);
            if (!rows.IsSuccess || rows.Value is null)
                throw new InvalidOperationException(
                    "PANEL_LESSONS_UNREADABLE " + study.Id + ": " + rows.ErrorCode);
            var lessons = rows.Value;

            var states = new List<object>
            {
                ReadState("base", "опубликованная базовая точка, общая для всех четырёх опытов",
                    baseModel, baseHash, lessons, Encode, study)
            };

            foreach (var (armName, checkpoint) in new[]
                     { ("A", study.ArmACheckpoint), ("B", study.ArmBCheckpoint) })
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!File.Exists(checkpoint))
                    throw new InvalidOperationException("PANEL_CHECKPOINT_MISSING " + checkpoint);

                Beat("study " + study.Number + " arm " + armName + ": opening saved checkpoint read-only");
                var fresh = FreshBase();
                using (var stream = File.OpenRead(checkpoint))
                {
                    var valid = LlmModel.ValidateFullCheckpointArtifact(
                        stream, fresh.Config, topology, stream.Length, cancellationToken);
                    if (!valid.IsSuccess || valid.Value != true)
                        throw new InvalidOperationException(
                            "PANEL_CHECKPOINT_INVALID " + checkpoint + ": " + valid.ErrorCode);
                    stream.Position = 0;
                    fresh.LoadCheckpoint(stream);
                }

                states.Add(ReadState("arm_" + armName,
                    "сохранённый итог плеча " + armName + " опыта " + study.Number,
                    fresh, CombinedHash(fresh), lessons, Encode, study));
            }

            studyReports.Add(new
            {
                number = study.Number,
                id = study.Id,
                lessons_path = study.LessonsPath,
                lessons_sha256 = study.LessonsSha256,
                lesson_count = study.LessonCount,
                lesson_ids = lessons.Select(x => x.Id).ToArray(),
                arm_a_checkpoint = study.ArmACheckpoint,
                arm_b_checkpoint = study.ArmBCheckpoint,
                arm_a_checkpoint_sha256 = HashFile(study.ArmACheckpoint),
                arm_b_checkpoint_sha256 = HashFile(study.ArmBCheckpoint),
                states
            });
            Beat("study " + study.Number + " done");
        }

        var readout = new
        {
            id = "SAVED-STATE-PANEL-0407-01",
            purpose = "состоялось ли усвоение в опытах 04, 05, 06 и 07 — по уже сохранённым состояниям",
            training_performed = false,
            optimizer_steps = 0,
            backward_passes = 0,
            writes_into_saved_studies = 0,
            repository_root = RepositoryRoot,
            config_sha256 = ConfigSha256,
            base_weights_sha256 = B0WeightsSha256,
            base_manifest_sha256 = B0ManifestSha256,
            base_parameter_digest = baseHash,
            tokenizer_state_sha256 = tokenizer.ComputeStateSha256(),
            studies = studyReports,
            limitations = new[]
            {
                "Панель только читает: она не может улучшить результат, лишь измерить записанное",
                "Все показания сняты с подсказкой учителем; свободная генерация не проверяется",
                "Отсутствие усвоения на одном-двух обновлениях не доказывает, что фактор плох",
                "Привязку плеча B опыта 05 к фактически исполнявшейся сборке панель не восстанавливает"
            }
        };

        WriteNew(Path.Combine(outputRoot, "panel.json"), readout);
        Beat("PANEL_DONE");
    }

    // One read slice of the state: the readings over all lessons plus the control of a constant answer.
    private static object ReadState(
        string name, string meaning, LlmModel model, string digest,
        IReadOnlyList<SimulationDpoInputRow> lessons,
        Func<string, IReadOnlyList<int>> encode, PanelStudy study)
    {
        var perLesson = new List<object>();
        var margins = new List<double>();
        var correctTotal = 0;

        foreach (var lesson in lessons)
        {
            var promptIds = encode(lesson.Prompt);
            var chosenIds = encode(lesson.Chosen);
            var rejectedIds = encode(lesson.Rejected);

            var chosen = ScoreResponse(model, promptIds, chosenIds);
            var rejected = ScoreResponse(model, promptIds, rejectedIds);
            var margin = chosen.MeanLogProbability - rejected.MeanLogProbability;
            margins.Add(margin);
            correctTotal += chosen.CorrectTargets;

            perLesson.Add(new
            {
                lesson_id = lesson.Id,
                prompt_tokens = promptIds.Count,
                response_tokens = chosenIds.Count,
                correct_tokens = chosen.CorrectTargets,
                denominator = chosen.TargetCount,
                whole_response_exact = chosen.Exact,
                chosen_nll = -chosen.MeanLogProbability,
                chosen_mean_gold_rank = chosen.MeanGoldRank,
                rejected_nll = -rejected.MeanLogProbability,
                margin_chosen_over_rejected = margin,
                prefers_correct_text = margin > 0
            });
        }

        // The negative control of a constant answer: in experiments 04-06 the right answers
        // of the two lessons are swapped, so the same sign of the advantage on both
        // lessons means that the model holds on to one text regardless of the question.
        bool? constant = margins.Count >= 2
            ? margins.All(x => x > 0) || margins.All(x => x < 0)
            : null;

        return new
        {
            state = name,
            meaning,
            parameter_digest = digest,
            lessons = perLesson,
            correct_tokens_total = correctTotal,
            constant_answer_control = constant is null
                ? "не применим: в опыте " + study.Number + " один урок"
                : constant.Value
                    ? "ПОСТОЯННЫЙ ОТВЕТ: перевес одного знака на обоих уроках"
                    : "не постоянный: перевес разного знака на разных уроках"
        };
    }

    private sealed record Score(
        int CorrectTargets, int TargetCount, bool Exact, double MeanLogProbability, double MeanGoldRank);

    // Reading with teacher forcing: one forward pass over "prompt + answer",
    // then for every token of the answer: is it guessed, how probable is it and in what place.
    private static Score ScoreResponse(
        LlmModel model, IReadOnlyList<int> promptIds, IReadOnlyList<int> responseIds)
    {
        var ids = promptIds.Concat(responseIds).ToArray();
        var tensor = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(tensor, training: false);
        var vocab = model.Config.VocabSize;

        var correct = 0;
        double logProbabilitySum = 0;
        double rankSum = 0;

        for (var k = 0; k < responseIds.Count; k++)
        {
            // The answer token number k is predicted by the position before it.
            var offset = (promptIds.Count + k - 1) * vocab;
            var gold = responseIds[k];

            var max = double.NegativeInfinity;
            var best = 0;
            for (var i = 0; i < vocab; i++)
                if (logits.Data[offset + i] > max) { max = logits.Data[offset + i]; best = i; }

            double sum = 0;
            for (var i = 0; i < vocab; i++) sum += Math.Exp(logits.Data[offset + i] - max);

            var goldScore = logits.Data[offset + gold];
            logProbabilitySum += goldScore - max - Math.Log(sum);

            var above = 0;
            for (var i = 0; i < vocab; i++) if (logits.Data[offset + i] > goldScore) above++;
            rankSum += above + 1;

            if (best == gold) correct++;
        }

        var count = responseIds.Count;
        return new Score(correct, count, correct == count,
            count == 0 ? double.NaN : logProbabilitySum / count,
            count == 0 ? double.NaN : rankSum / count);
    }

    // The fingerprint of all parameters of the model: it checks the claimed match of the states.
    private static string CombinedHash(LlmModel model)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in model.GetCheckpointParameterEntries().OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(entry.Key));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal
                .AsBytes(entry.Parameter.Value.Data.AsSpan()).ToArray());
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }
}
