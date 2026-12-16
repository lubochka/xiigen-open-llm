// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent regression coverage of the healthy native embedding layer
// (the fifth, last row of repair plan 88 from the folder docs/plans/
// replanning-possible-diffs/fixes-based-on-experiments, section "Training
// regression of the healthy native Embedding").
//
// What is checked here, in human terms. The model reads text byte by byte: each
// byte is first turned into a vector from the embedding table. The question that
// this coverage answers is simple: when the model is trained, does the training
// signal reach back to this table itself, and does it change its numbers? Formerly the answer
// "it does" was confirmed only by a one-off experiment written to a file; not a single
// line of the project's code rechecked it any more. Now it is rechecked.
//
// How this is proved. One shared preparation repeats the original programme
// of the eleventh experiment from a trained start: two equal-dose arms receive
// one and the same four lessons in the order "first, second, first, second", and
// there is exactly one trainable recipient in both arms, the embedding table.
//   Arm A is a declared non-trainable view of the very same number storage:
//             the embedding layer sees the table as non-trainable, so its output
//             is created without a link to the parent table, and the gradient's road
//             to it is cut. The table itself, however, remains a recipient
//             of the optimizer.
//   Arm B is the current native backward pass, where the link exists and the contributions
//             of repeating bytes are added into one row of the table.
// A deliberately zero change in arm A while arm B really is training
// is a valid control, not a failure: it shows that the non-zero result
// of arm B came precisely from the link being checked, not from something else.
//
// This is coverage of code that already works, NOT a transfer of a new algorithm into the product.
// The native `00.TensorCore/Layers/Embedding.cs` is neither changed nor copied here:
// the forward and backward passes of the layer that are called are the real product ones. The ablation
// of arm A uses an already existing fork in the product itself and lives in
// the files of the experiment host, which are linked in here, not rewritten.
//
// Where the expected numbers come from. From the already saved evidence
// of the eleventh experiment (experiments-v2/RP01-MICRO/P1101/results/attempt-0001:
// status.json, arms.json, metrics.json) and from independent references: the right sign
// is computed from the prompt itself by ordinary integer subtraction, the expected
// gradient of the table is added up by an independent oracle by its own rule, and
// the finite difference is computed by brute force with two extra forward passes. The numbers
// of the new code do not become expectations.
//
// What this coverage does NOT prove. What is checked is one model profile, one set
// of two lessons and two exams, one trained start and nine finite difference
// coordinates fixed in advance. This is not a law about all coordinates,
// not a check of a multi-token answer mask, not a check of other subject
// domains and not a claim about a gain in accuracy: two right answers out of four
// are also given by the trivial constant answer "plus". A cold restoration
// of the saved state is a separate future check with its own budget; it is not hidden
// in these fifty-nine model calls.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Inference;
using LoRA;
using P1101Experiment;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TrainingLoop.Schedulers;
using TransformerModel;
using TransformerModel.Config;

/// <summary>One reading of the panel: what was asked, what was answered and how confidently.</summary>
/// <param name="Arm">The name of the arm: the assigned ablation or the native backward pass.</param>
/// <param name="Phase">When it was read: before training or after it.</param>
/// <param name="Id">The short name of the panel row.</param>
/// <param name="Kind">The kind of the row: a training row with retention or an exam row.</param>
/// <param name="Gold">The right sign, computed from the prompt itself.</param>
/// <param name="Answer">The greedy answer of the model, one token.</param>
/// <param name="Correct">Whether the answer matched the right one.</param>
/// <param name="LogPlus">The log probability of the plus token.</param>
/// <param name="LogMinus">The log probability of the minus token.</param>
/// <param name="PrefillForwardCalls">How many forward passes reading the prompt cost.</param>
/// <param name="DecodeForwardCalls">How many forward passes the continuation cost.</param>
public sealed record EmbeddingPanelRow(
    string Arm,
    string Phase,
    string Id,
    string Kind,
    string Gold,
    string Answer,
    bool Correct,
    double LogPlus,
    double LogMinus,
    int PrefillForwardCalls,
    int DecodeForwardCalls);

/// <summary>One lesson of one arm and how far it moved the embedding table.</summary>
/// <param name="Arm">The name of the arm of this lesson.</param>
/// <param name="Index">The ordinal number of the lesson inside the arm.</param>
/// <param name="LessonId">Which training row is presented.</param>
/// <param name="Loss">The loss value returned from the real training step.</param>
/// <param name="ChangedCoordinates">How many numbers of the table this lesson changed.</param>
/// <param name="ChangedRows">How many rows of the table this lesson changed.</param>
/// <param name="LearningRate">The learning rate assigned to this step by the schedule.</param>
public sealed record EmbeddingLessonRow(
    string Arm,
    int Index,
    string LessonId,
    float Loss,
    int ChangedCoordinates,
    int ChangedRows,
    double LearningRate);

/// <summary>The total change of the embedding table over all the lessons of one arm.</summary>
/// <param name="TotalCoordinates">How many numbers there are in the table in total.</param>
/// <param name="ChangedCoordinates">How many numbers changed.</param>
/// <param name="ChangedRowCount">How many rows changed.</param>
/// <param name="DeltaL2">The length of the table's change vector.</param>
/// <param name="MaxAbsoluteDelta">The largest change of a single number by absolute value.</param>
/// <param name="ChangedRows">The numbers of the changed rows in ascending order.</param>
public sealed record EmbeddingTableDelta(
    int TotalCoordinates,
    int ChangedCoordinates,
    int ChangedRowCount,
    double DeltaL2,
    double MaxAbsoluteDelta,
    int[] ChangedRows);

/// <summary>One coordinate, fixed in advance, of the independent brute-force control.</summary>
/// <param name="Row">The row number of the table, that is, the token id.</param>
/// <param name="Column">The column number inside the row.</param>
/// <param name="Why">The human reason why the coordinate is fixed.</param>
/// <param name="Analytic">The derivative taken by the real backward pass.</param>
/// <param name="FiniteDifference">The independent central finite difference.</param>
/// <param name="AbsoluteError">The absolute error of the agreement of the two methods.</param>
/// <param name="RelativeError">The relative error of the agreement of the two methods.</param>
/// <param name="Agrees">Whether the agreement fitted within the threshold fixed in advance.</param>
public sealed record EmbeddingDerivativeRow(
    int Row,
    int Column,
    string Why,
    double Analytic,
    double FiniteDifference,
    double AbsoluteError,
    double RelativeError,
    bool Agrees);

/// <summary>One file of the saved state and its fingerprint.</summary>
/// <param name="Name">The file name inside the assigned directory.</param>
/// <param name="Sha256">The fingerprint of the actual bytes of the file.</param>
/// <param name="Bytes">The file size in bytes.</param>
public sealed record SavedStartFile(string Name, string Sha256, long Bytes);

/// <summary>
/// Shared preparation: the original programme of the eleventh experiment is performed exactly
/// once for the whole test class, and all the checks read this single receipt.
/// Without the shared preparation each check would create a new instance of the class, and
/// the assigned dose of model calls would be multiplied by the number of checks.
/// </summary>
public sealed class EmbeddingLearningReachabilityFixture : IDisposable
{
    // ── Passport identifiers of the verified trained start ──────────────────────
    /// <summary>The fingerprint of the start weights, named by the experiment passport and by the bundle manifest.</summary>
    public const string StartWeightsSha256 =
        "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";

    /// <summary>The step counter of the donor optimizer: the provenance of the start, not a dose.</summary>
    public const int DonorOptimizerStep = 400;

    /// <summary>The seed of the initial values of the frozen base of the bundle.</summary>
    private const ulong BaseSeed = 62001UL;

    /// <summary>The seed of the initial values of the adapters of the bundle.</summary>
    private const ulong AdapterSeed = 62002UL;

    /// <summary>The random number stream of the adapters of the bundle.</summary>
    private const string AdapterStream = "rms-row-reduce-probe-v1";

    /// <summary>The topology text of the bundle: the snapshot of the random number generator is signed with it.</summary>
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";

    /// <summary>The adapter settings text of the bundle: the same snapshot is signed with it.</summary>
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1";

    // ── Panel reading settings fixed by the primary eleventh experiment ─────────
    /// <summary>The output seed; at zero temperature it does not affect the choice of the token.</summary>
    private const int ReadoutSeed = 20261028;

    /// <summary>Exactly one answer token, as the experiment passport requires.</summary>
    private const int ReadoutMaxNewTokens = 1;

    /// <summary>Greedy output: randomness takes no part in the choice of the token.</summary>
    private const float ReadoutTemperature = 0f;

    /// <summary>The cut-off by the number of candidates is switched off.</summary>
    private const int ReadoutTopK = 0;

    /// <summary>The cut-off by the total probability is switched off.</summary>
    private const float ReadoutTopP = 1f;

    // ── Agreement thresholds: a new explicit registration BEFORE the launch ─────
    // In the primary experiment these three numbers lived in the launcher's code but were not
    // fixed numerically in the card. The repair plan requires them to be fixed
    // as constants in advance. This is a registration of thresholds, not a change of the status
    // of the historical result.

    /// <summary>The perturbation step of the independent brute-force control.</summary>
    public const double FiniteDifferenceEpsilon = 0.01d;

    /// <summary>The relative threshold of the agreement of the two methods of obtaining the derivative.</summary>
    public const double FiniteDifferenceRelativeTolerance = 0.15d;

    /// <summary>The absolute threshold of the agreement of the two methods of obtaining the derivative.</summary>
    public const double FiniteDifferenceAbsoluteTolerance = 2e-4;

    /// <summary>The threshold below which a value is considered near-zero.</summary>
    public const double NearZeroThreshold = 1e-6;

    /// <summary>The maximum absolute error of the comparison with the independent addition oracle.</summary>
    public const double OracleAbsoluteTolerance = 1e-5;

    /// <summary>The maximum relative error of the comparison with the same oracle.</summary>
    public const double OracleRelativeTolerance = 1e-4;

    // ── The dose assigned by the plan: executed exactly, without hidden extra calls ───
    /// <summary>The assigned number of forward passes of the model for the whole preparation.</summary>
    public const int PlannedModelForwards = 59;

    /// <summary>The assigned number of backward passes of the model for the whole preparation.</summary>
    public const int PlannedModelBackwards = 9;

    /// <summary>The assigned number of forward passes of the embedding layer alone.</summary>
    public const int PlannedLayerForwards = 3;

    /// <summary>The assigned number of backward passes of the embedding layer alone.</summary>
    public const int PlannedLayerBackwards = 1;

    /// <summary>The assigned number of optimizer calls: four for each arm.</summary>
    public const int PlannedOptimizerCalls = 8;

    /// <summary>The assigned number of effective changes in the arm of the assigned ablation.</summary>
    public const int PlannedEffectiveUpdatesAblationArm = 0;

    /// <summary>The assigned number of effective changes in the arm of the native backward pass.</summary>
    public const int PlannedEffectiveUpdatesNativeArm = 4;

    /// <summary>The assigned number of greedy outputs of the panel.</summary>
    public const int PlannedGenerations = 16;

    /// <summary>The assigned number of warm-up runs: zero, the start is taken already trained.</summary>
    public const int PlannedBootstrapRuns = 0;

    /// <summary>The number of lessons in each arm: the order "first, second, first, second".</summary>
    public const int LessonsPerArm = 4;

    // ── Names of arms and phases, so that the receipt rows are human-readable ───
    /// <summary>The name of the arm of the assigned ablation.</summary>
    public const string AblationArm = "A";

    /// <summary>The name of the arm of the current native backward pass.</summary>
    public const string NativeArm = "B";

    /// <summary>The name of the reading phase before training.</summary>
    public const string PhaseBefore = "до";

    /// <summary>The name of the reading phase after training.</summary>
    public const string PhaseAfter = "после";

    // ── Counters of the actual work: taken at the call, not after a success ─────
    /// <summary>The training forward passes inside the real training step.</summary>
    public int TrainForwards { get; private set; }

    /// <summary>The training backward passes inside the same step.</summary>
    public int TrainBackwards { get; private set; }

    /// <summary>The greedy outputs of the panel: one for each reading.</summary>
    public int Generations { get; private set; }

    /// <summary>The forward passes of the model spent by the greedy outputs themselves.</summary>
    public int GenerationForwards { get; private set; }

    /// <summary>The separate scoring forward passes that give the confidence numbers.</summary>
    public int ScoringForwards { get; private set; }

    /// <summary>The forward passes of the model in the control phases outside training and the panel.</summary>
    public int ControlModelForwards { get; private set; }

    /// <summary>The backward passes of the model in the same control phases.</summary>
    public int ControlModelBackwards { get; private set; }

    /// <summary>The forward passes of the embedding layer alone.</summary>
    public int LayerForwards { get; private set; }

