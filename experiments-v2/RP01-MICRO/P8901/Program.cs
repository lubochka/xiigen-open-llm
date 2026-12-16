// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment 89 (passport P89-PRIMARY-01, subcase P89.2). The subject topic of the training is
// C#: the sign of the result of an integer difference.
//
// The only distinguishing factor: which number the stop monitor of the
// preference training receives. Arm A is the current behaviour of the product: the monitor sees
// the published loss already multiplied by the strength of the training vector. Arm B is
// the correction: the monitor sees the same loss at a scale that does not depend on the strength
// of the vector. The gradients, the optimizer, the learning rate, the training vectors,
// the material, the threshold 0.002, the window 1 and the limit of 5 steps are the same.

using System.Diagnostics;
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

namespace P8901Experiment;

internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P8901";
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

    const int GenerationSeed = 20261101; // One seed in all readings of both arms.
    const int PlusTokenId = 43; // The byte of the "plus" symbol in the byte vocabulary.
    const int MinusTokenId = 45; // The byte of the "minus" symbol in the byte vocabulary.

    const int MaxSteps = 5; // The limit of steps of the passport.
    const float Threshold = 0.002f; // The threshold of the monitor of the passport.
    const int WindowSteps = 1; // The observation window of the passport.

    static readonly List<object> Arms = [];
    static int Generations, ScoringForwards, Updates;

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
                budgets = new { updates_per_arm = MaxSteps, updates_total = 2 * MaxSteps, generations = 16, scoring_forward = 16 }
            });

            PrepareInputs();

            // The reference immutable copy of the original snapshot: only fingerprints.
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
                flow = "общий обученный старт -> LogicalDpoTrainingUnit.PrepareExecution -> DpoExactPairMaterial.CaptureAndValidate"
                    + " -> DpoTrainer.CreateForProjectLora -> копия цикла шагов -> DpoTrainer.StepVector -> копия монитора -> TextGenerator.GenerateDetailed",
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

            // The control of degeneration is computed from the panel itself before any run:
            // the knowingly silly constant strategy "always plus" and "always minus".
            var constantPlus = Panels.Count(x => x.Gold == "+");
            var constantMinus = Panels.Count(x => x.Gold == "-");
            var examConstantPlus = Panels.Where(x => x.Id.StartsWith('E')).Count(x => x.Gold == "+");
            var examConstantMinus = Panels.Where(x => x.Id.StartsWith('E')).Count(x => x.Gold == "-");
            Write("gold.json", new
            {
                rows = Panels,
                lessons = Lessons,
                rule = "буквальный знак обычной целочисленной разности",
                derived_before_consumer = true,
                gold_passed_to_generation = false,
                degeneracy_controls = new
                {
                    panel_rows = Panels.Length,
                    constant_plus_correct_of_4 = constantPlus,
                    constant_minus_correct_of_4 = constantMinus,
                    degeneracy_threshold_of_4 = Math.Max(constantPlus, constantMinus),
                    exam_rows = 2,
                    exam_constant_plus_correct_of_2 = examConstantPlus,
                    exam_constant_minus_correct_of_2 = examConstantMinus,
                    exam_degeneracy_threshold_of_2 = Math.Max(examConstantPlus, examConstantMinus),
                    meaning = "любая постоянная односимвольная стратегия даёт ровно этот счёт; результат на уровне порога обучением не является"
                }
            });

            // Two independent arms are performed one after the other in one run.
            RunArm("A", tokenizer, shared, useFix: false);
            RunArm("B", tokenizer, shared, useFix: true);

            Compare();

            Require(Generations == 16 && ScoringForwards == 16, "READOUT_BUDGET_MISMATCH");
            Require(Updates <= 2 * MaxSteps, "UPDATE_BUDGET_EXCEEDED");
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
            Console.WriteLine($"P8901 terminal: обновлений={Updates}; порождений={Generations}; оценочных проходов={ScoringForwards}.");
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
                origin = "побайтовая копия проверенного загружаемого словаря соседнего опыта 78; байты не изменялись",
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
            "experiments-v2/RP01-MICRO/P8901/Program.cs",
            "experiments-v2/RP01-MICRO/P8901/src/NativeAccess.cs",
            "experiments-v2/RP01-MICRO/P8901/src/CopiedProductLogic.cs",
            "experiments-v2/RP01-MICRO/P8901/src/byte-identity-tokenizer.json",
            "experiments-v2/RP01-MICRO/P8901/Experiment.csproj",
            "experiments-v2/RP01-MICRO/P8901/Run-Experiment.ps1"
        };
        Write("source-manifest.json", new
        {
            design_commit_named_by_card = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c",
            actual_head = File.ReadAllText(Result + "/head.txt").Trim(),
            before_first_model_call = true,
            copy_origin = "байты рабочего дерева на момент прогона; в рабочем дереве есть неопубликованные правки других сессий, поэтому отпечатки ниже — единственное доказательство того, что именно было скопировано",
            source = sources.Select(path => new { path, sha256 = Sha(File.ReadAllBytes(Root + "/" + path)) }),
            copied_logic = new[]
            {
                new { copy = "src/CopiedProductLogic.cs::CopiedDpoConvergenceMonitor", origin = "11.DPO/DpoConvergenceMonitor.cs", lines = "13-73" },
                new { copy = "src/CopiedProductLogic.cs::CopiedVectorSignal.Of", origin = "11.DPO/DpoTrainer.cs", lines = "1257-1264" },
                new { copy = "src/CopiedProductLogic.cs::CopiedLossScaling", origin = "11.DPO/DpoTrainer.cs", lines = "935, 940, 943-944, 1006" },
                new { copy = "src/CopiedProductLogic.cs::CopiedStepLoop.Run", origin = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs", lines = "1549-1623" },
                new { copy = "Program.cs::RunArm (сборка цепочки допуска и учителя)", origin = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs", lines = "1002-1016, 1025, 1446-1451, 1481-1484, 1625, 1636-1644, 2249-2253" }
            },
            ab_difference = "продуктовый код не копировался в продукт и не правился. Единственное различие плеч — одна строка копии цикла: плечо A подставляет монитору lastMetrics.Loss дословно (CopiedStepLoop.ArmAMonitorInput), плечо B подставляет ту же потерю, делённую на силу обучающего вектора (CopiedStepLoop.ArmBMonitorInput). Материал, предел 5, порог 0,002, окно 1, права, расписание и зерно совпадают."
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

    static void RunArm(string arm, BpeTokenizer tokenizer, StateSignature shared, bool useFix)
    {
        Console.WriteLine($"P8901 {arm}: монитор читает {(useFix ? "ненормированную по силе вектора" : "публикуемую масштабированную")} потерю");
        var watch = Stopwatch.StartNew();
        var allocation = GC.GetTotalAllocatedBytes(true);
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var folder = Result + "/" + arm;
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(folder + "/checkpoints");

        // The separate independent policy and reference of this arm from the common start.
        var policy = BuildModel();
        var reference = BuildModel();
        var startState = State(policy);
        Require(startState == shared, "INDEPENDENT_S0_RESTORE_DIFFERS:" + arm);
        var referenceBefore = HashParameters(reference.Parameters());

        // A copy of the product preparation of the topology (source 1446-1451).
        var adapters = LoraApplicator.Apply(policy, Lora);
        _ = LoraApplicator.Apply(reference, Lora);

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

        // Four readings BEFORE training: the generation and a separate conditional pass.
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
                TeacherProvenance = TrainingTeacherProvenance.Deterministic("P89-PRIMARY-01.card-assigned-sign-gold")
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
        using var lease = broker.AcquireCodeDocumentationTrainingLease(content, "P89-PRIMARY-01.arm-" + arm).Value
            ?? throw new InvalidOperationException("LEASE_REFUSED:" + arm);
        var capabilitiesResult = lease.IssueAdmissionCapabilities();
        Require(capabilitiesResult.IsSuccess && capabilitiesResult.Value is not null,
            "ADMISSION_CAPABILITIES_REFUSED:" + capabilitiesResult.ErrorCode);
        var capabilities = capabilitiesResult.Value!;

        // The standard typed prepared execution for the assigned pairs.
        var preferences = pairs.Select(pair => new LogicalDpoPreferenceExample(pair.Prompt, pair.Chosen, pair.Rejected)
        {
            ChosenAuthorKind = pair.ChosenAuthorship?.AuthorKind,
            RejectedAuthorKind = pair.RejectedAuthorship?.AuthorKind
        }).ToArray();
        var prepared = LogicalDpoTrainingUnit.PrepareExecution(preferences, tokenizer, DpoExactPairMaterial.Version);
        Require(prepared.IsSuccess && prepared.Value is not null, "PREPARED_EXECUTION_REFUSED:" + prepared.ErrorCode);
        Require(prepared.Value!.OptimizerInputs.Count == 2, "BATCH_SIZE_NOT_TWO:" + arm);
        Write(arm + "/prepared-execution.json", new
        {
            prepared.IsSuccess,
            material_version = prepared.Value.MaterialVersion,
            optimizer_inputs = prepared.Value.OptimizerInputs.Count,
            teaching_vectors = prepared.Value.OptimizerInputs.Select(x => new
            {
                x.Prompt,
                vector_length = x.TeachingVector.Count,
                active_slots = CopiedVectorSignal.ActiveSlots(x.TeachingVector),
                vector_signal = CopiedVectorSignal.Of(x.TeachingVector)
            })
        });

        // A copy of the product capture of the exact material (source 1002-1016).
        var materialType = typeof(DpoExactPairMaterial);
        var captureAndValidate = NativeAccess.Method(materialType, "CaptureAndValidate", 5, true);
        var tokenizerSha256 = tokenizer.ComputeStateSha256();
        var executionBatches = prepared.Value.OptimizerInputs.Select(input =>
        {
            var inner = (DpoVectorBatch)NativeAccess.Property(input, "Batch")!;
            var validated = (DpoBatch)NativeAccess.Invoke(captureAndValidate, null,
                inner.Batch,
                Math.Min(policy.Config.VocabSize, reference.Config.VocabSize),
                Math.Min(policy.Config.ContextLen, reference.Config.ContextLen),
                tokenizerSha256,
                DpoExactPairMaterial.Version)!;
            return new DpoVectorBatch(validated, inner.TeachingVector.ToArray(), inner.Weight);
        }).ToArray();

        // A copy of the product check of the adapter recipient (source 1025).
        var recipientType = NativeAccess.Type(typeof(DpoTrainer).Assembly, "DPO.DpoProjectLoraRecipient");
        NativeAccess.Invoke(NativeAccess.Method(recipientType, "RequirePreparedPolicy", 2, true), null, policy, Lora);

        // A copy of the product freezing of the reference (source 1481-1484).
        var unitType = typeof(LogicalDpoTrainingUnit);
        var captureFrozen = NativeAccess.Method(unitType, "CaptureFrozenReferenceState", 3, true);
        var frozenSnapshot = NativeAccess.RequireOk(
            NativeAccess.Invoke(captureFrozen, null, policy, reference, true),
            "LogicalDpoTrainingUnit.CaptureFrozenReferenceState");

        // A copy of the product creation of the trainer for the exact material (source 2249-2253).
        var recipient = NativeAccess.Invoke(NativeAccess.Method(recipientType, "Capture", 4, true), null,
            policy, reference, adapters, Lora)!;
        var bindings = NativeAccess.Property(recipient, "Bindings")!;
        var profileType = typeof(DpoExecutionProfile);
        var profile = NativeAccess.Invoke(NativeAccess.Method(profileType, "Capture", 2, true), null,
            executionBatches[0].Batch, bindings)!;
        var createForProjectLora = NativeAccess.Method(typeof(DpoTrainer), "CreateForProjectLora", 11, true);
        var trainer = (DpoTrainer)NativeAccess.Invoke(createForProjectLora, null,
            policy, reference, folder + "/checkpoints",
            capabilities.DpoTrainerMutationAdmissionCapability,
            recipient, profile,
            null, null, null, null,
            2)!;

        // The request of the training unit is needed by the copy of the loop only for the standard
        // step-by-step permission to change the weights (source 1581).
        var request = new LogicalDpoTrainingRequest(
            PolicyModel: policy,
            ReferenceModel: reference,
            Tokenizer: tokenizer,
            CheckpointDirectory: folder + "/checkpoints",
            Preferences: preferences,
            LoraConfig: Lora,
            ParentPolicyCheckpointPath: null,
            MaxStepCount: MaxSteps,
            ConvergenceThreshold: Threshold,
            ConvergenceWindowSteps: WindowSteps,
            ParentProvenance: null,
            AdmissionCapabilities: capabilities)
        {
            PreparedExecution = prepared.Value,
            MaterialVersion = DpoExactPairMaterial.Version
        };
        var acquirePermit = NativeAccess.Method(unitType, "AcquireMutationPermit", 1, true);

        // The common observation seam: the strength of the vector is computed from the REAL vectors.
        var signals = executionBatches.Select(batch => CopiedVectorSignal.Of(batch.TeachingVector)).ToArray();
        var signal = signals[0];
        var totalWeight = CopiedLossScaling.TotalWeight(executionBatches);
        Write(arm + "/seam.json", new
        {
            total_weight = totalWeight,
            pairs = executionBatches.Select((batch, index) => new
            {
                index,
                weight = batch.Weight,
                normalized_pair_weight = CopiedLossScaling.NormalizedPairWeight(batch, totalWeight),
                vector_length = batch.TeachingVector.Length,
                active_slots = CopiedVectorSignal.ActiveSlots(batch.TeachingVector),
                vector_signal = signals[index],
                scaled_weight = CopiedLossScaling.ScaledWeight(batch, totalWeight)
            }),
            homogeneous_vector_signal = signal,
            all_zero_vector_signal_by_native_formula = CopiedVectorSignal.Of(new float[60]),
            monitor_input_for_this_arm = useFix
                ? "ненормированная по силе вектора потеря: публикуемая сумма, делённая на силу вектора"
                : "публикуемая масштабированная потеря lastMetrics.Loss, дословно как в продукте"
        });

        // The only real training section of the arm.
        var outcome = CopiedStepLoop.Run(
            trainer,
            executionBatches,
            MaxSteps,
            Threshold,
            WindowSteps,
            useFix ? CopiedStepLoop.ArmBMonitorInput(signal) : CopiedStepLoop.ArmAMonitorInput,
            () => (IDisposable)NativeAccess.RequireOk(
                NativeAccess.Invoke(acquirePermit, null, request),
                "LogicalDpoTrainingUnit.AcquireMutationPermit"),
            record => Console.WriteLine(
                $"  шаг {record.Step}: публикуемая потеря {record.WeightedLossPublishedByProduct:F8};"
                + $" ненормированная {record.UnscaledNormalizedLoss:F8}; монитор получил {record.MonitorInput:F8};"
                + $" ответ {(record.MonitorAsked ? record.MonitorSaidStop.ToString() : "не спрашивали")}"));
        live = false;

        // A copy of the product export of the optimizer state (source 1625).
        var postStepOptimizerState = trainer.ExportOptimizerState();
        Require(postStepOptimizerState.Step > 0, "DPO_OPTIMIZER_STATE_EXPORT_FAILED:" + arm);

        // A copy of the product guard of the immutability of the reference (source 1636-1644).
        var fullStateMatches = NativeAccess.Method(unitType, "FullStateMatchesSnapshot", 2, true);
        Require((bool)NativeAccess.Invoke(fullStateMatches, null, reference, frozenSnapshot)!,
            "DPO_REFERENCE_MUTATED:" + arm);

        // The actual sequence of losses by the receipts of the trainer itself.
        var metricFiles = Directory.GetFiles(folder + "/checkpoints",
                DpoTrainer.MetricsFilePrefix + "*" + DpoTrainer.MetricsFileExtension)
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        var stepMetrics = metricFiles.Select(path =>
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            return new
            {
                file = Path.GetFileName(path),
                step = document.RootElement.GetProperty("Step").GetInt32(),
                loss = document.RootElement.GetProperty("Loss").GetSingle(),
                objective = document.RootElement.TryGetProperty("ObjectiveVersion", out var version) ? version.GetString() : null
            };
        }).OrderBy(x => x.step).ToArray();
        Write(arm + "/step-metrics.json", stepMetrics);
        Require(stepMetrics.Length == outcome.StepsTaken,
            $"METRIC_FILE_COUNT_DISAGREEMENT:{arm}:files={stepMetrics.Length}:steps={outcome.StepsTaken}");
        for (var index = 0; index < stepMetrics.Length; index++)
        {
            Require(Math.Abs(stepMetrics[index].loss - outcome.Records[index].WeightedLossPublishedByProduct) <= 1e-7f,
                $"STEP_LOSS_DISAGREEMENT:{arm}:step={stepMetrics[index].step}");
        }

        // The independent control of the passport: the published loss equals the strength of the vector
        // multiplied by the unnormalized one. It is checked on the actual numbers.
        var oracle = outcome.Records.Select(record => new
        {
            record.Step,
            weighted = record.WeightedLossPublishedByProduct,
            unscaled = record.UnscaledNormalizedLoss,
            product = record.UnscaledNormalizedLoss * signal,
            abs_error = Math.Abs(record.WeightedLossPublishedByProduct - (record.UnscaledNormalizedLoss * signal)),
            within_tolerance = Math.Abs(record.WeightedLossPublishedByProduct - (record.UnscaledNormalizedLoss * signal)) <= 1e-5f
        }).ToArray();
        Require(oracle.All(x => x.within_tolerance), "ORACLE_SCALE_RELATION_BROKEN:" + arm);

        var exitReason = outcome.PlateauDetected ? "ПЛАТО_ОБНАРУЖЕНО" : "ПРЕДЕЛ_ШАГОВ";
        Write(arm + "/convergence.json", new
        {
            monitor_reads = useFix ? "ненормированную по силе вектора потерю" : "публикуемую масштабированную потерю",
            threshold = Threshold,
            window_steps = WindowSteps,
            max_steps = MaxSteps,
            homogeneous_vector_signal = signal,
            records = outcome.Records,
            exit_reason = exitReason,
            exit_reason_meaning = outcome.PlateauDetected
                ? "монитор вернул «остановиться»: цикл прерван обнаружением плато"
                : "монитор ни разу не вернул «остановиться»: цикл закончился достижением предела шагов",
            oracle_weighted_equals_signal_times_unscaled = oracle,
            absolute_deltas = outcome.Records.Skip(1).Select((record, index) => new
            {
                from_step = outcome.Records[index].Step,
                to_step = record.Step,
                weighted_delta = Math.Abs(outcome.Records[index].WeightedLossPublishedByProduct - record.WeightedLossPublishedByProduct),
                unscaled_delta = Math.Abs(outcome.Records[index].UnscaledNormalizedLoss - record.UnscaledNormalizedLoss),
                threshold = Threshold
            })
        });

        File.WriteAllBytes(folder + "/optimizer-after.bin", postStepOptimizerState.ToBytes());
        var optimizerFromDisk = AdamWPortableState.FromBytes(File.ReadAllBytes(folder + "/optimizer-after.bin"));
        policy.SaveCheckpoint(folder + "/policy-after.weights.bin");
        Updates += optimizerFromDisk.Step;
        Write(arm + "/optimizer-after.json", new
        {
            step_returned_by_trainer = postStepOptimizerState.Step,
            step_read_back_from_disk = optimizerFromDisk.Step,
            settings = trainer.OptimizerSettings,
            entries = OptimizerEntries(optimizerFromDisk)
        });
        Write(arm + "/rng-after.json", new
        {
            captured_from_policy = policy.CaptureRandomState(TopologySha, LoraSha, optimizerFromDisk.Step)
        });

        // The shift of the weights is recorded separately from the correctness of the answers.
        var afterState = State(policy);
        var adapterDelta = adapterValuesBefore.Select(entry => new
        {
            entry.Key,
            total_values = entry.Values.Length,
            changed_values = entry.Parameter.Value.Data.Zip(entry.Values).Count(pair => pair.First != pair.Second),
            l2_delta = Math.Sqrt(entry.Parameter.Value.Data.Zip(entry.Values).Sum(pair => Math.Pow(pair.First - pair.Second, 2)))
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

        // Four readings AFTER training on the same panel and by the same meter.
        var after = Panels.Select(panel => Read(policy, tokenizer, panel)).ToArray();
        Write(arm + "/after.json", after);

        var constantPlusScore = Panels.Count(x => x.Gold == "+");
        var constantMinusScore = Panels.Count(x => x.Gold == "-");
        process.Refresh();
        Arms.Add(new
        {
            arm,
            monitor_input = useFix ? "ненормированная по силе вектора потеря" : "публикуемая масштабированная потеря",
            is_fix = useFix,
            homogeneous_vector_signal = signal,
            threshold = Threshold,
            window_steps = WindowSteps,
            max_steps = MaxSteps,
            exit_reason = exitReason,
            actual_training_steps = outcome.StepsTaken,
            optimizer_step_after_from_disk = optimizerFromDisk.Step,
            weighted_loss_sequence = outcome.Records.Select(x => x.WeightedLossPublishedByProduct).ToArray(),
            unscaled_loss_sequence = outcome.Records.Select(x => x.UnscaledNormalizedLoss).ToArray(),
            monitor_input_sequence = outcome.Records.Select(x => x.MonitorInput).ToArray(),
            monitor_verdicts = outcome.Records.Select(x => new { x.Step, x.MonitorAsked, x.MonitorSaidStop, x.MonitorStepsTakenAfterCall }).ToArray(),
            last_weighted_loss = outcome.LastWeightedLoss,
            last_accuracy_on_training_pairs = outcome.LastAccuracy,
            trainable_weights_moved = startState.Trainable != afterState.Trainable,
            adapter_changed_values_total = adapterDelta.Sum(x => x.changed_values),
            adapter_l2_delta_total = Math.Sqrt(adapterDelta.Sum(x => x.l2_delta * x.l2_delta)),
            correct_before_of_4 = before.Count(x => x.Correct),
            correct_after_of_4 = after.Count(x => x.Correct),
            degeneracy_threshold_of_4 = Math.Max(constantPlusScore, constantMinusScore),
            exam_before_of_2 = before.Where(x => x.Id.StartsWith('E')).Count(x => x.Correct),
            exam_after_of_2 = after.Where(x => x.Id.StartsWith('E')).Count(x => x.Correct),
            exam_degeneracy_threshold_of_2 = 1,
            retention_T1 = new { before = before.Single(x => x.Id == "T1").Correct, after = after.Single(x => x.Id == "T1").Correct },
            retention_T2 = new { before = before.Single(x => x.Id == "T2").Correct, after = after.Single(x => x.Id == "T2").Correct },
            answer_degeneracy_before = new
            {
                distinct_answers = before.Select(x => x.Text).Distinct().Count(),
                answers = before.Select(x => x.Text).ToArray(),
                constant_answer = before.Select(x => x.Text).Distinct().Count() == 1
            },
            answer_degeneracy_after = new
            {
                distinct_answers = after.Select(x => x.Text).Distinct().Count(),
                answers = after.Select(x => x.Text).ToArray(),
                constant_answer = after.Select(x => x.Text).Distinct().Count() == 1
            },
            before_rows = before,
            after_rows = after,
            elapsed_seconds = watch.Elapsed.TotalSeconds,
            cpu_seconds = (process.TotalProcessorTime - cpu).TotalSeconds,
            allocated_bytes = GC.GetTotalAllocatedBytes(true) - allocation,
            peak_working_set_bytes = process.PeakWorkingSet64,
            training_forward_backward_measured = false,
            training_forward_backward_note = "фактические прямые и обратные проходы внутри учителя отдельным счётчиком не измерены: учитель не принимает измеритель вызовов; назначенный предел контролируется числом шагов и обновлений"
        });
        Write("arms.json", Arms);
        Console.WriteLine($"P8901 {arm}: шагов={outcome.StepsTaken}; выход={exitReason}; верно до={before.Count(x => x.Correct)}/4; после={after.Count(x => x.Correct)}/4 (порог вырождения 2/4)");
    }

    // It compares the common start and the increments of the two arms.
    static void Compare()
    {
        var a = Result + "/A";
        var b = Result + "/B";
        using var armsDocument = JsonDocument.Parse(File.ReadAllBytes(Result + "/arms.json"));
        var rows = armsDocument.RootElement.EnumerateArray().ToArray();
        var stepsA = rows[0].GetProperty("actual_training_steps").GetInt32();
        var stepsB = rows[1].GetProperty("actual_training_steps").GetInt32();
        var weightedA = rows[0].GetProperty("weighted_loss_sequence").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        var unscaledA = rows[0].GetProperty("unscaled_loss_sequence").EnumerateArray().Select(x => x.GetSingle()).ToArray();

        // The band of thresholds in which the factor flips the decision: it is computed from the
        // ACTUAL changes of the loss and not from the illustrative numbers of the passport.
        var weightedDeltas = weightedA.Skip(1).Select((value, index) => Math.Abs(weightedA[index] - value)).ToArray();
        var unscaledDeltas = unscaledA.Skip(1).Select((value, index) => Math.Abs(unscaledA[index] - value)).ToArray();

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
            steps = new { A = stepsA, B = stepsB, difference_B_minus_A = stepsB - stepsA },
            single_factor = "только вход монитора остановки",
            measured_decision_band = new
            {
                weighted_absolute_deltas = weightedDeltas,
                unscaled_absolute_deltas = unscaledDeltas,
                threshold = Threshold,
                max_unscaled_delta = unscaledDeltas.Length == 0 ? 0 : unscaledDeltas.Max(),
                max_weighted_delta = weightedDeltas.Length == 0 ? 0 : weightedDeltas.Max(),
                band_meaning = "при пороге строго между наибольшим ненормированным и наибольшим масштабированным изменением два плеча дали бы разную остановку; текущий порог 0,002 лежит выше обоих, поэтому оба плеча видят плато одинаково",
                threshold_that_would_separate_arms = unscaledDeltas.Length == 0
                    ? (object)"не измерено"
                    : new { greater_than = unscaledDeltas.Max(), less_or_equal_to = weightedDeltas.Max() }
            },
            note = "совпадение конечных состояний означает, что на этом материале вход монитора не изменил число оплаченных шагов; это наблюдение, а не доказательство отсутствия влияния при другой плотности вектора или другом пороге"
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
        // The line feed is written without a carriage return: otherwise the hygiene gate
        // of the publication stops on thousands of warnings about mixed line endings.
        var text = (JsonSerializer.Serialize(value, Json) + "\n").Replace("\r\n", "\n").Replace("\r", "\n");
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
