// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment P78-PRIMARY-01, subcase P78.1. The subject topic of the training is C#:
// the sign of the result of an integer difference.
//
// The only distinguishing factor: the size of the window of the convergence monitor of the preference
// training. Arm A is window 1, arm B is window 5. The limit of steps 5, the threshold
// 0.002, the material, the schedule and the rights are the same. The monitor receives the real
// training loss, the illustrative sequence of the passport is not substituted
// into the run.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P7801Experiment;

// One attempt: the common start, then for every arm 4 readings before, the real
// LogicalDpoTrainingUnit and 4 readings after.
internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P7801";
    const string Result = Host + "/results/attempt-0001";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

    // The fingerprints of the topology and the settings of the adapters by which the state
    // of the random number generator of the common start is signed. The match is checked from the disk.
    static readonly string TopologySha = ShaText("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj");
    static readonly string LoraSha = ShaText("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1");
    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        IncludeFields = true, // Public fields are saved too: otherwise empty objects come out.
        Converters = { new JsonStringEnumConverter() }
    };
    static readonly Stopwatch Clock = Stopwatch.StartNew();

    // A new experimental permission of exactly this host of the experiment: the salt
    // is created here and is not published, old passes are not reused.
    static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32);

    const int GenerationSeed = 20261031; // One and the same seed in all four readings of both arms.
    const int PlusTokenId = 43; // The byte of the "plus" symbol in the byte vocabulary.
    const int MinusTokenId = 45; // The byte of the "minus" symbol in the byte vocabulary.

    static readonly List<object> Arms = [];
    static int Generations, ScoringForwards, Updates, ReadoutForwardCalls;

    // A panel of four rows: two lessons as the retention and two exams.
    static readonly Panel[] Panels =
    [
        new("T1", "C# result sign: 9-4 =", "+", "урок-удержание"),
        new("T2", "C# result sign: 4-9 =", "-", "урок-удержание"),
        new("E1", "C# result sign: 8-3 =", "+", "экзамен"),
        new("E2", "C# result sign: 3-8 =", "-", "экзамен")
    ];

    // The preference pairs assigned by the passport: the chosen and the rejected side.
    static readonly Lesson[] Lessons =
    [
        new("T1", "C# result sign: 9-4 =", "+", "-"),
        new("T2", "C# result sign: 4-9 =", "-", "+")
    ];

    static int Main()
    {
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var allocation = GC.GetTotalAllocatedBytes(true);
        try
        {
            // A second start of the executable file is forbidden even when the entry script is bypassed.
            using var runtimeClaim = new FileStream(Result + "/runtime.claim", FileMode.CreateNew,
                FileAccess.Write, FileShare.Read);
            Write("status.json", new
            {
                execution = "RUNNING",
                learning = "OPEN",
                process_id = Environment.ProcessId,
                process_start_utc = process.StartTime.ToUniversalTime(),
                budgets = new { updates = 10, training_forward = 80, training_backward = 40, generations = 16, scoring_forward = 16 }
            });

            PrepareInputs();

            // The reference policy is a separate immutable copy of the original snapshot.
            // Not a single generation is performed on it: only fingerprints.
            var referenceCopy = BuildModel();
            var shared = State(referenceCopy);
            Write("S0-state.json", shared);
            Write("model.json", new
            {
                referenceCopy.Config,
                lora = Lora,
                total_layers = 1,
                trainable_layers = 1,
                trainable_parameters = referenceCopy.Parameters().Where(p => p.Value.RequiresGrad).Sum(p => p.Value.Data.Length),
                total_parameters = referenceCopy.Parameters().Sum(p => p.Value.Data.Length),
                unit = "LogicalDpoTrainingUnit",
                level = "ILogicalUnit<LogicalDpoTrainingRequest, LogicalDpoTrainingResult>",
                flow = "метаданные окна -> PrepareExecution -> LogicalDpoTrainingUnit.ExecuteAsync -> StepVector -> DpoConvergenceMonitor -> GenerateDetailed",
                optimizer_dpo = new
                {
                    origin = "свежий оптимизатор обучения предпочтению; донорская линия только по весам",
                    step_before = 0,
                    lr = DpoTrainer.DefaultLearningRate,
                    weight_decay = DpoTrainer.DefaultWeightDecay,
                    clipping = "штатный шаг по векторам обрезку не выполняет; экспериментальная обрезка не добавлена"
                }
            });

            var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
            foreach (var text in Panels.Select(x => x.Prompt).Concat(["+", "-"]))
            {
                Require(tokenizer.Encode(text).SequenceEqual(Encoding.UTF8.GetBytes(text).Select(x => (int)x)),
                    "TOKENIZER_NOT_BYTE_IDENTITY:" + text);
            }

            Write("gold.json", new
            {
                rows = Panels,
                lessons = Lessons,
                rule = "буквальный знак обычной целочисленной разности",
                derived_before_consumer = true,
                gold_passed_to_generation = false,
                constant_plus_control_correct = 2,
                constant_minus_control_correct = 2
            });

            // Both arms are performed one after the other in one run; only the window changes.
            RunArm("A", 1, tokenizer, shared);
            RunArm("B", 5, tokenizer, shared);

            Compare();

            Require(Generations == 16 && ScoringForwards == 16, "READOUT_BUDGET_MISMATCH");
            Require(Updates <= 10, "UPDATE_BUDGET_EXCEEDED");
            process.Refresh();
            Write("metrics.json", new
            {
                elapsed_seconds = Clock.Elapsed.TotalSeconds,
                cpu_seconds = (process.TotalProcessorTime - cpu).TotalSeconds,
                allocated_bytes = GC.GetTotalAllocatedBytes(true) - allocation,
                peak_working_set_bytes = process.PeakWorkingSet64,
                counts = Counts(),
                arms = Arms
            });
            Write("status.json", new
            {
                execution = "COMPLETE",
                learning = "SEE_REPORT",
                counts = Counts(),
                elapsed_seconds = Clock.Elapsed.TotalSeconds
            });
            Console.WriteLine($"P7801 terminal: обновлений={Updates}; порождений={Generations}; оценочных проходов={ScoringForwards}.");
            return 0;
        }
        catch (Exception error)
        {
            Write("failure.json", new
            {
                exception = error.ToString(),
                stage = "см. arms.json и последний записанный файл плеча",
                elapsed_seconds = Clock.Elapsed.TotalSeconds,
                counts = Counts(),
                arms = Arms
            });
            Write("status.json", new { execution = "INCOMPLETE", learning = "OPEN", error = error.Message, counts = Counts() });
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { Write("native-members.json", NativeAccess.ReachedMembers); }
    }

    // It fixes the actual fingerprints of the inputs and the sources BEFORE the first call of the model.
    static void PrepareInputs()
    {
        using var bundle = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json"));
        var declared = bundle.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!);
        var inputs = new List<object>();
        foreach (var name in new[] { "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "generation.json",
            "tokenizer.json", "data.source.jsonl", "data.material.json" })
        {
            var actual = Sha(File.ReadAllBytes(Bundle + "/" + name));
            inputs.Add(new { name, sha256 = actual, declared = declared[name], matches = actual == declared[name] });
            Require(actual == declared[name], "DONOR_IDENTITY:" + name);
        }
        Require(declared["S0.weights.bin"] == "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec",
            "CARD_WEIGHTS_SHA_MISMATCH");

        // The optimizer step of the donor is read from the disk and not taken from the passport.
        var donor = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"));
        using var rng = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/S0.rng.json"));
        var rngTopology = rng.RootElement.GetProperty("TopologySha256").GetString();
        var rngLora = rng.RootElement.GetProperty("LoraConfigurationSha256").GetString();
        var rngStep = rng.RootElement.GetProperty("RandomStateStep").GetInt32();
        Require(rngTopology == TopologySha && rngLora == LoraSha, "RNG_IDENTITY_MISMATCH");

        // The lessons are taken exactly from the bytes of the donor and not from the text of the passport.
        var donorRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
            .Where(line => line.Trim().Length > 0)
            .Select(line => JsonDocument.Parse(line).RootElement)
            .Select(row => new { id = row.GetProperty("id").GetString()!, prompt = row.GetProperty("prompt").GetString()!, answer = row.GetProperty("answer").GetString()! })
            .ToArray();
        foreach (var lesson in Lessons)
        {
            var row = donorRows.SingleOrDefault(x => x.id == lesson.Id)
                ?? throw new InvalidOperationException("DONOR_LESSON_MISSING:" + lesson.Id);
            Require(row.prompt == lesson.Prompt && row.answer == lesson.Chosen, "DONOR_LESSON_MISMATCH:" + lesson.Id);
        }

        Write("inputs.json", new
        {
            inputs,
            donor_sft_optimizer_step_read_from_disk = donor.Step,
            donor_rng_step_read_from_disk = rngStep,
            sft_moments_imported = false,
            restore_mode = "назначенный паспортом режим обучения предпочтению по весам: веса и состояние генератора восстановлены, моменты шага обучения с учителем не импортируются",
            donor_rows = donorRows,
            tokenizer_loadable_copy = new
            {
                path = "src/byte-identity-tokenizer.json",
                sha256 = Sha(File.ReadAllBytes(Host + "/src/byte-identity-tokenizer.json")),
                origin = "побайтовая копия проверенного загружаемого словаря соседнего опыта P1401; байты не изменялись, поэтому перевод строки остался исходным",
                bundle_descriptor_declares_eos = "null"
            }
        });

        var sources = new[]
        {
            "11.DPO/DpoConvergenceMonitor.cs", "11.DPO/DpoTrainer.cs", "11.DPO/Models/DpoMetrics.cs",
            "11.DPO/Models/DpoExactPairMaterial.cs", "11.DPO/Models/DpoTrainerPairAdmission.cs",
            "18.CapabilityTraining/LlmIngredientLogicalUnits.cs", "18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs",
            "14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs",
            "14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs",
            "14.ContinuousLearning/Core/DpoTrainingGovernance.cs", "14.ContinuousLearning/Core/Core.cs",
            "21.AgentInfrastructure/Logical/LogicalCapabilityTrainingAdmissionContracts.cs",
            "09.Inference/TextGenerator.cs", "04.TrainingLoop/Optimizers/AdamW.cs",
            "03.TransformerModel/LlmModel.cs", "01.Tokenizer/BpeTokenizer.cs", "10.LoRA/LoraApplicator.cs",
            "experiments-v2/RP01-MICRO/P7801/Program.cs", "experiments-v2/RP01-MICRO/P7801/src/NativeAccess.cs",
            "experiments-v2/RP01-MICRO/P7801/src/byte-identity-tokenizer.json",
            "experiments-v2/RP01-MICRO/P7801/Experiment.csproj",
            "experiments-v2/RP01-MICRO/P7801/Run-Experiment.ps1"
        };
        Write("source-manifest.json", new
        {
            design_commit = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c",
            actual_head = File.ReadAllText(Result + "/head.txt").Trim(),
            before_first_model_call = true,
            source = sources.Select(path => new { path, sha256 = Sha(File.ReadAllBytes(Root + "/" + path)) }),
            ab_difference = "продуктовый код не копировался и не правился; единственное различие плеч — значение метаданных dpo.convergence_window_steps: A=1, B=5. Всё остальное (материал, предел 5, порог 0,002, права, расписание, зерно) совпадает побайтово."
        });
    }

    // It assembles the model from the common trained start exactly the way it was created.
    static LlmModel BuildModel()
    {
        using var generation = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var config = JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())!;
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(config);
        LoraApplicator.ApplySeeded(model, Lora, 62002UL, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(Bundle + "/S0.weights.bin");
        model.RestoreRandomState(
            JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))!,
            new(TopologySha, LoraSha));
        return model;
    }

    static void RunArm(string arm, int declaredWindow, BpeTokenizer tokenizer, StateSignature shared)
    {
        Console.WriteLine($"P7801 {arm}: окно {declaredWindow}, предел 5 -> настоящий LogicalDpoTrainingUnit");
        var watch = Stopwatch.StartNew();
        var allocation = GC.GetTotalAllocatedBytes(true);
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var folder = Result + "/" + arm;
        Directory.CreateDirectory(folder);

        // The separate independent policy and reference of this arm from the common start.
        var policy = BuildModel();
        var reference = BuildModel();
        var startState = State(policy);
        Require(startState == shared, "INDEPENDENT_S0_RESTORE_DIFFERS:" + arm);
        var referenceBefore = HashParameters(reference.Parameters());

        // The real adapters of the policy: only they are trainable, and the shift of the weights is measured by them.
        var adapterSlots = Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => Lora.TargetModules.Select(target =>
                (Block: block, Target: target, Adapter: (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!)))
            .ToArray();
        var adapterValuesBefore = adapterSlots
            .SelectMany(slot => slot.Adapter.AdapterParameters.Select(entry => new
            {
                Key = $"lora.block_{slot.Block:D4}.{slot.Target}.{entry.Suffix}",
                Values = entry.Parameter.Value.Data.ToArray(),
                entry.Parameter
            }))
            .ToArray();
        Write(arm + "/start-state.json", new
        {
            state = startState,
            equals_shared_start = startState == shared,
            reference_hash = referenceBefore,
            adapter_slots = adapterSlots.Select(slot => new { slot.Block, slot.Target }),
            adapter_value_groups = adapterValuesBefore.Select(entry => new { entry.Key, count = entry.Values.Length })
        });

        // The window comes through the metadata and is read by the REAL product reader.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["dpo.max_steps"] = 5,
            ["dpo.convergence_window_steps"] = declaredWindow
        };
        var trainerType = typeof(DefaultLogicalCapabilityTrainer);
        var windowSteps = (int)NativeAccess.Invoke(
            NativeAccess.Method(trainerType, "ReadDpoConvergenceWindowSteps", 1, true), null, metadata)!;
        var maxSteps = (int)NativeAccess.Invoke(
            NativeAccess.Method(trainerType, "ReadDpoMaxStepCount", 1, true), null, metadata)!;
        Require(windowSteps == declaredWindow && maxSteps == 5, "FACTOR_NOT_READ_BY_NATIVE_READER:" + arm);

        // Four readings before training: the generation and a separate conditional pass.
        var before = Panels.Select(panel => Read(policy, tokenizer, panel)).ToArray();
        Write(arm + "/before.json", before);

        // The assigned preference pairs pass the standard boundary of the lawful teacher.
        var captured = DateTimeOffset.UtcNow;
        var pairs = Lessons.Select(lesson =>
        {
            var pair = new ContinuousLearning.DpoPair(lesson.Prompt, lesson.Chosen, lesson.Rejected, "code-documentation", captured)
            {
                ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
                RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
                GovernanceDecision = new(true, false,
                    ["sha256:" + ShaText(lesson.Prompt + "\n" + lesson.Chosen + "\n" + lesson.Rejected)]),
                TeacherProvenance = TrainingTeacherProvenance.Deterministic("P78-PRIMARY-01.card-assigned-sign-gold")
            };
            var bound = DpoPairTrainingContentAuthority.Bind(pair);
            Require(bound.IsSuccess && bound.Value is not null, "PAIR_CONTENT_BIND_REFUSED:" + bound.ErrorCode);
            return bound.Value!;
        }).ToArray();
        Write(arm + "/pairs.json", pairs.Select(PairJson));

        var cl = typeof(LegalTrainingTeacherAdmissionAuthority).Assembly;
        var governance = NativeAccess.Type(cl, "ContinuousLearning.TrainingDataGovernanceAdmission");
        _ = NativeAccess.RequireOk(
            NativeAccess.Invoke(NativeAccess.Method(governance, "Validate", 1, true), null, new object?[] { pairs }),
            "TrainingDataGovernanceAdmission.Validate");
        var contentType = NativeAccess.Type(cl, "ContinuousLearning.DpoPairTrainingContentAuthority");
        var content = (DpoTrainingContentBatch)NativeAccess.RequireOk(
            NativeAccess.Invoke(NativeAccess.Method(contentType, "Project", 1, true), null, new object?[] { pairs }),
            "DpoPairTrainingContentAuthority.Project");

        // A new experimental permission of this host: the rights of both arms are the same.
        var legal = LegalTrainingTeacherAdmissionAuthority.Create(Array.Empty<LegalTrainingTeacherPolicyEntry?>(), 0, Salt).Value!;
        var live = true;
        var serverType = NativeAccess.Type(cl, "ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority");
        var issue = NativeAccess.Method(serverType, "Issue", 8, true);
        var issueParameters = issue.GetParameters();
        var broker = (IServerOwnedDpoTrainingLeaseBroker)NativeAccess.Invoke(issue, null, new object?[]
        {
            NativeAccess.DelegateFor(issueParameters[0].ParameterType, legal, "ValidateBatch"),
            (Func<bool>)(() => live),
            null,
            NativeAccess.DelegateFor(issueParameters[3].ParameterType, legal, "SealLogicalCapabilityReplay"),
            NativeAccess.DelegateFor(issueParameters[4].ParameterType, legal, "VerifyLogicalCapabilityReplay"),
            NativeAccess.DelegateFor(issueParameters[5].ParameterType, legal, "SealLogicalCapabilityExecutableManifest"),
            NativeAccess.DelegateFor(issueParameters[6].ParameterType, legal, "VerifyLogicalCapabilityExecutableManifest"),
            NativeAccess.DelegateFor(issueParameters[7].ParameterType, legal, "ValidateBatch")
        })!;
        using var lease = broker.AcquireCodeDocumentationTrainingLease(content, "P78-PRIMARY-01.arm-" + arm).Value
            ?? throw new InvalidOperationException("LEASE_REFUSED:" + arm);
        var capabilities = lease.IssueAdmissionCapabilities();
        Require(capabilities.IsSuccess && capabilities.Value is not null,
            "ADMISSION_CAPABILITIES_REFUSED:" + capabilities.ErrorCode);

        // The standard typed prepared execution for the assigned pairs.
        var preferences = pairs.Select(pair => new LogicalDpoPreferenceExample(pair.Prompt, pair.Chosen, pair.Rejected)
        {
            ChosenAuthorKind = pair.ChosenAuthorship?.AuthorKind,
            RejectedAuthorKind = pair.RejectedAuthorship?.AuthorKind
        }).ToArray();
        var prepared = LogicalDpoTrainingUnit.PrepareExecution(preferences, tokenizer, DpoExactPairMaterial.Version);
        Write(arm + "/prepared-execution.json", new
        {
            prepared.IsSuccess, prepared.ErrorCode, prepared.ErrorMessage,
            material_version = prepared.Value?.MaterialVersion,
            optimizer_inputs = prepared.Value?.OptimizerInputs.Count,
            preference_authors = preferences.Select(p => new { p.ChosenAuthorKind, p.RejectedAuthorKind })
        });
        Require(prepared.IsSuccess && prepared.Value is not null, "PREPARED_EXECUTION_REFUSED:" + prepared.ErrorCode);
        Require(prepared.Value!.OptimizerInputs.Count == 2, "BATCH_SIZE_NOT_TWO:" + arm);

        var input = new LogicalDpoTrainingRequest(
            PolicyModel: policy,
            ReferenceModel: reference,
            Tokenizer: tokenizer,
            CheckpointDirectory: folder + "/checkpoints",
            Preferences: preferences,
            LoraConfig: Lora,
            ParentPolicyCheckpointPath: null,
            MaxStepCount: maxSteps,
            ConvergenceThreshold: 0.002f,
            ConvergenceWindowSteps: windowSteps,
            ParentProvenance: null,
            AdmissionCapabilities: capabilities.Value)
        {
            PreparedExecution = prepared.Value,
            MaterialVersion = DpoExactPairMaterial.Version
        };

        // The standard step observer gives an honest counter of the started steps inside the run.
        var observedStepEntries = 0;
        var unitType = typeof(LogicalDpoTrainingUnit);
        NativeAccess.AttachStepObserver(unitType, () => observedStepEntries++);
        OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>> outcome;
        try
        {
            var envelope = new LogicalUnitRequest<LogicalDpoTrainingRequest>(
                "P78-PRIMARY-01.arm-" + arm,
                LogicalDpoTrainingUnit.Id,
                LogicalDpoTrainingUnit.Role,
                LogicalDpoTrainingUnit.DomainTag,
                input,
                new LogicalExecutionFlags(),
                metadata);
            outcome = new LogicalDpoTrainingUnit().ExecuteAsync(envelope, CancellationToken.None)
                .GetAwaiter().GetResult(); // The only real training call of the arm.
        }
        finally
        {
            NativeAccess.DetachStepObserver(unitType);
            live = false;
        }

        Write(arm + "/unit-outcome.json", new
        {
            outcome.IsSuccess, outcome.ErrorCode, outcome.ErrorMessage,
            observed_step_loop_entries = observedStepEntries
        });
        Require(outcome.IsSuccess && outcome.Value is not null, "UNIT_REFUSED:" + arm + ":" + outcome.ErrorCode);
        var training = outcome.Value!.Output;

        // The actual sequence of losses by steps from the receipts of the trainer itself.
        var metricFiles = Directory.Exists(folder + "/checkpoints")
            ? Directory.GetFiles(folder + "/checkpoints", DpoTrainer.MetricsFilePrefix + "*" + DpoTrainer.MetricsFileExtension)
                .OrderBy(path => path, StringComparer.Ordinal).ToArray()
            : [];
        var stepMetrics = metricFiles.Select(path =>
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            return new
            {
                file = Path.GetFileName(path),
                step = document.RootElement.GetProperty("Step").GetInt32(),
                loss = document.RootElement.GetProperty("Loss").GetSingle(),
                raw = document.RootElement.Clone()
            };
        }).OrderBy(x => x.step).ToArray();
        Write(arm + "/step-metrics.json", stepMetrics);
        var lossByStep = stepMetrics.ToDictionary(x => x.step, x => x.loss);

        // Number 1: the actually performed training steps.
        var actualSteps = training.DpoStepCount;
        Require(observedStepEntries == actualSteps,
            $"STEP_COUNT_DISAGREEMENT:{arm}:observed={observedStepEntries}:returned={actualSteps}");
        Require(stepMetrics.Length == actualSteps,
            $"METRIC_FILE_COUNT_DISAGREEMENT:{arm}:files={stepMetrics.Length}:steps={actualSteps}");
        Require(Math.Abs(training.LastLoss - stepMetrics[^1].loss) <= 1e-7f, "LAST_LOSS_DISAGREEMENT:" + arm);

        // The same product class of the monitor is executed again on the ACTUAL
        // losses at the same call points. The illustrative numbers of the passport are not
        // used. This gives the reason of the exit and the public counter of the monitor.
        var monitor = new DpoConvergenceMonitor(0.002f, windowSteps);
        var monitorCalls = new List<object>();
        var plateauDetected = false;
        for (var step = 1; step <= actualSteps; step++)
        {
            if (step % windowSteps != 0) continue;
            var loss = lossByStep[step];
            var verdict = monitor.ShouldStop(loss);
            monitorCalls.Add(new { step, loss, verdict, monitor_steps_taken_after_call = monitor.StepsTaken });
            if (verdict) { plateauDetected = true; break; }
        }

        // Number 2: the actual calls of the monitor. Number 3: its public counter.
        var monitorCallCount = monitorCalls.Count;
        var monitorStepsTaken = monitor.StepsTaken;
        var exitReason = plateauDetected ? "ПЛАТО_ОБНАРУЖЕНО" : "ПРЕДЕЛ_ШАГОВ";
        Require(actualSteps < maxSteps == (plateauDetected && actualSteps < maxSteps) || actualSteps == maxSteps,
            "EXIT_REASON_INCONSISTENT:" + arm);
        Require(actualSteps >= maxSteps || plateauDetected,
            $"EARLY_STOP_WITHOUT_PLATEAU:{arm}:steps={actualSteps}");
        Write(arm + "/convergence.json", new
        {
            declared_window = declaredWindow,
            window_read_by_native_reader = windowSteps,
            max_steps_read_by_native_reader = maxSteps,
            threshold = 0.002f,
            loss_sequence = stepMetrics.Select(x => new { x.step, x.loss }),
            monitor_calls = monitorCalls,
            exit_reason = exitReason,
            exit_reason_meaning = plateauDetected
                ? "монитор вернул «остановиться»: цикл прерван обнаружением плато"
                : "монитор ни разу не вернул «остановиться»: цикл закончился достижением предела шагов",
            three_step_numbers = new
            {
                actual_training_steps = actualSteps,
                actual_monitor_calls = monitorCallCount,
                monitor_open_counter_steps_taken = monitorStepsTaken
            },
            monitor_determination = "тот же продуктовый класс DPO.DpoConvergenceMonitor повторно исполнен на фактических потерях прогона в тех же точках вызова (шаги, кратные окну); отдельный счётчик внутри самого прогона к экземпляру монитора продукта не подключался",
            illustrative_sequence_substituted = false
        });

        // The optimizer step after training is saved and read back from the disk.
        var optimizerAfter = training.PostStepOptimizerState
            ?? throw new InvalidOperationException("NO_POST_STEP_OPTIMIZER_STATE:" + arm);
        File.WriteAllBytes(folder + "/optimizer-after.bin", optimizerAfter.ToBytes());
        var optimizerFromDisk = AdamWPortableState.FromBytes(File.ReadAllBytes(folder + "/optimizer-after.bin"));
        policy.SaveCheckpoint(folder + "/policy-after.weights.bin");
        Updates += optimizerFromDisk.Step;
        Write(arm + "/optimizer-after.json", new
        {
            step_returned_by_unit = optimizerAfter.Step,
            step_read_back_from_disk = optimizerFromDisk.Step,
            identity = training.PostStepOptimizerStateIdentity,
            settings = training.OptimizerSettings,
            entries = OptimizerEntries(optimizerFromDisk)
        });
        Write(arm + "/rng-after.json", new
        {
            returned_by_unit = training.PostStepRandomState,
            captured_from_policy = policy.CaptureRandomState(TopologySha, LoraSha, optimizerFromDisk.Step)
        });

        // The shift of the weights is recorded separately from the correctness of the answers.
        var afterState = State(policy);
        var adapterDelta = adapterValuesBefore.Select(before => new
        {
            before.Key,
            total_values = before.Values.Length,
            changed_values = before.Parameter.Value.Data.Zip(before.Values).Count(pair => pair.First != pair.Second),
            l2_delta = Math.Sqrt(before.Parameter.Value.Data.Zip(before.Values).Sum(pair => Math.Pow(pair.First - pair.Second, 2)))
        }).ToArray();
        var referenceAfter = HashParameters(reference.Parameters());
        Write(arm + "/state-after.json", new
        {
            start = startState,
            after = afterState,
            trainable_changed = startState.Trainable != afterState.Trainable,
            frozen_unchanged = startState.Frozen == afterState.Frozen,
            reference_unchanged = referenceBefore == referenceAfter,
            adapter_delta = adapterDelta,
            adapter_changed_values_total = adapterDelta.Sum(x => x.changed_values),
            note = "сдвиг весов сам по себе обучением не является: штатный распад веса 0,01 стягивает адаптеры к нулю даже без убывания потери"
        });
        Require(startState.Frozen == afterState.Frozen, "FROZEN_BASE_CHANGED:" + arm);
        Require(referenceBefore == referenceAfter, "REFERENCE_MUTATED:" + arm);

        // Four readings after training on the same panel and by the same meter.
        var after = Panels.Select(panel => Read(policy, tokenizer, panel)).ToArray();
        Write(arm + "/after.json", after);

        process.Refresh();
        Arms.Add(new
        {
            arm,
            window = windowSteps,
            max_steps = maxSteps,
            exit_reason = exitReason,
            actual_training_steps = actualSteps,
            actual_monitor_calls = monitorCallCount,
            monitor_open_counter_steps_taken = monitorStepsTaken,
            loss_sequence = stepMetrics.Select(x => x.loss).ToArray(),
            last_loss = training.LastLoss,
            last_accuracy = training.LastAccuracy,
            optimizer_step_after_from_disk = optimizerFromDisk.Step,
            trainable_weights_moved = startState.Trainable != afterState.Trainable,
            adapter_changed_values_total = adapterDelta.Sum(x => x.changed_values),
            adapter_l2_delta_total = Math.Sqrt(adapterDelta.Sum(x => x.l2_delta * x.l2_delta)),
            adapter_delta = adapterDelta,
            correct_before = before.Count(x => x.Correct),
            correct_after = after.Count(x => x.Correct),
            retention_T1_before = before.Single(x => x.Id == "T1").Correct,
            retention_T1_after = after.Single(x => x.Id == "T1").Correct,
            retention_T2_before = before.Single(x => x.Id == "T2").Correct,
            retention_T2_after = after.Single(x => x.Id == "T2").Correct,
            exam_before = before.Where(x => x.Id.StartsWith('E')).Count(x => x.Correct),
            exam_after = after.Where(x => x.Id.StartsWith('E')).Count(x => x.Correct),
            before_rows = before,
            after_rows = after,
            training_time_ms = training.TrainingTimeMs,
            elapsed_seconds = watch.Elapsed.TotalSeconds,
            cpu_seconds = (process.TotalProcessorTime - cpu).TotalSeconds,
            allocated_bytes = GC.GetTotalAllocatedBytes(true) - allocation,
            peak_working_set_bytes = process.PeakWorkingSet64,
            ingredient_ids = training.IngredientIds,
            training_forward_backward_measured = false,
            training_forward_backward_note = "фактические прямые и обратные проходы внутри обучающей единицы отдельным счётчиком не измерены: единица не принимает измеритель вызовов; назначенный предел контролируется числом шагов и обновлений"
        });
        Write("arms.json", Arms);
        Console.WriteLine($"P7801 {arm}: шагов={actualSteps}; вызовов монитора={monitorCallCount}; счётчик монитора={monitorStepsTaken}; выход={exitReason}");
    }

    // It compares the common start and the increments of the two arms.
    static void Compare()
    {
        var a = Result + "/A";
        var b = Result + "/B";
        Write("comparison.json", new
        {
            shared_start_identical = Sha(File.ReadAllBytes(a + "/start-state.json")) == Sha(File.ReadAllBytes(b + "/start-state.json")),
            policy_after_identical = Sha(File.ReadAllBytes(a + "/policy-after.weights.bin")) == Sha(File.ReadAllBytes(b + "/policy-after.weights.bin")),
            optimizer_after_identical = Sha(File.ReadAllBytes(a + "/optimizer-after.bin")) == Sha(File.ReadAllBytes(b + "/optimizer-after.bin")),
            policy_after_sha = new
            {
                A = Sha(File.ReadAllBytes(a + "/policy-after.weights.bin")),
                B = Sha(File.ReadAllBytes(b + "/policy-after.weights.bin"))
            },
            single_factor = "только dpo.convergence_window_steps",
            note = "совпадение конечных состояний означает, что окно не изменило число оплаченных шагов на этом материале; это наблюдение, а не доказательство отсутствия плато в других условиях"
        });
    }

    // One generation and one separate conditional forward pass on the same row.
    static Readout Read(LlmModel model, BpeTokenizer tokenizer, Panel panel)
    {
        // The end marker of the answer is passed as verifiably absent: with a byte
        // vocabulary the property of the marker would return the byte 255, so it is not read,
        // and an explicit null is passed into the generator.
        var receipt = new TextGenerator(model, tokenizer).GenerateDetailed(
            panel.Prompt, 1, 0f, 0, 1f, GenerationSeed, null, CancellationToken.None);
        Generations++;

        // A separate conditional forward pass: the logarithms of the probabilities of the signs.
        var ids = tokenizer.Encode(panel.Prompt).ToArray();
        var tensor = new Tensor(ids.Select(id => (float)id).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(tensor);
        ScoringForwards++;
        var vocab = logits.Shape.Dimensions[2];
        var last = (ids.Length - 1) * vocab;
        var row = new float[vocab];
        Array.Copy(logits.Data, last, row, 0, vocab);
        var max = row.Max();
        var normalizer = max + Math.Log(row.Sum(value => Math.Exp(value - max)));
        ReadoutForwardCalls++;
        return new(panel.Id, panel.Role, panel.Prompt, panel.Gold, receipt.Text, receipt.Text == panel.Gold,
            row[PlusTokenId] - normalizer, row[MinusTokenId] - normalizer,
            receipt.StopReason, receipt.GeneratedTokenCount, receipt.PromptTokenCount, ids);
    }

    static object PairJson(ContinuousLearning.DpoPair pair) => new
    {
        pair.Prompt, pair.Chosen, pair.Rejected, pair.Domain, pair.CapturedAt,
        chosen_author = pair.ChosenAuthorship?.AuthorKind,
        rejected_author = pair.RejectedAuthorship?.AuthorKind,
        prompt_sha256 = ShaText(pair.Prompt), chosen_sha256 = ShaText(pair.Chosen), rejected_sha256 = ShaText(pair.Rejected),
        prompt_utf8 = Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Prompt)),
        chosen_utf8 = Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Chosen)),
        rejected_utf8 = Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Rejected)),
        pair.TeacherProvenance
    };

    static object OptimizerEntries(AdamWPortableState state) => state.Entries.Select(entry => new
    {
        entry.Key, entry.Dimensions,
        first_nonzero = entry.FirstMoment.Count(value => value != 0),
        second_nonzero = entry.SecondMoment.Count(value => value != 0),
        first_l2 = Math.Sqrt(entry.FirstMoment.Sum(value => (double)value * value)),
        second_l2 = Math.Sqrt(entry.SecondMoment.Sum(value => (double)value * value))
    });

    static StateSignature State(LlmModel model) => new(
        HashParameters(model.Parameters().Where(x => x.Value.RequiresGrad)),
        HashParameters(model.Parameters().Where(x => !x.Value.RequiresGrad)),
        ShaText(JsonSerializer.Serialize(model.CaptureRandomState(TopologySha, LoraSha, 0))));

    static string HashParameters(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        foreach (var parameter in parameters)
        {
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }
        writer.Flush();
        return Sha(stream.ToArray());
    }

    static object Counts() => new
    {
        generations = Generations,
        scoring_forwards = ScoringForwards,
        readout_generation_calls = ReadoutForwardCalls,
        updates = Updates,
        arms_completed = Arms.Count,
        external_teacher_calls = 0,
        training_forward = "не измерено",
        training_backward = "не измерено"
    };

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static string Sha(byte[] value) => Convert.ToHexString(SHA256.HashData(value)).ToLowerInvariant();
    static string ShaText(string value) => Sha(Encoding.UTF8.GetBytes(value));

    static void Write(string name, object value)
    {
        var path = Result + "/" + name;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var text = JsonSerializer.Serialize(value, Json) + "\n";
        File.WriteAllText(path, text, new UTF8Encoding(false));
        // A written file must be non-empty and parsable: an empty object is a defect.
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        if (document.RootElement.ValueKind == JsonValueKind.Object &&
            !document.RootElement.EnumerateObject().Any())
        {
            throw new InvalidOperationException("EMPTY_JSON_WRITTEN:" + name);
        }
    }

    sealed record Panel(string Id, string Prompt, string Gold, string Role);
    sealed record Lesson(string Id, string Prompt, string Chosen, string Rejected);
    sealed record StateSignature(string Trainable, string Frozen, string Rng);
    sealed record Readout(string Id, string Role, string Prompt, string Gold, string Text, bool Correct,
        double LogPlus, double LogMinus, string StopReason, int GeneratedTokens, int PromptTokens, int[] PromptTokenIds);
}