    /// <summary>The backward passes of the embedding layer alone.</summary>
    public int LayerBackwards { get; private set; }

    /// <summary>The actual optimizer calls over both arms.</summary>
    public int OptimizerCalls { get; private set; }

    /// <summary>Warm-up runs from scratch: training from scratch is not performed here.</summary>
    public int BootstrapRuns => 0;

    /// <summary>All the forward passes of the model together: training, panel and controls.</summary>
    public int ModelForwards => TrainForwards + ScoringForwards + GenerationForwards + ControlModelForwards;

    /// <summary>All the backward passes of the model together: training and controls.</summary>
    public int ModelBackwards => TrainBackwards + ControlModelBackwards;

    /// <summary>The count of forward passes of the model at the moment before the state is saved.</summary>
    public int ModelForwardsBeforeSave { get; private set; }

    // ── The identity of the inputs of the saved start ───────────────────────────
    /// <summary>The folder of the verified trained start from which the preparation begins.</summary>
    public string StartBundleDirectory { get; }

    /// <summary>The names and fingerprints of the start inputs, compared with the bundle manifest.</summary>
    public IReadOnlyList<SavedStartFile> StartInputs { get; }

    /// <summary>Whether all the inputs matched the fingerprints declared by the bundle manifest.</summary>
    public bool StartInputsMatchManifest { get; }

    // ── The single factor that is set ───────────────────────────────────────────
    /// <summary>Whether the output of the embedding layer is linked to the table in the arm of the assigned ablation.</summary>
    public bool AblationArmOutputLinkedToTable { get; }

    /// <summary>Whether the same output is linked to the table in the arm of the native backward pass.</summary>
    public bool NativeArmOutputLinkedToTable { get; }

    /// <summary>Whether the layer's view in the ablation arm shares the same number storage as the table.</summary>
    public bool AblationArmViewSharesStorage { get; }

    /// <summary>Whether the table remains a recipient of the optimizer in the ablation arm.</summary>
    public bool AblationArmTableIsOptimizerRecipient { get; }

    /// <summary>How many trainable arrays there are in the ablation arm: there must be one.</summary>
    public int AblationArmTrainableParameters { get; }

    /// <summary>How many trainable arrays there are in the native pass arm: there must be one.</summary>
    public int NativeArmTrainableParameters { get; }

    /// <summary>The binding name of the embedding table in the model checkpoint.</summary>
    public string TableBindingKey { get; }

    /// <summary>The name of the very first entry of the model checkpoint.</summary>
    public string FirstCheckpointEntryKey { get; }

    // ── The lesson material and the reachable rows of the table ─────────────────
    /// <summary>The token ids that the lessons really present to the embedding layer.</summary>
    public IReadOnlyList<int> ReachableRows { get; }

    /// <summary>
    /// How many rows of the table receive more than one contribution inside the first lesson.
    /// Counted precisely over the first lesson: this is exactly the sequence that the
    /// independent addition oracle receives, so the numbers are comparable with each other. Over
    /// the union of the two lessons every row repeats, because both prompts
    /// are put together from one and the same set of bytes, and such a number says nothing about the addition
    /// of contributions.
    /// </summary>
    public int FirstLessonRepeatedRowCount { get; }

    /// <summary>The id of the plus token: its row is absent from the lesson inputs.</summary>
    public int PlusTokenId { get; }

    /// <summary>The id of the minus token: it occurs inside the prompt itself.</summary>
    public int MinusTokenId { get; }

    /// <summary>The total count of numbers in the embedding table.</summary>
    public int TableCoordinates { get; }

    // ── The measured result of the shared preparation ───────────────────────────
    /// <summary>Eight panel readings before training: four for each arm.</summary>
    public IReadOnlyList<EmbeddingPanelRow> PanelBefore { get; }

    /// <summary>Eight panel readings after training: four for each arm.</summary>
    public IReadOnlyList<EmbeddingPanelRow> PanelAfter { get; }

    /// <summary>The eight lessons of both arms with their numbers.</summary>
    public IReadOnlyList<EmbeddingLessonRow> Lessons { get; }

    /// <summary>The total change of the table in the arm of the assigned ablation.</summary>
    public EmbeddingTableDelta AblationArmDelta { get; }

    /// <summary>The total change of the table in the arm of the native backward pass.</summary>
    public EmbeddingTableDelta NativeArmDelta { get; }

    /// <summary>The optimizer step counter of the ablation arm after all the lessons.</summary>
    public int AblationArmOptimizerStep { get; }

    /// <summary>How many moment records the optimizer of the ablation arm created.</summary>
    public int AblationArmMomentEntries { get; }

    /// <summary>The optimizer step counter of the native pass arm after all the lessons.</summary>
    public int NativeArmOptimizerStep { get; }

    /// <summary>How many moment records the optimizer of the native pass arm created.</summary>
    public int NativeArmMomentEntries { get; }

    // ── The independent oracle of addition over the rows of the table ───────────
    /// <summary>How many numbers of the table the independent addition oracle compared.</summary>
    public int OracleComparedCoordinates { get; }

    /// <summary>How many numbers went beyond the declared tolerance of the oracle.</summary>
    public int OracleMismatchedCoordinates { get; }

    /// <summary>The largest absolute difference between the oracle's expectation and the product.</summary>
    public double OracleMaxAbsoluteDifference { get; }

    /// <summary>How many rows the oracle expected to be non-zero.</summary>
    public int OracleExpectedNonZeroRows { get; }

    /// <summary>How many rows turned out to be non-zero in fact.</summary>
    public int OracleActualNonZeroRows { get; }

    /// <summary>How many rows received a contribution from more than one position of the lesson.</summary>
    public int OracleRepeatedIdRows { get; }

    /// <summary>Whether the rows of absent tokens stayed exactly zero.</summary>
    public bool OracleAbsentRowsAreExactlyZero { get; }

    /// <summary>Whether everything agreed within the declared tolerance of the oracle.</summary>
    public bool OracleAgrees { get; }

    // ── The independent brute-force control ─────────────────────────────────────
    /// <summary>Nine coordinates fixed in advance and both methods of their derivative.</summary>
    public IReadOnlyList<EmbeddingDerivativeRow> FiniteDifferenceRows { get; }

    // ── Guards of invariance ────────────────────────────────────────────────────
    /// <summary>The fingerprint of the frozen base of the ablation arm before the lessons.</summary>
    public string AblationArmFrozenBeforeSha256 { get; }

    /// <summary>The same fingerprint after the whole preparation.</summary>
    public string AblationArmFrozenAfterSha256 { get; }

    /// <summary>The fingerprint of the frozen base of the native pass arm before the lessons.</summary>
    public string NativeArmFrozenBeforeSha256 { get; }

    /// <summary>The same fingerprint after the whole preparation.</summary>
    public string NativeArmFrozenAfterSha256 { get; }

    /// <summary>The fingerprint of the immutable reference model before the lessons.</summary>
    public string ReferenceBeforeSha256 { get; }

    /// <summary>The same fingerprint after the whole preparation.</summary>
    public string ReferenceAfterSha256 { get; }

    // ── The newly obtained state, saved ─────────────────────────────────────────
    /// <summary>The directory, assigned by the plan, for saving the new trained state.</summary>
    public string SavedStartDirectory { get; }

    /// <summary>The composition of the saved directory with the fingerprints of the actual bytes.</summary>
    public IReadOnlyList<SavedStartFile> SavedStartFiles { get; }

    /// <summary>Whether the fingerprints of the manifest matched the actual bytes of the saved files.</summary>
    public bool SavedStartManifestMatchesBytes { get; }

    /// <summary>Whether the saved directory was written by exactly this run, not by a former one.</summary>
    public bool SavedStartWrittenByThisRun { get; }

    /// <summary>How many supervised training steps the saved arm performed.</summary>
    public int SavedSupervisedStepsPerformed { get; }

    /// <summary>Perform the shared preparation: the original programme of the eleventh experiment, once.</summary>
    public EmbeddingLearningReachabilityFixture()
    {
        // ── 1. The identity of the inputs: no byte of the saved start is taken on trust ──
        StartBundleDirectory = SharedLearnedStartDirectory(); // The folder of the verified trained start.
        var weightsPath = Path.Combine(StartBundleDirectory, "S0.weights.bin"); // The file of the saved start weights.
        var actualWeightsSha = Sha256(File.ReadAllBytes(weightsPath)); // The fingerprint of the actual bytes of the weights.
        if (actualWeightsSha != StartWeightsSha256) // A different fingerprint means a different start, not the same check.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_START_WEIGHTS_SHA:" + actualWeightsSha);

        using var bundleDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(StartBundleDirectory, "bundle.json"))); // The manifest of the dataset.
        var declaredShaByName = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(
                file => file.GetProperty("name").GetString()!,
                file => file.GetProperty("sha256").GetString()!); // The fingerprints declared by the manifest itself.
        var inputNames = new[]
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "data.source.jsonl", "generation.json"
        }; // The start inputs named by the passport of the primary experiment.
        var inputs = new List<SavedStartFile>(inputNames.Length); // The inventory of the inputs actually read.
        var inputsMatch = true; // No mismatch has been found so far.
        foreach (var name in inputNames) // Each input is read and compared separately.
        {
            var path = Path.Combine(StartBundleDirectory, name); // The full path of the input.
            if (!File.Exists(path)) // A missing input is a different bundle, not the same check.
                throw new InvalidOperationException("EMBEDDING_REACHABILITY_INPUT_MISSING:" + name);
            var bytes = File.ReadAllBytes(path); // The actual bytes of the input.
            var actual = Sha256(bytes); // The real fingerprint of the bytes read.
            inputs.Add(new SavedStartFile(name, actual, bytes.LongLength)); // The inventory row of this input.
            if (declaredShaByName.TryGetValue(name, out var declared) && declared != actual)
                inputsMatch = false; // The manifest and the bytes diverged: this will be recorded, not hidden.
        }

        StartInputs = inputs; // The inventory of the inputs is available to the checks.
        StartInputsMatchManifest = inputsMatch; // The overall verdict of comparing the inputs with the manifest.
        if (declaredShaByName["S0.weights.bin"] != StartWeightsSha256) // The manifest must name the same fingerprint of the weights.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_BUNDLE_SHA:" + declaredShaByName["S0.weights.bin"]);

        // ── 2. The numeric settings of the model and training are read from the bundle description ──
        using var generationDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(StartBundleDirectory, "generation.json"))); // The description of how the bundle was generated.
        var modelBlock = generationDocument.RootElement.GetProperty("model"); // The section with the numeric settings of the model.
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(), // Vocabulary size.
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(), // Attention window length.
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(), // Hidden layer width.
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(), // Number of layers.
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(), // Number of query heads.
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(), // Number of key and value heads.
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(), // Width of the fully connected layer.
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(), // Base of the rotary positions.
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle() // Normalization smoothing.
        };
        var trainingBlock = generationDocument.RootElement.GetProperty("training"); // The section of the bundle's training settings.
        var optimizerBlock = generationDocument.RootElement.GetProperty("optimizer"); // The section of the optimizer settings.
        var trainingConfig = new TrainingConfig
        {
            BatchSize = trainingBlock.GetProperty("batchSize").GetInt32(), // The donor's batch size.
            SeqLen = trainingBlock.GetProperty("seqLen").GetInt32(), // The donor's sequence length.
            MaxLr = trainingBlock.GetProperty("maxLr").GetSingle(), // The donor's upper learning rate.
            MinLr = trainingBlock.GetProperty("minLr").GetSingle(), // The donor's lower learning rate.
            WarmupSteps = trainingBlock.GetProperty("warmup").GetInt32(), // The donor's schedule warm-up.
            TotalSteps = trainingBlock.GetProperty("totalSteps").GetInt32(), // The donor's schedule length.
            GradAccumSteps = trainingBlock.GetProperty("gradAccumSteps").GetInt32(), // The donor's gradient accumulation.
            GradClipNorm = trainingBlock.GetProperty("gradClipNorm").GetSingle(), // The donor's gradient norm clipping.
            WeightDecay = trainingBlock.GetProperty("weightDecay").GetSingle(), // The donor's schedule weight decay.
            CheckpointDir = Path.GetTempPath(), // The supervised training step does not use this folder.
            CheckpointEvery = int.MaxValue, // No checkpoints are saved here.
            LogEvery = int.MaxValue // The log of the product loop is not used here.
        };
        if (trainingConfig.WarmupSteps != 0) // The configuration of the primary experiment: there is no warm-up, the rate is constant.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_WARMUP_NOT_ZERO:" + trainingConfig.WarmupSteps);
        var scheduler = new CosineWithWarmup(
            trainingConfig.WarmupSteps, trainingConfig.TotalSteps, trainingConfig.MaxLr, trainingConfig.MinLr);
        for (var step = 0; step < LessonsPerArm; step++) // All four steps must go at one rate.
        {
            if (scheduler.GetLr(step) != trainingConfig.MaxLr) // Any other profile is another experiment.
                throw new InvalidOperationException("EMBEDDING_REACHABILITY_LEARNING_RATE_NOT_CONSTANT:" + step);
        }

        // ── 3. The vocabulary: the very same byte-level adapter the experiment read with ──
        var tokenizer = BpeTokenizer.Load(Path.Combine(
            RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P1101", "src", "byte-identity-tokenizer.json"));
        if (tokenizer.VocabSize != config.VocabSize) // The width of the vocabulary must match the model.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token ids of the string.
        PlusTokenId = Ids("+").Single(); // The id of the plus token: the answer is exactly one token.
        MinusTokenId = Ids("-").Single(); // The id of the minus token: the answer is exactly one token.

        // ── 4. The lessons and the exam are donor bytes of the bundle, not rewritten text ──
        var donorRows = File.ReadAllLines(Path.Combine(StartBundleDirectory, "data.source.jsonl"))
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line); // Each donor row is parsed separately.
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!, // The short name of the row.
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!, // The prompt of the row.
                    Answer: row.RootElement.GetProperty("answer").GetString()!); // The right answer of the row.
            })
            .ToArray(); // The donor bytes of the two training rows.
        if (donorRows.Length != 2 || donorRows[0].Id != "T1" || donorRows[1].Id != "T2")
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_DONOR_ROWS"); // The donor must give exactly two rows.

        // The reading panel: two training rows and two exam rows; the right sign is computed from the prompt.
        var panel = new[]
        {
            (Id: "T1", Prompt: donorRows[0].Prompt, Kind: "обучение и удержание"), // The first training row.
            (Id: "T2", Prompt: donorRows[1].Prompt, Kind: "обучение и удержание"), // The second training row.
            (Id: "E1", Prompt: "C# result sign: 8-3 =", Kind: "экзамен"), // The first exam row.
            (Id: "E2", Prompt: "C# result sign: 3-8 =", Kind: "экзамен") // The second exam row.
        };
        var goldById = panel.ToDictionary(row => row.Id, row => GoldFromPrompt(row.Prompt)); // The independent reference.
        if (goldById["T1"] != donorRows[0].Answer || goldById["T2"] != donorRows[1].Answer)
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_GOLD_DIFFERS_FROM_DONOR"); // The reference must match.

        // ── 5. Restoring the verified trained start in five copies ──────────────────
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(StartBundleDirectory, "S0.rng.json")))
            ?? throw new InvalidOperationException("EMBEDDING_REACHABILITY_RANDOM_STATE_UNREADABLE");
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of snapshot identifiers.

        LlmModel BuildModel() // The same assembly for both arms, the reference, the oracle and the control.
        {
            LlmModel built; // The model is declared outside the seed block so that it lives on after it.
            using (Initializers.UseDeterministicSeed(BaseSeed)) built = new LlmModel(config); // The base, with the same seed.
            LoraApplicator.ApplySeeded(built, lora, AdapterSeed, AdapterStream); // The adapters, with the same seed and stream.
            built.LoadCheckpoint(Path.Combine(StartBundleDirectory, "S0.weights.bin")); // The start weights are laid on top.
            built.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check.
            return built; // A ready copy of the verified trained start.
        }

        Parameter TableOf(LlmModel model) // The embedding table as a registered trainable array of the model.
        {
            var table = NativeAccess.TokenEmbedding(model).Weight; // The very table that the layer uses.
            if (!model.Parameters().Any(parameter => ReferenceEquals(parameter, table)))
                throw new InvalidOperationException("EMBEDDING_REACHABILITY_TABLE_NOT_REGISTERED"); // It must be in the model.
            if (table.Value.Shape.Dimensions[0] != config.VocabSize
                || table.Value.Shape.Dimensions[1] != config.HiddenDim)
                throw new InvalidOperationException("EMBEDDING_REACHABILITY_TABLE_SHAPE"); // The shape must match.
            return table; // The assigned recipient of the lesson.
        }

        void TrainOnlyTable(LlmModel model) // There is exactly one trainable recipient: the embedding table.
        {
            var table = TableOf(model); // The assigned recipient of the lesson.
            foreach (var parameter in model.Parameters())
                parameter.Value.RequiresGrad = ReferenceEquals(parameter, table); // Everything else is frozen.
        }

        var ablationModel = BuildModel(); // The model of the arm of the assigned ablation.
        var nativeModel = BuildModel(); // The model of the arm of the native backward pass.
        var referenceModel = BuildModel(); // An immutable reference copy of the original start.
        var oracleModel = BuildModel(); // A separate copy for the independent addition oracle.
        var differenceModel = BuildModel(); // A separate copy for the finite difference control.
        foreach (var parameter in referenceModel.Parameters()) parameter.Value.RequiresGrad = false; // The reference is not trained.
        TrainOnlyTable(ablationModel); // In the ablation arm only the embedding table is trainable.
        TrainOnlyTable(nativeModel); // In the native pass arm only the embedding table is trainable.
        TrainOnlyTable(oracleModel); // The oracle needs a trainable table in order to see its gradient.
        TrainOnlyTable(differenceModel); // The control needs the same trainable table.

        var ablationTable = TableOf(ablationModel); // The table of the ablation arm.
        var nativeTable = TableOf(nativeModel); // The table of the native pass arm.
        var startTable = ablationTable.Value.Data.ToArray(); // A snapshot of the table's numbers at the start.
        TableCoordinates = startTable.Length; // The total count of numbers in the embedding table.
        if (!startTable.SequenceEqual(nativeTable.Value.Data)) // Both arms must start from the same numbers.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_ARMS_START_DIFFER");
        AblationArmTrainableParameters = ablationModel.Parameters().Count(p => p.Value.RequiresGrad); // Trainable ones in A.
        NativeArmTrainableParameters = nativeModel.Parameters().Count(p => p.Value.RequiresGrad); // Trainable ones in B.
        // The binding name is taken from the model itself, not invented: the product
        // list of checkpoint entries names the base arrays by position,
        // and the embedding table is the first one the model registers.
        var checkpointEntries = nativeModel.GetCheckpointParameterEntries(); // The product list of entries.
        TableBindingKey = checkpointEntries
            .Single(entry => ReferenceEquals(entry.Parameter, nativeTable)).Key; // The binding name of the table itself.
        FirstCheckpointEntryKey = checkpointEntries[0].Key; // The name of the very first entry of the same list.

        // The donor optimizer of supervised training remains provenance and is NOT imported:
        // the passport of the primary experiment requires a new optimizer epoch with zero moments.
        var donorOptimizer = AdamWPortableState.FromBytes(
            File.ReadAllBytes(Path.Combine(StartBundleDirectory, "S0.optimizer.bin")))
            ?? throw new InvalidOperationException("EMBEDDING_REACHABILITY_DONOR_OPTIMIZER_UNREADABLE");
        if (donorOptimizer.Step != DonorOptimizerStep) // The passport named the donor step counter 400.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_DONOR_STEP:" + donorOptimizer.Step);

        // ── 6. The single factor and direct proof that it is set ────────────────────
        var nativeAblation = EmbeddingReachabilityAblation.KeepNativeLink(); // Arm B stays as it is in the product.
        var ablationRecord = EmbeddingReachabilityAblation.BreakOutputToTableLink(ablationModel, ablationTable);
        AblationArmViewSharesStorage = ablationRecord.LayerViewSharesStorage; // The view shares the same number storage.
        AblationArmTableIsOptimizerRecipient = ablationRecord.TableIsOptimizerRecipient; // The table remained a recipient.
        if (!nativeAblation.OutputLinkedToTable) // Arm B must keep the native link.
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_NATIVE_ARM_DECLARED_BROKEN");

        var lessonTokens = new[]
        {
            Ids(donorRows[0].Prompt + donorRows[0].Answer), // The whole first lesson: the prompt and the answer in a row.
            Ids(donorRows[1].Prompt + donorRows[1].Answer) // The whole second lesson.
        };
        var firstLessonInputs = lessonTokens[0][..^1]; // The inputs of the first lesson: everything except the last token.
        var firstLessonTargets = lessonTokens[0][1..]; // The targets of the first lesson: everything except the first token.
        var secondLessonInputs = lessonTokens[1][..^1]; // The inputs of the second lesson.
        AblationArmOutputLinkedToTable =
            EmbeddingReachabilityAblation.OutputIsLinkedToTable(ablationModel, firstLessonInputs); // The check of arm A.
        LayerForwards++; // This is one forward pass of the embedding layer only.
        NativeArmOutputLinkedToTable =
            EmbeddingReachabilityAblation.OutputIsLinkedToTable(nativeModel, firstLessonInputs); // The check of arm B.
        LayerForwards++; // And one more forward pass of the same kind.

        ReachableRows = firstLessonInputs.Concat(secondLessonInputs).Distinct().OrderBy(id => id).ToArray();
        FirstLessonRepeatedRowCount = firstLessonInputs
            .GroupBy(id => id).Count(group => group.Count() > 1); // Rows of the first lesson with a repeated contribution.

        // ── 7. The panel BEFORE training: four readings for each arm ────────────────
        EmbeddingPanelRow ReadRow(LlmModel model, string arm, string phase, string id, string prompt, string kind)
        {
            var generator = new TextGenerator(model, tokenizer); // The product generator on the current state.
            var produced = generator.GenerateWithFirstDecision(
                prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The same product output path plus the pass counters.
            Generations++; // One greedy output.
            GenerationForwards += produced.PrefillForwardCalls + produced.DecodeForwardCalls; // Its actual cost.

            var promptIds = Ids(prompt); // The token ids of the prompt.
            var scored = model.Forward(
                new Tensor(promptIds.Select(value => (float)value).ToArray(), new TensorShape(1, promptIds.Length)),
                training: false); // A separate scoring forward pass on the same prompt.
            ScoringForwards++; // One scoring pass.
            var vocabulary = scored.Shape.Dimensions[2]; // The width of the vocabulary in the output numbers.
            var lastPosition = promptIds.Length - 1; // The last position of the prompt decides the next token.
            var lastLogits = new float[vocabulary]; // The numbers of the last position.
            Array.Copy(scored.Data, lastPosition * vocabulary, lastLogits, 0, vocabulary); // A copy of these numbers.
            var logSoftmax = LogSoftmax(lastLogits); // The log probabilities of all the tokens of the vocabulary.
            var gold = goldById[id]; // The right sign of this row by the independent reference.
            return new EmbeddingPanelRow(
                arm, // Which arm is read.
                phase, // Before training or after it.
                id, // The short name of the panel row.
                kind, // A training row or an exam row.
                gold, // The right sign, computed from the prompt itself.
                produced.Receipt.Text, // The greedy answer, decoded by the real tokenizer.
                string.Equals(produced.Receipt.Text, gold, StringComparison.Ordinal), // Whether the answer matched the right one.
                logSoftmax[PlusTokenId], // The confidence in the plus token.
                logSoftmax[MinusTokenId], // The confidence in the minus token.
                produced.PrefillForwardCalls, // How many forward passes went into reading the prompt.
                produced.DecodeForwardCalls); // How many forward passes went into the continuation.
        }

        var beforeRows = new List<EmbeddingPanelRow>(8); // Eight panel readings before training.
        foreach (var row in panel) beforeRows.Add(ReadRow(ablationModel, AblationArm, PhaseBefore, row.Id, row.Prompt, row.Kind));
        foreach (var row in panel) beforeRows.Add(ReadRow(nativeModel, NativeArm, PhaseBefore, row.Id, row.Prompt, row.Kind));
        PanelBefore = beforeRows; // The panel before training is available to the checks.

        AblationArmFrozenBeforeSha256 = ParametersSha256(
            ablationModel.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of arm A before the lessons.
        NativeArmFrozenBeforeSha256 = ParametersSha256(
            nativeModel.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of arm B before the lessons.
        ReferenceBeforeSha256 = ParametersSha256(referenceModel.Parameters()); // The reference model before the lessons.

        // ── 8. Training: four lessons per arm in the order "first, second, …" ───────
        var lessonOrder = new[] { 0, 1, 0, 1 }; // The order of the lessons: first, second, first, second.
        var lessonIds = new[] { donorRows[0].Id, donorRows[1].Id }; // The names of the training rows.
        var lessons = new List<EmbeddingLessonRow>(PlannedOptimizerCalls); // The records of all eight lessons.

        EmbeddingLessonRow RunLesson(
            string arm, int index, LlmModel model, Parameter table, Trainer trainer, AdamW optimizer, int lesson)
        {
            var before = table.Value.Data.ToArray(); // The table's numbers before the lesson.
            TrainForwards++; // The counter is taken at the entry: a refusal of the step must stay visible in the dose.
            TrainBackwards++; // The same order for the backward pass.
            OptimizerCalls++; // An optimizer call is counted by the call, not by a successful return.
            var loss = trainer.TrainSupervisedNextTokenStep(model, optimizer, lessonTokens[lesson], 1f); // The real step.
            var delta = SummarizeDelta(before, table.Value.Data, config.HiddenDim); // What the lesson did to the table.
            return new EmbeddingLessonRow(
                arm, index, lessonIds[lesson], loss, delta.ChangedCoordinates, delta.ChangedRowCount,
                scheduler.GetLr(index - 1)); // The rate assigned to this step by the schedule.
        }

        var ablationOptimizer = new AdamW(
            optimizerBlock.GetProperty("beta1").GetSingle(),
            optimizerBlock.GetProperty("beta2").GetSingle(),
            optimizerBlock.GetProperty("weightDecay").GetSingle(),
            optimizerBlock.GetProperty("eps").GetSingle()); // A new optimizer epoch of arm A.
        var nativeOptimizer = new AdamW(
            optimizerBlock.GetProperty("beta1").GetSingle(),
            optimizerBlock.GetProperty("beta2").GetSingle(),
            optimizerBlock.GetProperty("weightDecay").GetSingle(),
            optimizerBlock.GetProperty("eps").GetSingle()); // A new optimizer epoch of arm B.
        var ablationBindings = new[] { new AdamWParameterBinding(TableBindingKey, ablationTable) }; // The binding of arm A.
        var nativeBindings = new[] { new AdamWParameterBinding(TableBindingKey, nativeTable) }; // The binding of arm B.
        var freshAblation = ablationOptimizer.ExportPortableState(ablationBindings); // The state of A before the first lesson.
        var freshNative = nativeOptimizer.ExportPortableState(nativeBindings); // The state of B before the first lesson.
        if (freshAblation.Step != 0 || freshAblation.Entries.Count != 0
            || freshNative.Step != 0 || freshNative.Entries.Count != 0)
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_OPTIMIZER_NOT_FRESH"); // The moments must be zero.

        var ablationTrainer = new Trainer(trainingConfig); // Arm A has its own schedule step counter.
        var nativeTrainer = new Trainer(trainingConfig); // Arm B has its own schedule step counter.
        for (var index = 0; index < lessonOrder.Length; index++) // Four lessons of the arm of the assigned ablation.
            lessons.Add(RunLesson(AblationArm, index + 1, ablationModel, ablationTable, ablationTrainer, ablationOptimizer, lessonOrder[index]));
        for (var index = 0; index < lessonOrder.Length; index++) // Four lessons of the arm of the native backward pass.
            lessons.Add(RunLesson(NativeArm, index + 1, nativeModel, nativeTable, nativeTrainer, nativeOptimizer, lessonOrder[index]));
        Lessons = lessons; // The lesson records are available to the checks.

        AblationArmDelta = SummarizeDelta(startTable, ablationTable.Value.Data, config.HiddenDim); // The outcome of arm A.
        NativeArmDelta = SummarizeDelta(startTable, nativeTable.Value.Data, config.HiddenDim); // The outcome of arm B.
        var ablationState = ablationOptimizer.ExportPortableState(ablationBindings); // The state of A after the lessons.
        var nativeState = nativeOptimizer.ExportPortableState(nativeBindings); // The state of B after the lessons.
        AblationArmOptimizerStep = ablationState.Step; // The optimizer step counter of arm A.
        AblationArmMomentEntries = ablationState.Entries.Count; // How many moment records optimizer A created.
        NativeArmOptimizerStep = nativeState.Step; // The optimizer step counter of arm B.
        NativeArmMomentEntries = nativeState.Entries.Count; // How many moment records optimizer B created.

        // ── 9. The panel AFTER training: the same four readings for each arm ────────
        var afterRows = new List<EmbeddingPanelRow>(8); // Eight panel readings after training.
        foreach (var row in panel) afterRows.Add(ReadRow(ablationModel, AblationArm, PhaseAfter, row.Id, row.Prompt, row.Kind));
        foreach (var row in panel) afterRows.Add(ReadRow(nativeModel, NativeArm, PhaseAfter, row.Id, row.Prompt, row.Kind));
        PanelAfter = afterRows; // The panel after training is available to the checks.

        // ── 10. The independent oracle of addition over the rows of the table ───────
        // The oracle makes up the upstream gradient itself by a fixed rule and itself
        // adds up the expected result by a direct walk over the positions. Not a single number
        // is taken from the code being checked.
        var oracleTable = TableOf(oracleModel); // The table of a separate copy for the oracle.
        oracleTable.ZeroGrad(); // There must be no former accumulations.
        var oracleEmbedding = NativeAccess.TokenEmbedding(oracleModel); // The real product embedding layer.
        var oracleOutput = oracleEmbedding.Forward(new Tensor(
            firstLessonInputs.Select(id => (float)id).ToArray(),
            new TensorShape(1, firstLessonInputs.Length))); // A real forward pass of the embedding layer.
        LayerForwards++; // One more forward pass of the embedding layer only.
        var upstream = ScatterAddOracle.Upstream(firstLessonInputs.Length, config.HiddenDim); // The oracle's upstream gradient.
        oracleOutput.Backward(new Tensor(upstream, oracleOutput.Shape)); // A real backward pass of the embedding layer.
        LayerBackwards++; // One backward pass of the embedding layer only.
        var oracleActual = oracleTable.Grad is null
            ? new float[startTable.Length]
            : oracleTable.Grad.Data.ToArray(); // The actual gradient of the table from the product.
        var oracleExpected = ScatterAddOracle.Expected(
            firstLessonInputs, upstream, config.VocabSize, config.HiddenDim); // The independent expectation of the oracle.
        var oracle = ScatterAddOracle.Compare(
            oracleExpected, oracleActual, firstLessonInputs, config.VocabSize, config.HiddenDim,
            OracleAbsoluteTolerance, OracleRelativeTolerance, NearZeroThreshold); // A comparison with the declared tolerance.
        OracleComparedCoordinates = oracle.ComparedCoordinates; // How many numbers were compared.
        OracleMismatchedCoordinates = oracle.MismatchedCoordinates; // How many numbers went beyond the tolerance.
        OracleMaxAbsoluteDifference = oracle.MaxAbsoluteDifference; // The largest absolute difference.
        OracleExpectedNonZeroRows = oracle.ExpectedNonZeroRows; // How many rows were expected to be non-zero.
        OracleActualNonZeroRows = oracle.ActualNonZeroRows; // How many rows came out non-zero.
        OracleRepeatedIdRows = oracle.RepeatedIdRows; // How many rows received a repeated contribution.
        OracleAbsentRowsAreExactlyZero = oracle.AbsentRowsAreExactlyZero; // The absent rows are exactly zero.
        OracleAgrees = oracle.Agrees; // The overall verdict of the oracle.

        // ── 11. The independent brute-force control: a central finite difference ────
        var differenceTable = TableOf(differenceModel); // The table of a separate copy for the control.
        var analytic = ProductLossSeam.AnalyticTableGradient(
            differenceModel, differenceTable, firstLessonInputs, firstLessonTargets); // The analytic gradient.
        ControlModelForwards++; // One forward pass of the model.
        ControlModelBackwards++; // One backward pass of the model.
        var busiestRow = firstLessonInputs.GroupBy(id => id)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).First().Key; // The most frequent token of the lesson.
        var firstRow = firstLessonInputs[0]; // The first token of the prompt: it occurs once.
        var digitRow = Ids("9").Single(); // The digit "9" from the body of the prompt.
        var probes = new (int Row, int Column, string Why)[]
        {
            (busiestRow, 0, "самый частый знак урока, столбец 0"),
            (busiestRow, 31, "самый частый знак урока, столбец 31"),
            (firstRow, 0, "первый знак запроса, столбец 0"),
            (firstRow, 31, "первый знак запроса, столбец 31"),
            (MinusTokenId, 0, "знак «-» внутри запроса, столбец 0"),
            (MinusTokenId, 31, "знак «-» внутри запроса, столбец 31"),
            (digitRow, 0, "цифра «9» внутри запроса, столбец 0"),
            (digitRow, 31, "цифра «9» внутри запроса, столбец 31"),
            (PlusTokenId, 0, "знак «+» во входах отсутствует: ожидается ровно ноль")
        }; // Nine coordinates fixed in advance; they are not picked by the result.
        if (probes.Select(probe => probe.Row * config.HiddenDim + probe.Column).Distinct().Count() != probes.Length)
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_PROBE_COORDINATES_NOT_DISTINCT");

        var derivativeRows = new List<EmbeddingDerivativeRow>(probes.Length); // The records of the brute-force control.
        foreach (var probe in probes) // Each coordinate is perturbed separately up and down.
        {
            var index = probe.Row * config.HiddenDim + probe.Column; // The place of the number in the table.
            var original = differenceTable.Value.Data[index]; // The original value of the number.
            differenceTable.Value.Data[index] = (float)(original + FiniteDifferenceEpsilon); // An upward perturbation.
            var lossPlus = ProductLossSeam.Loss(differenceModel, firstLessonInputs, firstLessonTargets); // The "plus" loss.
            ControlModelForwards++; // One forward pass of the model.
            differenceTable.Value.Data[index] = (float)(original - FiniteDifferenceEpsilon); // A downward perturbation.
            var lossMinus = ProductLossSeam.Loss(differenceModel, firstLessonInputs, firstLessonTargets); // The "minus" loss.
            ControlModelForwards++; // One more forward pass of the model.
            differenceTable.Value.Data[index] = original; // The number is returned exactly to its place.

            var numeric = (lossPlus - lossMinus) / (2d * FiniteDifferenceEpsilon); // The brute-force derivative.
            var analyticValue = (double)analytic[index]; // The derivative taken by the backward pass.
            var absolute = Math.Abs(numeric - analyticValue); // The absolute divergence of the two methods.
            var scale = Math.Abs(analyticValue); // The scale of the analytic value.
            var relative = scale >= NearZeroThreshold ? absolute / scale : 0d; // The relative divergence.
            var agrees = absolute <= FiniteDifferenceAbsoluteTolerance
                || (scale >= NearZeroThreshold && absolute <= FiniteDifferenceRelativeTolerance * scale);
            derivativeRows.Add(new EmbeddingDerivativeRow(
                probe.Row, probe.Column, probe.Why, analyticValue, numeric, absolute, relative, agrees));
        }

        FiniteDifferenceRows = derivativeRows; // The nine control coordinates are available to the checks.

        // ── 12. Guards of invariance after the whole preparation ────────────────────
        AblationArmFrozenAfterSha256 = ParametersSha256(
            ablationModel.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of A after everything.
        NativeArmFrozenAfterSha256 = ParametersSha256(
            nativeModel.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of B after everything.
        ReferenceAfterSha256 = ParametersSha256(referenceModel.Parameters()); // The reference model after everything.

        // ── 13. Saving the newly obtained state exactly once ────────────────────────
        // What is saved is the state of the arm of the native backward pass: it is the one that
        // really was trained. The arm of the assigned ablation is a control with a zero
        // change; saving it as a trained start would be untrue.
        ModelForwardsBeforeSave = ModelForwards; // The count of forward passes at the moment before saving.
        SavedStartDirectory = Path.Combine(
            RepositoryRoot(), "experiments-v2", "RP01-MICRO", "_shared-learned-starts", "p11-embedding-r29", "v1");
        SavedSupervisedStepsPerformed = LessonsPerArm; // This is how many supervised training steps this arm performed.
        var saved = SaveTrainedStartOnce(
            nativeModel, nativeOptimizer, nativeBindings, config, trainingConfig, topologySha, loraSha,
            lessonOrder.Select(lesson => lessonIds[lesson]).ToArray(), nativeState.Step,
            PanelAfter.Where(row => row.Arm == NativeArm).ToArray(), tokenizer.VocabSize);
        SavedStartFiles = saved.Files; // The composition of the saved directory.
        SavedStartManifestMatchesBytes = saved.ManifestMatchesBytes; // The manifest matched the actual bytes.
        SavedStartWrittenByThisRun = saved.WrittenByThisRun; // Whether the directory was written by exactly this run.
    }

    /// <summary>The outcome of the single save: the composition, the manifest comparison and who wrote the directory.</summary>
    /// <param name="Files">The files of the saved directory with their fingerprints.</param>
    /// <param name="ManifestMatchesBytes">Whether the fingerprints of the manifest matched the actual bytes.</param>
    /// <param name="WrittenByThisRun">Whether the directory was written by exactly this run.</param>
    private sealed record SaveOutcome(
        IReadOnlyList<SavedStartFile> Files, bool ManifestMatchesBytes, bool WrittenByThisRun);

    /// <summary>
    /// Save the newly obtained state once to the path assigned by the plan.
    /// A repeated run does not overwrite the bytes: it recomputes them in a draft and
    /// compares the fingerprints, so the save stays the only one. There are no calls to the
    /// model here, so the dose of forward passes does not grow.
    /// </summary>
    private SaveOutcome SaveTrainedStartOnce(
        LlmModel model,
        AdamW optimizer,
        IReadOnlyList<AdamWParameterBinding> bindings,
        ModelConfig config,
        TrainingConfig trainingConfig,
        string topologySha,
        string loraSha,
        IReadOnlyList<string> lessonOrder,
        int optimizerStepAfter,
        IReadOnlyList<EmbeddingPanelRow> panelAfter,
        int tokenizerVocabSize)
    {
        var tokenizerPath = Path.Combine(
            "experiments-v2", "RP01-MICRO", "P1101", "src", "byte-identity-tokenizer.json").Replace('\\', '/');
        var tokenizerSha = Sha256(File.ReadAllBytes(Path.Combine(RepositoryRoot(), tokenizerPath))); // The fingerprint of the vocabulary.
        var scratch = Path.Combine(Path.GetTempPath(), $"p11-embedding-r29-{Guid.NewGuid():N}"); // The draft folder.
        Directory.CreateDirectory(scratch); // The bytes are first computed in the draft, then compared.
        try
        {
            // The weights of the obtained state in the product checkpoint format.
            model.SaveCheckpoint(Path.Combine(scratch, "S1.weights.bin"));
            // The optimizer moments and its step counter in a portable form.
            File.WriteAllBytes(
                Path.Combine(scratch, "S1.optimizer.bin"), optimizer.ExportPortableState(bindings).ToBytes());
            // A snapshot of the random number generator with the same bundle identifiers.
            WriteText(
                Path.Combine(scratch, "S1.rng.json"),
                JsonSerializer.Serialize(
                    model.CaptureRandomState(topologySha, loraSha, 0),
                    new JsonSerializerOptions { WriteIndented = true }));
            // The topology, the vocabulary and the numeric settings, so that the state describes itself.
            WriteText(Path.Combine(scratch, "topology.json"), JsonSerializer.Serialize(new
            {
                topology_literal = TopologyLiteral, // The topology text with which the generator snapshot is signed.
                lora_literal = LoraLiteral, // The adapter settings text of the same snapshot.
                topology_sha256 = topologySha, // The fingerprint of the topology text.
                lora_sha256 = loraSha, // The fingerprint of the adapter settings text.
                model = new
                {
                    config.VocabSize, config.ContextLen, config.HiddenDim, config.NumLayers,
                    config.NumHeads, config.NumKvHeads, config.FfnHiddenDim, config.RopeTheta, config.RmsNormEps
                }, // The numeric settings of the model of this state.
                lora = new { rank = 4, alpha = 8f, dropout = 0f, targets = new[] { "q_proj", "v_proj" } },
                base_seed = BaseSeed, // The seed of the frozen base.
                adapter_seed = AdapterSeed, // The seed of the adapters.
                adapter_stream = AdapterStream, // The random number stream of the adapters.
                tokenizer = new { path = tokenizerPath, sha256 = tokenizerSha, vocab_size = tokenizerVocabSize },
                training = new
                {
                    max_lr = trainingConfig.MaxLr, min_lr = trainingConfig.MinLr,
                    warmup_steps = trainingConfig.WarmupSteps, total_steps = trainingConfig.TotalSteps,
                    grad_clip_norm = trainingConfig.GradClipNorm, weight_decay = trainingConfig.WeightDecay
                } // The training settings with which the state was obtained.
            }, new JsonSerializerOptions { WriteIndented = true }));
            // The supervised training counter is written as a SEPARATE file, as the plan requires.
            WriteText(Path.Combine(scratch, "supervised-step-counter.json"), JsonSerializer.Serialize(new
            {
                supervised_steps_performed = SavedSupervisedStepsPerformed, // How many lessons this arm went through.
                lesson_order = lessonOrder, // In which order the lessons were presented.
                trainable_recipient = "таблица вложений модели; остальные массивы заморожены",
                optimizer_step_before = 0, // The new optimizer epoch starts from zero.
                optimizer_step_after = optimizerStepAfter, // The optimizer step counter after the lessons.
                counter_note =
                    "число выполненных шагов дообучения записано как метаданные; продуктового способа "
                    + "восстановить приватный счётчик расписания обучателя сейчас нет, поэтому называть "
                    + "этот снимок полным продолжением обучателя нельзя"
            }, new JsonSerializerOptions { WriteIndented = true }));

            var payload = new[] { "S1.weights.bin", "S1.optimizer.bin", "S1.rng.json", "topology.json", "supervised-step-counter.json" };
            // A verifiable manifest: the name, the fingerprint and the size of each file of the state.
            WriteText(Path.Combine(scratch, "manifest.json"), JsonSerializer.Serialize(new
            {
                origin_bundle = "experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1",
                origin_weights_sha256 = StartWeightsSha256, // The fingerprint of the weights of the original start.
                origin_optimizer_step = DonorOptimizerStep, // The donor step counter: provenance, not a dose.
                produced_by = "Tests/ExperimentFixes/EmbeddingLearningReachabilityTests.cs",
                produced_arm = "родной обратный проход слоя вложений",
                control_arm_note =
                    "второе плечо — объявленный необучаемый вид того же хранилища; оно преднамеренно "
                    + "не изменило ни одного числа таблицы и как обученный старт не сохраняется",
                lesson_order = lessonOrder, // The order of the lessons that gave this state.
                supervised_steps_performed = SavedSupervisedStepsPerformed, // This many supervised training steps.
                evidence_note =
                    "два верных ответа из четырёх — сохранение, а не прирост точности: ровно столько же "
                    + "даёт тривиальный постоянный ответ знаком «плюс»",
                panel_after = panelAfter.Select(row => new
                {
                    id = row.Id, gold = row.Gold, answer = row.Answer, correct = row.Correct
                }).ToArray(), // The panel answers of this arm after the lessons.
                files = payload.Select(name => new
                {
                    name, // The name of the state file.
                    sha256 = Sha256(File.ReadAllBytes(Path.Combine(scratch, name))), // Its fingerprint.
                    bytes = new FileInfo(Path.Combine(scratch, name)).Length // Its size in bytes.
                }).ToArray()
            }, new JsonSerializerOptions { WriteIndented = true }));

            var names = payload.Append("manifest.json").ToArray(); // The full composition of the directory being saved.
            var written = false; // Whether the directory was written by exactly this run.

            // The verdict on whether the trained start is published is taken from the repository.
            //
            // Why the former check "the directory does not exist yet" is not enough. It holds only
            // while the directory lies on disk: a directory tracked by the repository can be deleted
            // locally, and then a run will write other bytes into a PUBLISHED path.
            // A published trained start is neither overwritten nor recreated.
            var publishedStart = ExperimentFixes.ExperimentEvidenceSink.IsPublishedEvidenceDirectory(
                RepositoryRoot(), SavedStartDirectory, out _);

            // The first and only save: only when the directory does not exist AND is not published.
            if (!Directory.Exists(SavedStartDirectory) && !publishedStart)
            {
                Directory.CreateDirectory(SavedStartDirectory); // The directory assigned by the plan is created once.
                foreach (var name in names)
                    File.Copy(Path.Combine(scratch, name), Path.Combine(SavedStartDirectory, name));
                written = true; // The bytes are written by this run.
            }

            // Regardless of whether they were written just now, the saved bytes must match the recomputed ones.
            var files = new List<SavedStartFile>(names.Length); // The composition of the saved directory.
            var matches = true; // No mismatch has been found so far.
            foreach (var name in names)
            {
                var savedPath = Path.Combine(SavedStartDirectory, name); // The path of the saved file.
                if (!File.Exists(savedPath)) // A missing state file is an incomplete payload.
                {
                    matches = false; // The mismatch is recorded.
                    continue; // The other files are described all the same.
                }

                var savedBytes = File.ReadAllBytes(savedPath); // The actual bytes of the saved file.
                files.Add(new SavedStartFile(name, Sha256(savedBytes), savedBytes.LongLength)); // The inventory row.
                if (Sha256(savedBytes) != Sha256(File.ReadAllBytes(Path.Combine(scratch, name))))
                    matches = false; // The saved bytes diverged from the recomputed ones.
            }

            // The manifest inside the directory must name the same fingerprints as those of the actual bytes.
            using var manifest = JsonDocument.Parse(
                File.ReadAllBytes(Path.Combine(SavedStartDirectory, "manifest.json")));
            foreach (var entry in manifest.RootElement.GetProperty("files").EnumerateArray())
            {
                var name = entry.GetProperty("name").GetString()!; // The file name by the manifest.
                var declared = entry.GetProperty("sha256").GetString()!; // The fingerprint by the manifest.
                var actual = files.FirstOrDefault(file => file.Name == name)?.Sha256; // The actual fingerprint.
                if (actual is null || actual != declared) matches = false; // The manifest and the bytes must match.
            }

            return new SaveOutcome(files, matches, written); // The outcome of the single save.
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true); // No draft remains.
        }
    }

    /// <summary>The outcome of the table's change: how many numbers and rows moved and by how much.</summary>
    /// <param name="before">The numbers of the table before the change.</param>
    /// <param name="after">The numbers of the same table after the change.</param>
    /// <param name="hiddenDim">The width of one row of the table.</param>
    private static EmbeddingTableDelta SummarizeDelta(float[] before, IReadOnlyList<float> after, int hiddenDim)
    {
        var changedCoordinates = 0; // How many numbers changed.
        var sumOfSquares = 0d; // The sum of the squares of the changes.
        var maxAbsolute = 0d; // The largest change by absolute value.
        var changedRows = new SortedSet<int>(); // Which rows changed.
        for (var position = 0; position < before.Length; position++)
        {
            var delta = (double)after[position] - before[position]; // The change of one number.
            if (delta != 0d)
            {
                changedCoordinates++; // This number changed.
                changedRows.Add(position / hiddenDim); // The row of this number changed.
            }

            sumOfSquares += delta * delta; // Accumulating the length of the change vector.
            maxAbsolute = Math.Max(maxAbsolute, Math.Abs(delta)); // The worst change of one number.
        }

        return new EmbeddingTableDelta(
            before.Length, changedCoordinates, changedRows.Count, Math.Sqrt(sumOfSquares), maxAbsolute,
            changedRows.ToArray());
    }

    /// <summary>The right sign is computed from the prompt itself by ordinary integer subtraction.</summary>
    /// <param name="prompt">A prompt of the form "C# result sign: 9-4 =".</param>
    private static string GoldFromPrompt(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this profile.
        const string tail = " ="; // The unchanging tail of the prompt of this profile.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_PROMPT_SHAPE:" + prompt); // A foreign prompt shape.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0)
            throw new InvalidOperationException("EMBEDDING_REACHABILITY_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        return left - right > 0 ? "+" : left - right < 0 ? "-" : "0"; // The donor recorded the sign as a single character.
    }

    /// <summary>The log probabilities of all the tokens of the vocabulary from the already obtained numbers.</summary>
    /// <param name="logits">The numbers of the last position of the prompt.</param>
    private static double[] LogSoftmax(IReadOnlyList<float> logits)
    {
        var maximum = logits.Select(value => (double)value).Max(); // The largest number, for the stability of the computation.
        var sum = logits.Sum(value => Math.Exp(value - maximum)); // The sum of the shifted exponentials.
        var logSum = maximum + Math.Log(sum); // The logarithm of the normalising sum.
        return logits.Select(value => value - logSum).ToArray(); // The log probability of each token.
    }

    /// <summary>The fingerprint of a set of parameters: the shape and all the numbers in the declared order.</summary>
    /// <param name="parameters">A set of trainable or frozen arrays.</param>
    private static string ParametersSha256(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream(); // Buffer for the shapes and the numbers.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // Binary write without conversions.
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank); // Number of axes of the array.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension); // Length of each axis.
            foreach (var value in parameter.Value.Data) writer.Write(value); // All the numbers of the array.
        }

        writer.Flush(); // The buffer is flushed completely before the fingerprint is taken.
        return Sha256(stream.ToArray()); // The fingerprint of the collected bytes.
    }

    /// <summary>The fingerprint of bytes in a form a human can compare.</summary>
    /// <param name="bytes">The bytes whose fingerprint is taken.</param>
    private static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of a string: the snapshot of the bundle's random number generator is signed with it.</summary>
    /// <param name="text">The string whose fingerprint is taken.</param>
    private static string Sha256Text(string text) => Sha256(new UTF8Encoding(false).GetBytes(text));

    /// <summary>Writing text by the repository rules: without a byte order mark, LF, without trailing spaces.</summary>
    /// <param name="path">Where to write.</param>
    /// <param name="text">What to write.</param>
    private static void WriteText(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n'); // Line breaks are converted to LF.
        var lines = normalized.Split('\n').Select(line => line.TrimEnd(' ', '\t')); // Trailing spaces are cut off.
        var payload = string.Join("\n", lines).TrimEnd('\n') + "\n"; // Exactly one line break at the end.
        File.WriteAllText(path, payload, new UTF8Encoding(false)); // A byte order mark is not written.
    }

    /// <summary>The path of the verified trained start from which the experiment began.</summary>
    public static string SharedLearnedStartDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "_shared-learned-starts", "h64-rms-row", "v1");

    /// <summary>The folder of the saved evidence of the primary eleventh experiment.</summary>
    public static string SavedAttemptDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P1101", "results", "attempt-0001");

    /// <summary>Climbing from the build folder to the repository root: the paths do not depend on the launch location.</summary>
    private static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory); // The folder of the built tests.
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName; // The root is found.
            current = current.Parent; // Otherwise we climb one more level up.
        }

        throw new DirectoryNotFoundException("EMBEDDING_REACHABILITY_REPOSITORY_ROOT_NOT_FOUND"); // The root is not found.
    }

    /// <summary>The shared preparation leaves no temporary directories behind.</summary>
    public void Dispose()
    {
        // The draft folder of the save is deleted right after writing, while the state directory
        // assigned by the plan stays as a product result and is not deleted.
    }
}

/// <summary>
/// Checks of the healthy native embedding layer: the factor that is set, the actual
/// reachability of training, the independent addition oracle, the independent finite
/// difference, retention for each row of the panel, the integrity of the frozen and
/// reference state, the executed dose and the saved state.
/// </summary>
public sealed class EmbeddingLearningReachabilityTests
    : IClassFixture<EmbeddingLearningReachabilityFixture>
{
    /// <summary>The shared preparation: the original programme of the experiment, performed exactly once.</summary>
    private readonly EmbeddingLearningReachabilityFixture _measured;

    /// <summary>The channel for the human-readable readings of the test.</summary>
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    /// <summary>Accept the shared preparation of the class and the readings channel.</summary>
    /// <param name="measured">The shared preparation, performed exactly once.</param>
    /// <param name="output">The channel for the human-readable readings of the test.</param>
    public EmbeddingLearningReachabilityTests(
        EmbeddingLearningReachabilityFixture measured, Xunit.Abstractions.ITestOutputHelper output)
    {
        _measured = measured; // The ready measurements of the shared preparation.
        _output = output; // The channel into which the human-readable readings are written.
    }

    // ── The identity of the inputs ────────────────────────────────────────────────

    /// <summary>
    /// The preparation started precisely from the verified trained start: all the inputs
    /// matched the fingerprints recorded by the bundle manifest, and the weights also matched
    /// the fingerprint fixed by the experiment passport.
    /// </summary>
    [Fact]
    public void StartBundleIdentityMatchesTheSealedManifest()
    {
        Assert.True(_measured.StartInputsMatchManifest, "EMBEDDING_REACHABILITY_START_INPUTS_DIFFER_FROM_MANIFEST");
        Assert.Equal(7, _measured.StartInputs.Count); // Seven start inputs named by the passport.
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.StartWeightsSha256,
            _measured.StartInputs.Single(file => file.Name == "S0.weights.bin").Sha256); // That very trained start.
        Assert.Equal(320620L, _measured.StartInputs.Single(file => file.Name == "S0.weights.bin").Bytes);

        _output.WriteLine("Старт: " + string.Join("; ", _measured.StartInputs.Select(file =>
            $"{file.Name} {file.Sha256[..12]}… ({file.Bytes} байт)")));
    }

    // ── The single factor really is set ───────────────────────────────────────────

    /// <summary>
    /// Exactly one thing differs between the arms: in the ablation arm the embedding layer sees
    /// a declared non-trainable view of the very same number storage, so its
    /// output is created without a link to the parent table. The table itself, however,
    /// remains a trainable recipient of the optimizer, and in both arms there is
    /// exactly one trainable array.
    /// </summary>
    [Fact]
    public void SingleFactorIsInstalled_AblationArmSeesNonTrainableViewOfTheSameStorage()
    {
        Assert.False(_measured.AblationArmOutputLinkedToTable); // In the ablation arm there is no link to the table.
        Assert.True(_measured.NativeArmOutputLinkedToTable); // In the native pass arm there is a link.
        Assert.True(_measured.AblationArmViewSharesStorage); // The view shares THE SAME number storage, not a copy.
        Assert.True(_measured.AblationArmTableIsOptimizerRecipient); // The table remained a recipient of the optimizer.

        Assert.Equal(1, _measured.AblationArmTrainableParameters); // There is exactly one trainable array.
        Assert.Equal(1, _measured.NativeArmTrainableParameters); // And there is one in the second arm too.

        // The recipient of the lesson is precisely the embedding table, and this is checked structurally:
        // the model registers it as the very first base array, and the product
        // list of checkpoint entries names the base arrays by position,
        // that is, "base." plus a six-digit number. The experiment host's handwritten label
        // `base.token_embedding.weight` was never a product name.
        Assert.Equal(_measured.FirstCheckpointEntryKey, _measured.TableBindingKey); // The table is the first entry.
        Assert.Equal("base.000000", _measured.TableBindingKey); // The positional name of the zeroth base entry.
        Assert.Equal(16384, _measured.TableCoordinates); // 256 vocabulary rows by 64 numbers per row.

        // The lessons do not reach the whole table: the row of the plus token is absent from the inputs.
        // Both prompts are put together from one set of bytes: "C# result sign: ", digits and
        // signs, so the reachable rows are seventeen out of two hundred and fifty-six.
        Assert.Equal(17, _measured.ReachableRows.Count); // Seventeen reachable rows.
        Assert.DoesNotContain(_measured.PlusTokenId, _measured.ReachableRows); // The row of the plus token is unreachable.
        Assert.Contains(_measured.MinusTokenId, _measured.ReachableRows); // The row of the minus token is reachable.

        // The first lesson presents twenty-one bytes on seventeen different rows,
        // so exactly two rows receive more than one contribution: the space occurs
        // four times, the letter "s" twice. Without such rows the guard of the addition of contributions
        // would check nothing.
        Assert.Equal(2, _measured.FirstLessonRepeatedRowCount); // Two rows with a repeated contribution.

        _output.WriteLine(
            $"Фактор установлен: связь с таблицей в плече абляции {_measured.AblationArmOutputLinkedToTable}, "
            + $"в плече родного прохода {_measured.NativeArmOutputLinkedToTable}; "
            + $"достижимых строк {_measured.ReachableRows.Count}, с повторным вкладом в первом уроке "
            + $"{_measured.FirstLessonRepeatedRowCount}.");
    }

    // ── The main point: training really does reach the embedding table ────────────

    /// <summary>
    /// The native backward pass brings training to the embedding table: all four
    /// lessons of the arm change its numbers, and only the rows reachable by the lessons change.
    /// The arm of the assigned ablation, with the same dose, does not change a single number: this is
    /// a deliberate control proving that the second arm's result came
    /// precisely from the link being checked, not from something else.
    /// </summary>
    [Fact]
    public void NativeBackwardReachesTheEmbeddingTable_AndTheAblationArmStaysExactlyZero()
    {
        var ablationLessons = _measured.Lessons
            .Where(lesson => lesson.Arm == EmbeddingLearningReachabilityFixture.AblationArm).ToArray();
        var nativeLessons = _measured.Lessons
            .Where(lesson => lesson.Arm == EmbeddingLearningReachabilityFixture.NativeArm).ToArray();
        Assert.Equal(EmbeddingLearningReachabilityFixture.LessonsPerArm, ablationLessons.Length); // Four lessons.
        Assert.Equal(EmbeddingLearningReachabilityFixture.LessonsPerArm, nativeLessons.Length); // And the same number.
        Assert.Equal(new[] { "T1", "T2", "T1", "T2" }, ablationLessons.Select(lesson => lesson.LessonId).ToArray());
        Assert.Equal(new[] { "T1", "T2", "T1", "T2" }, nativeLessons.Select(lesson => lesson.LessonId).ToArray());

        // The dose is equal while the result differs: this is exactly what reachability means.
        Assert.All(ablationLessons, lesson => Assert.Equal(0, lesson.ChangedCoordinates)); // The ablation moved nothing.
        Assert.All(nativeLessons, lesson => Assert.True(lesson.ChangedCoordinates > 0,
            $"EMBEDDING_REACHABILITY_NATIVE_LESSON_DID_NOT_REACH_TABLE:{lesson.Index}"));
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.PlannedEffectiveUpdatesAblationArm,
            ablationLessons.Count(lesson => lesson.ChangedCoordinates > 0)); // There are zero effective changes in the ablation.
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.PlannedEffectiveUpdatesNativeArm,
            nativeLessons.Count(lesson => lesson.ChangedCoordinates > 0)); // And in the native pass there are four.

        // The total over the whole table: exactly zero against 1088 numbers in 17 rows.
        Assert.Equal(0, _measured.AblationArmDelta.ChangedCoordinates); // Not a single number moved.
        Assert.Equal(0, _measured.AblationArmDelta.ChangedRowCount); // Nor a single row.
        Assert.Equal(0d, _measured.AblationArmDelta.MaxAbsoluteDelta); // Not even in the last digit.
        Assert.Equal(1088, _measured.NativeArmDelta.ChangedCoordinates); // Seventeen rows of sixty-four numbers each.
        Assert.Equal(17, _measured.NativeArmDelta.ChangedRowCount); // This is exactly how many rows were reachable.
        Assert.Equal(_measured.ReachableRows, _measured.NativeArmDelta.ChangedRows); // Exactly the reachable rows.
        Assert.True(_measured.NativeArmDelta.MaxAbsoluteDelta > 0d); // The shift really is non-zero.

        // The optimizer is called the same way, but the table's moments appeared only where
        // the gradient reached it.
        Assert.Equal(EmbeddingLearningReachabilityFixture.LessonsPerArm, _measured.AblationArmOptimizerStep);
        Assert.Equal(EmbeddingLearningReachabilityFixture.LessonsPerArm, _measured.NativeArmOptimizerStep);
        Assert.Equal(0, _measured.AblationArmMomentEntries); // There was no gradient, so there are no moments.
        Assert.Equal(1, _measured.NativeArmMomentEntries); // There was a gradient, so the table's moment appeared.

        _output.WriteLine(
            $"Достижимость: плечо абляции изменило {_measured.AblationArmDelta.ChangedCoordinates} чисел, "
            + $"плечо родного прохода — {_measured.NativeArmDelta.ChangedCoordinates} в "
            + $"{_measured.NativeArmDelta.ChangedRowCount} строках; нулевая абляция — валидный контроль.");
    }

    // ── The independent oracle of addition over the rows of the table ─────────────

    /// <summary>
    /// The contributions of repeating tokens are added into one row of the table, the rows
    /// of tokens that are not in the lesson stay exactly zero, and all the numbers matched
    /// the independent expectation that the oracle computed itself.
    /// </summary>
    [Fact]
    public void ScatterAddOracle_SumsRepeatedTokensIntoOneRow_AndKeepsAbsentRowsExactlyZero()
    {
        Assert.Equal(_measured.TableCoordinates, _measured.OracleComparedCoordinates); // The whole table is compared.
        Assert.Equal(0, _measured.OracleMismatchedCoordinates); // Not a single number went beyond the tolerance.
        Assert.Equal(0d, _measured.OracleMaxAbsoluteDifference); // The match is exact, not "within limits".
        Assert.True(_measured.OracleRepeatedIdRows > 0,
            "EMBEDDING_REACHABILITY_ORACLE_HAS_NO_REPEATED_ROWS"); // Without repeats the addition guard checks nothing.
        Assert.Equal(_measured.FirstLessonRepeatedRowCount, _measured.OracleRepeatedIdRows); // The same set of rows.
        Assert.Equal(2, _measured.OracleRepeatedIdRows); // The space and the letter "s" of the first lesson.
        Assert.Equal(_measured.OracleExpectedNonZeroRows, _measured.OracleActualNonZeroRows); // The composition of the rows matched.
        Assert.Equal(_measured.ReachableRows.Count, _measured.OracleActualNonZeroRows); // And it equals the number of reachable rows.
        Assert.True(_measured.OracleAbsentRowsAreExactlyZero); // The absent tokens received not a single contribution.
        Assert.True(_measured.OracleAgrees); // The overall verdict of the oracle.

        _output.WriteLine(
            $"Оракул сложения: расхождений {_measured.OracleMismatchedCoordinates} из "
            + $"{_measured.OracleComparedCoordinates}; строк с повторами {_measured.OracleRepeatedIdRows}; "
            + $"ненулевых строк {_measured.OracleActualNonZeroRows}.");
    }

    // ── The independent finite difference against the analytic derivative ─────────

    /// <summary>
    /// The derivative taken by the real backward pass matches the independent
    /// central finite difference of the same loss value at all nine
    /// coordinates fixed in advance. The agreement thresholds are fixed as constants
    /// before the launch: the perturbation step 0.01, the relative threshold 0.15 or the absolute one
    /// 2e-4. The coordinate of the plus token is absent from the lesson inputs and must give
    /// exactly zero by both methods.
    /// </summary>
    [Fact]
    public void FiniteDifferenceAgreesWithTheAnalyticGradient_OnNinePinnedCoordinates()
    {
        Assert.Equal(0.01d, EmbeddingLearningReachabilityFixture.FiniteDifferenceEpsilon); // The perturbation step is fixed.
        Assert.Equal(0.15d, EmbeddingLearningReachabilityFixture.FiniteDifferenceRelativeTolerance); // The threshold is fixed.
        Assert.Equal(2e-4, EmbeddingLearningReachabilityFixture.FiniteDifferenceAbsoluteTolerance); // And the second threshold.
        Assert.Equal(9, _measured.FiniteDifferenceRows.Count); // Nine coordinates, not however many came out.

        foreach (var row in _measured.FiniteDifferenceRows)
        {
            // The errors are recomputed independently from the source numbers of the row
            // and are not accepted from its own saved fields.
            var recomputedAbsolute = Math.Abs(row.Analytic - row.FiniteDifference); // The absolute error, computed anew.
            Assert.Equal(recomputedAbsolute, row.AbsoluteError, 15); // The saved field agrees with the recomputation.
            var scale = Math.Abs(row.Analytic); // The scale of the analytic value.
            var recomputedRelative = scale >= EmbeddingLearningReachabilityFixture.NearZeroThreshold
                ? recomputedAbsolute / scale
                : 0d; // The relative error, computed anew.
            Assert.Equal(recomputedRelative, row.RelativeError, 15); // And it agrees with the recomputation too.

            // The agreement is checked for each coordinate separately, not "somewhere at least".
            var agrees = recomputedAbsolute <= EmbeddingLearningReachabilityFixture.FiniteDifferenceAbsoluteTolerance
                || (scale >= EmbeddingLearningReachabilityFixture.NearZeroThreshold
                    && recomputedAbsolute <= EmbeddingLearningReachabilityFixture.FiniteDifferenceRelativeTolerance * scale);
            Assert.Equal(agrees, row.Agrees); // The agreement rule is recomputed from the thresholds, not taken on trust.
            Assert.True(row.Agrees,
                $"EMBEDDING_REACHABILITY_DERIVATIVE_DISAGREES:строка {row.Row} столбец {row.Column}: "
                + $"аналитическая {row.Analytic:R}, конечная разность {row.FiniteDifference:R}, "
                + $"абсолютная погрешность {row.AbsoluteError:R}, относительная {row.RelativeError:R}");
        }

        // The coordinate of the plus token is absent from the lesson inputs: exactly zero by both methods.
        var absentRow = _measured.FiniteDifferenceRows.Single(row => row.Row == _measured.PlusTokenId);
        Assert.Equal(0d, absentRow.Analytic); // The analytic derivative is exactly zero.
        Assert.Equal(0d, absentRow.FiniteDifference); // And so is the finite difference.

        // At the other eight coordinates not only the magnitudes matched but also the direction.
        foreach (var row in _measured.FiniteDifferenceRows.Where(row => row.Row != _measured.PlusTokenId))
        {
            Assert.True(Math.Abs(row.Analytic) > EmbeddingLearningReachabilityFixture.NearZeroThreshold,
                $"EMBEDDING_REACHABILITY_DERIVATIVE_UNEXPECTEDLY_NEAR_ZERO:{row.Row}/{row.Column}");
            Assert.True(Math.Sign(row.Analytic) == Math.Sign(row.FiniteDifference),
                $"EMBEDDING_REACHABILITY_DERIVATIVE_SIGN_DIFFERS:{row.Row}/{row.Column}");
        }

        var worst = _measured.FiniteDifferenceRows.Max(row => row.RelativeError); // The worst relative divergence.
        Assert.True(worst < EmbeddingLearningReachabilityFixture.FiniteDifferenceRelativeTolerance,
            "EMBEDDING_REACHABILITY_DERIVATIVE_WORST_RELATIVE_AT_THRESHOLD:" + worst.ToString("R", CultureInfo.InvariantCulture));

        _output.WriteLine("Конечная разность: " + string.Join("; ", _measured.FiniteDifferenceRows.Select(row =>
            $"[{row.Row}/{row.Column}] аналитическая {row.Analytic.ToString("E3", CultureInfo.InvariantCulture)}, "
            + $"в лоб {row.FiniteDifference.ToString("E3", CultureInfo.InvariantCulture)}, "
            + $"относительно {row.RelativeError.ToString("F4", CultureInfo.InvariantCulture)}")));
    }

    // ── Retention for each row of the panel ───────────────────────────────────────

    /// <summary>
    /// The panel is read row by row, not as one number "how many are right". Before training
    /// both arms answer the same: training row T1 is right, T2 is wrong, exam
    /// E1 is wrong, exam E2 is right. After training the ablation arm repeats these
    /// answers token for token, because the table did not change. The native pass arm
    /// retains T1, does not learn T2, corrects E1 from "minus" to "plus" and at the same
    /// time spoils E2 from "minus" to "plus". The total remains two right out of four:
    /// the trivial constant answer "plus" gives exactly as many, so
    /// no gain in quality is claimed here.
    /// </summary>
    [Fact]
    public void PerRowRetention_HoldsT1_DoesNotLearnT2_FixesE1_BreaksE2_AtTheConstantPlusBaseline()
    {
        Assert.Equal(8, _measured.PanelBefore.Count); // Four rows for each arm.
        Assert.Equal(8, _measured.PanelAfter.Count); // And the same number after training.

        EmbeddingPanelRow Row(IReadOnlyList<EmbeddingPanelRow> rows, string arm, string id)
            => rows.Single(row => row.Arm == arm && row.Id == id); // One row of the panel by arm and name.

        var ablation = EmbeddingLearningReachabilityFixture.AblationArm; // The arm of the assigned ablation.
        var native = EmbeddingLearningReachabilityFixture.NativeArm; // The arm of the native backward pass.

        // Before training both arms read the same: their state is one and the same.
        foreach (var id in new[] { "T1", "T2", "E1", "E2" })
        {
            Assert.Equal(Row(_measured.PanelBefore, ablation, id).Answer, Row(_measured.PanelBefore, native, id).Answer);
            Assert.Equal(Row(_measured.PanelBefore, ablation, id).LogPlus, Row(_measured.PanelBefore, native, id).LogPlus);
            Assert.Equal(Row(_measured.PanelBefore, ablation, id).LogMinus, Row(_measured.PanelBefore, native, id).LogMinus);
        }

        // The initial state of the panel: two right answers out of four.
        Assert.Equal("+", Row(_measured.PanelBefore, native, "T1").Answer); // The training row is already right.
        Assert.Equal("+", Row(_measured.PanelBefore, native, "T2").Answer); // The second training row is wrong.
        Assert.Equal("-", Row(_measured.PanelBefore, native, "E1").Answer); // The first exam is wrong.
        Assert.Equal("-", Row(_measured.PanelBefore, native, "E2").Answer); // The second exam is right.
        Assert.Equal(2, _measured.PanelBefore.Count(row => row.Arm == native && row.Correct)); // Two out of four.

        // After the lessons the ablation arm answers exactly the same: a zero change of the table
        // cannot change either the answer or the confidence number.
        foreach (var id in new[] { "T1", "T2", "E1", "E2" })
        {
            Assert.Equal(Row(_measured.PanelBefore, ablation, id).Answer, Row(_measured.PanelAfter, ablation, id).Answer);
            Assert.Equal(Row(_measured.PanelBefore, ablation, id).LogPlus, Row(_measured.PanelAfter, ablation, id).LogPlus);
            Assert.Equal(Row(_measured.PanelBefore, ablation, id).LogMinus, Row(_measured.PanelAfter, ablation, id).LogMinus);
        }

        // The native pass arm: retention, an unlearned row, a correction and a spoiling.
        Assert.Equal("+", Row(_measured.PanelAfter, native, "T1").Answer); // T1 is retained.
        Assert.True(Row(_measured.PanelAfter, native, "T1").Correct); // And stayed right.
        Assert.Equal("+", Row(_measured.PanelAfter, native, "T2").Answer); // T2 was never learned.
        Assert.False(Row(_measured.PanelAfter, native, "T2").Correct); // Its right sign is "minus".
        Assert.Equal("+", Row(_measured.PanelAfter, native, "E1").Answer); // E1 is corrected from "minus" to "plus".
        Assert.True(Row(_measured.PanelAfter, native, "E1").Correct); // Now it is right.
        Assert.Equal("+", Row(_measured.PanelAfter, native, "E2").Answer); // E2 is spoiled from "minus" to "plus".
        Assert.False(Row(_measured.PanelAfter, native, "E2").Correct); // And became wrong.

        // The state really did move: the confidence numbers changed.
        Assert.NotEqual(Row(_measured.PanelBefore, native, "T1").LogPlus, Row(_measured.PanelAfter, native, "T1").LogPlus);

        // The total is the same as that of the trivial constant answer "plus".
        Assert.Equal(2, _measured.PanelAfter.Count(row => row.Arm == native && row.Correct)); // Two out of four.
        Assert.Equal(2, _measured.PanelAfter.Count(row => row.Arm == native && row.Gold == "+")); // The same number of "pluses".
        Assert.Equal(4, _measured.PanelAfter.Count(row => row.Arm == native && row.Answer == "+")); // It always answers "plus".

        _output.WriteLine("Панель после уроков (родной проход): " + string.Join("; ",
            _measured.PanelAfter.Where(row => row.Arm == native).Select(row =>
                $"{row.Id} ответ «{row.Answer}», верный «{row.Gold}», совпало {(row.Correct ? "да" : "нет")}")));
    }

    // ── Integrity of the frozen and reference state ───────────────────────────────

    /// <summary>
    /// The lessons changed only the permitted recipient: the frozen base of both
    /// arms and the immutable reference model stayed the same byte for byte after
    /// the whole preparation, including both control phases.
    /// </summary>
    [Fact]
    public void FrozenBaseAndReferenceModel_StayByteIdenticalThroughTheWholeFixture()
    {
        Assert.Equal(_measured.AblationArmFrozenBeforeSha256, _measured.AblationArmFrozenAfterSha256);
        Assert.Equal(_measured.NativeArmFrozenBeforeSha256, _measured.NativeArmFrozenAfterSha256);
        Assert.Equal(_measured.ReferenceBeforeSha256, _measured.ReferenceAfterSha256);
        Assert.Equal(_measured.AblationArmFrozenBeforeSha256, _measured.NativeArmFrozenBeforeSha256);
    }

    // ── The assigned dose is executed exactly ───────────────────────────────────

    /// <summary>
    /// The dose assigned by the plan is spent exactly: fifty-nine forward passes
    /// of the model, nine backward ones, three forward passes of the embedding layer alone,
    /// one backward pass of it, eight optimizer calls with zero
    /// effective changes in the ablation arm and four in the native pass arm,
    /// sixteen greedy outputs and not a single warm-up from scratch. Saving the new
    /// state did not add a single forward pass.
    /// </summary>
    [Fact]
    public void AssignedDoseIsSpentExactly_AndSavingTheNewStartAddsNoForward()
    {
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedModelForwards, _measured.ModelForwards);
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedModelBackwards, _measured.ModelBackwards);
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedLayerForwards, _measured.LayerForwards);
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedLayerBackwards, _measured.LayerBackwards);
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedOptimizerCalls, _measured.OptimizerCalls);
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedGenerations, _measured.Generations);
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedBootstrapRuns, _measured.BootstrapRuns);

        // The breakdown of the dose: eight training, sixteen scoring, sixteen
        // from the greedy outputs and nineteen control forward passes give exactly
        // fifty-nine; eight training and one control backward pass give nine.
        Assert.Equal(8, _measured.TrainForwards); // Training forward passes.
        Assert.Equal(8, _measured.TrainBackwards); // Training backward passes.
        Assert.Equal(16, _measured.ScoringForwards); // Separate scoring passes of the panel.
        Assert.Equal(16, _measured.GenerationForwards); // Each greedy output cost exactly one pass.
        Assert.Equal(19, _measured.ControlModelForwards); // One for the analytic gradient and eighteen by brute force.
        Assert.Equal(1, _measured.ControlModelBackwards); // One backward pass for the analytic gradient.
        Assert.Equal(
            _measured.TrainForwards + _measured.ScoringForwards + _measured.GenerationForwards + _measured.ControlModelForwards,
            _measured.ModelForwards); // The terms add up to exactly the declared sum.

        // The cost of each output is measured by the product counters, not taken on trust.
        Assert.All(_measured.PanelBefore, row => Assert.Equal(1, row.PrefillForwardCalls));
        Assert.All(_measured.PanelBefore, row => Assert.Equal(0, row.DecodeForwardCalls));
        Assert.All(_measured.PanelAfter, row => Assert.Equal(1, row.PrefillForwardCalls));
        Assert.All(_measured.PanelAfter, row => Assert.Equal(0, row.DecodeForwardCalls));

        // Saving the state is writing files, not a new run of the model.
        Assert.Equal(_measured.ModelForwardsBeforeSave, _measured.ModelForwards);

        _output.WriteLine(
            $"Доза: прямых проходов модели {_measured.ModelForwards}, обратных {_measured.ModelBackwards}, "
            + $"прямых проходов слоя {_measured.LayerForwards}, обратных слоя {_measured.LayerBackwards}, "
            + $"обращений к оптимизатору {_measured.OptimizerCalls}, выдач {_measured.Generations}, "
            + $"прогревов с нуля {_measured.BootstrapRuns}.");
    }

    // ── The saved state is written once and is verifiable ─────────────────────────

    /// <summary>
    /// The newly obtained state is saved once to the path assigned by the plan
    /// in its full composition: the weights, the optimizer moments, the state of the random
    /// number generator, the topology with the vocabulary and the settings, a separate supervised
    /// training counter and a verifiable manifest. The fingerprints of the manifest matched
    /// the actual bytes.
    /// </summary>
    [Fact]
    public void SavedTrainedStart_IsWrittenOnce_WithVerifiableManifest()
    {
        Assert.True(Directory.Exists(_measured.SavedStartDirectory),
            "EMBEDDING_REACHABILITY_SAVED_START_DIRECTORY_MISSING:" + _measured.SavedStartDirectory);
        Assert.EndsWith(Path.Combine("p11-embedding-r29", "v1"), _measured.SavedStartDirectory); // The path is assigned by the plan.

        var expected = new[]
        {
            "S1.weights.bin", "S1.optimizer.bin", "S1.rng.json",
            "topology.json", "supervised-step-counter.json", "manifest.json"
        }; // The full composition of the saved state.
        Assert.Equal(expected.OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            _measured.SavedStartFiles.Select(file => file.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray());
        Assert.All(_measured.SavedStartFiles, file => Assert.True(file.Bytes > 0,
            "EMBEDDING_REACHABILITY_SAVED_START_FILE_EMPTY:" + file.Name));
        Assert.True(_measured.SavedStartManifestMatchesBytes,
            "EMBEDDING_REACHABILITY_SAVED_START_MANIFEST_DIFFERS_FROM_BYTES");

        // The supervised training counter is written separately and is honestly bounded.
        using var counter = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(_measured.SavedStartDirectory, "supervised-step-counter.json")));
        Assert.Equal(
            _measured.SavedSupervisedStepsPerformed,
            counter.RootElement.GetProperty("supervised_steps_performed").GetInt32());
        Assert.Equal(
            new[] { "T1", "T2", "T1", "T2" },
            counter.RootElement.GetProperty("lesson_order").EnumerateArray()
                .Select(value => value.GetString()).ToArray());

        // The manifest names the original start from which this state was obtained.
        using var manifest = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(_measured.SavedStartDirectory, "manifest.json")));
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.StartWeightsSha256,
            manifest.RootElement.GetProperty("origin_weights_sha256").GetString());
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.DonorOptimizerStep,
            manifest.RootElement.GetProperty("origin_optimizer_step").GetInt32());

        _output.WriteLine($"Сохранено в {_measured.SavedStartDirectory} "
            + $"(записано этим прогоном: {(_measured.SavedStartWrittenByThisRun ? "да" : "нет, байты сверены")}): "
            + string.Join("; ", _measured.SavedStartFiles.Select(file => $"{file.Name} {file.Bytes} байт")));
    }

    // ── The link to the already saved evidence of the experiment ────────────────

    /// <summary>
    /// The live numbers of this preparation reproduce the already saved evidence
    /// of the eleventh experiment: the loss values of each lesson, the total change of
    /// the table, the composition of the rows, the oracle's result, both derivatives at all nine
    /// coordinates and the panel answers. The expectations are taken from the saved file, not
    /// from what the new code gave out.
    /// </summary>
    [Fact]
    public void LiveRunReproducesSavedExperimentEvidence()
    {
        var attempt = EmbeddingLearningReachabilityFixture.SavedAttemptDirectory(); // The folder of the saved attempt.
        using var arms = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(attempt, "arms.json"))); // The arms and the controls.
        using var metrics = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(attempt, "metrics.json"))); // The metrics.

        // The loss values of all eight lessons matched the saved ones.
        var savedSteps = arms.RootElement.GetProperty("steps").EnumerateArray().Select(step => new
        {
            Arm = step.GetProperty("Arm").GetString()!, // Which arm.
            Index = step.GetProperty("Index").GetInt32(), // Which lesson in order.
            Lesson = step.GetProperty("RowId").GetString()!, // Which training row.
            Loss = step.GetProperty("Loss").GetDouble(), // The loss value of the lesson.
            Changed = step.GetProperty("ChangedCoordinates").GetInt32() // How many numbers the lesson moved.
        }).ToArray();
        Assert.Equal(_measured.Lessons.Count, savedSteps.Length); // The composition of the lessons must match.
        foreach (var savedStep in savedSteps)
        {
            var live = _measured.Lessons.Single(lesson => lesson.Arm == savedStep.Arm && lesson.Index == savedStep.Index);
            Assert.Equal(savedStep.Lesson, live.LessonId); // The same training row in the same place.
            Assert.Equal(savedStep.Loss, live.Loss, 6); // The same loss value.
            Assert.Equal(savedStep.Changed, live.ChangedCoordinates); // The same count of moved numbers.
        }

        // The total change of the table and the composition of the changed rows matched.
        var savedTotals = arms.RootElement.GetProperty("totals"); // The totals of both arms.
        Assert.Equal(
            savedTotals.GetProperty("arm_a").GetProperty("ChangedCoordinates").GetInt32(),
            _measured.AblationArmDelta.ChangedCoordinates);
        Assert.Equal(
            savedTotals.GetProperty("arm_b").GetProperty("ChangedCoordinates").GetInt32(),
            _measured.NativeArmDelta.ChangedCoordinates);
        Assert.Equal(
            savedTotals.GetProperty("arm_b").GetProperty("ChangedRows").EnumerateArray()
                .Select(value => value.GetInt32()).ToArray(),
            _measured.NativeArmDelta.ChangedRows);

        // The independent addition oracle gave the same numbers.
        var savedOracle = arms.RootElement.GetProperty("oracle").GetProperty("result"); // The outcome of the oracle.
        Assert.Equal(savedOracle.GetProperty("MismatchedCoordinates").GetInt32(), _measured.OracleMismatchedCoordinates);
        Assert.Equal(savedOracle.GetProperty("RepeatedIdRows").GetInt32(), _measured.OracleRepeatedIdRows);
        Assert.Equal(savedOracle.GetProperty("ActualNonZeroRows").GetInt32(), _measured.OracleActualNonZeroRows);

        // The thresholds of the brute-force control matched those that stood in the experiment's run.
        var savedDifference = arms.RootElement.GetProperty("finite_difference"); // The section of the brute-force control.
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.FiniteDifferenceEpsilon,
            savedDifference.GetProperty("epsilon").GetDouble());
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.FiniteDifferenceRelativeTolerance,
            savedDifference.GetProperty("own_tolerance").GetProperty("relative").GetDouble());
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.FiniteDifferenceAbsoluteTolerance,
            savedDifference.GetProperty("own_tolerance").GetProperty("absolute").GetDouble());

        // Both derivatives at all nine coordinates are reproduced.
        var savedCoordinates = savedDifference.GetProperty("coordinates").EnumerateArray().Select(row => new
        {
            Row = row.GetProperty("Row").GetInt32(), // The row of the table.
            Column = row.GetProperty("Column").GetInt32(), // The column of the row.
            Analytic = row.GetProperty("Analytic").GetDouble(), // The analytic derivative.
            Numeric = row.GetProperty("Numeric").GetDouble() // The finite difference.
        }).ToArray();
        Assert.Equal(_measured.FiniteDifferenceRows.Count, savedCoordinates.Length); // The composition of the coordinates matched.
        foreach (var savedRow in savedCoordinates)
        {
            var live = _measured.FiniteDifferenceRows.Single(row => row.Row == savedRow.Row && row.Column == savedRow.Column);
            Assert.Equal(savedRow.Analytic, live.Analytic, 6); // The analytic derivative is reproduced.
            Assert.Equal(savedRow.Numeric, live.FiniteDifference, 6); // And so is the finite difference.
        }

        // The panel answers after training matched row by row for both arms.
        var savedPanelAfter = metrics.RootElement.GetProperty("panel").GetProperty("after").EnumerateArray().Select(row => new
        {
            State = row.GetProperty("State").GetString()!, // A string of the form "B:после" ("B:after").
            Id = row.GetProperty("Id").GetString()!, // The name of the panel row.
            Answer = row.GetProperty("GreedyText").GetString()! // The greedy answer of the model.
        }).ToArray();
        Assert.Equal(_measured.PanelAfter.Count, savedPanelAfter.Length); // The composition of the panel matched.
        foreach (var savedRow in savedPanelAfter)
        {
            var arm = savedRow.State.Split(':')[0]; // The name of the arm from the saved state string.
            var live = _measured.PanelAfter.Single(row => row.Arm == arm && row.Id == savedRow.Id);
            Assert.Equal(savedRow.Answer, live.Answer); // The same answer on the same row of the same arm.
        }

        _output.WriteLine("Живой прогон воспроизвёл сохранённые доказательства опыта: "
            + $"{savedSteps.Length} уроков, {savedCoordinates.Length} координат производной, "
            + $"{savedPanelAfter.Length} ответов панели.");
    }

    // ── The boundary of the conclusion is recorded in code, not only in the report text ──

    /// <summary>
    /// This coverage checks one model profile, one set of lessons and exams,
    /// one trained start and nine coordinates fixed in advance. It does not
    /// prove all the coordinates of the table, a multi-token answer mask or other
    /// subject domains, and it claims no gain in quality. A cold
    /// restoration of the saved state is a separate future check with
    /// its own budget, and it is not hidden in these fifty-nine model calls.
    /// </summary>
    [Fact]
    public void EvidenceBoundary_IsOneProfileOneLessonSetOneStartAndNinePinnedCoordinates()
    {
        Assert.Equal(9, _measured.FiniteDifferenceRows.Count); // Nine coordinates out of 16384 are checked.
        Assert.Equal(16384, _measured.TableCoordinates); // The total count of numbers in the embedding table.
        Assert.Equal(17, _measured.ReachableRows.Count); // The lessons reach only seventeen rows.
        Assert.All(_measured.PanelAfter, row => Assert.Equal(1, row.Answer.Length)); // The answer is exactly one token.
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.LessonsPerArm * 2,
            _measured.Lessons.Count); // Eight lessons in total: four per arm, one start.

        // The start is that very same verified trained one, not a new base.
        Assert.Equal(
            EmbeddingLearningReachabilityFixture.StartWeightsSha256,
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(
                EmbeddingLearningReachabilityFixture.SharedLearnedStartDirectory(), "S0.weights.bin"))))
                .ToLowerInvariant());

        // There is no cold restoration here: the saved weights were not loaded again.
        Assert.Equal(EmbeddingLearningReachabilityFixture.PlannedModelForwards, _measured.ModelForwards);

        _output.WriteLine(
            "Граница вывода: один профиль, один набор уроков, один обученный старт, девять закреплённых "
            + "координат из 16384. Не доказаны все координаты, многознаковая маска ответа и другие "
            + "предметные области. Два верных ответа из четырёх объясняются постоянным ответом знаком "
            + "«плюс», поэтому прирост качества не заявляется. Холодное восстановление сохранённого "
            + "состояния — отдельная проверка со своим бюджетом.");
    }
}
