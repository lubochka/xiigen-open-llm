// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Regression coverage of the derivative of native preference training
// (the second half of the work item "accuracy of derived numbers", number 29-D1
// in repair plan 88 from the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments).
//
// What is checked here, in human terms. The model is taught to prefer the right
// answer to the wrong one: it is shown a pair "good answer / bad answer", and
// a single step moves the weights towards the good one. For such a step to make any
// sense at all, the size and the direction of the shift that the training code derives
// analytically must match the same value computed by brute force:
// we change one weight by a tiny amount up and down, compute the
// loss twice and divide the difference in half. The tenth experiment measured this once; here
// the same thing becomes a permanent check of code that already works.
//
// How this differs from simply repeating the experiment. The check calls
// the REAL native preference training path: the product adapter
// recipient, the product execution profile, the product trainer and its
// only StepVector. The loss value for the finite difference is computed by the very
// same product formulas, taken by reflection straight from the trainer, not
// by a copy of them: if a formula is changed, both the reference and the checked number will shift,
// and the discrepancy will become visible.
//
// Where the expected numbers come from. From the already saved comparison file
// experiments-v2/RP01-MICRO/P1001/results/attempt-0001/derivative-comparison.json
// and from the accepted correction audit-correction-r29. The numbers of the new code do not
// become expectations: the saved fields are additionally recomputed here, independently, from
// the source values of the same row.
//
// What this coverage does NOT prove. Two coordinates fixed in advance are checked
// on one training row of one profile at three values of the perturbation
// step. This is not a law about all coordinates, not a check of a multi-token
// answer mask, not a check of other subject domains and not a new
// product algorithm. Two right answers out of four are retention, not
// a gain in quality: the trivial answer "plus" always gives exactly the same number.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using P1001Experiment;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

/// <summary>One comparison of the analytic derivative with an independent finite difference.</summary>
/// <param name="Coordinate">The short name of the coordinate: the query projection or the value projection.</param>
/// <param name="BindingKey">The binding name of this coordinate in the checkpoint.</param>
/// <param name="Epsilon">The perturbation step at which the finite difference was taken.</param>
/// <param name="AnalyticDerivative">The derivative of the loss value taken from the real step.</param>
/// <param name="FiniteDifference">The independent central finite difference of the same value.</param>
/// <param name="AbsoluteError">The absolute error of the agreement of the two methods.</param>
/// <param name="RelativeError">The relative error of the agreement of the two methods.</param>
/// <param name="NearZeroFiniteDifference">The flag of a near-zero finite difference.</param>
/// <param name="MarginSymmetry">Half the sum of the preference margins under a symmetric perturbation.</param>
public sealed record ComposedGradientRow(
    string Coordinate,
    string BindingKey,
    double Epsilon,
    double AnalyticDerivative,
    double FiniteDifference,
    double AbsoluteError,
    double RelativeError,
    bool NearZeroFiniteDifference,
    double MarginSymmetry);

/// <summary>One coordinate fixed in advance and both reconstructions of its derivative.</summary>
/// <param name="Coordinate">The short name of the coordinate.</param>
/// <param name="BindingKey">The binding name of this coordinate in the checkpoint.</param>
/// <param name="FirstMoment">The first moment of the optimizer after the single update.</param>
/// <param name="SecondMoment">The second moment of the optimizer after the single update.</param>
/// <param name="DerivativeAsAppliedByOptimizer">The derivative together with the contribution multiplier.</param>
/// <param name="AnalyticDerivative">The same derivative after the multiplier has been removed once.</param>
/// <param name="MagnitudeFromSecondMoment">The magnitude of the derivative reconstructed from the second moment.</param>
public sealed record ComposedGradientCoordinate(
    string Coordinate,
    string BindingKey,
    float FirstMoment,
    float SecondMoment,
    double DerivativeAsAppliedByOptimizer,
    double AnalyticDerivative,
    double MagnitudeFromSecondMoment);

/// <summary>One reading of the panel: what was asked, what was answered and how confidently.</summary>
/// <param name="Id">The short name of the panel row.</param>
/// <param name="Gold">The right answer, computed from the prompt itself.</param>
/// <param name="Answer">The greedy answer of the model, one token.</param>
/// <param name="Correct">Whether the answer matched the right one.</param>
/// <param name="LogPlus">The log probability of the plus token.</param>
/// <param name="LogMinus">The log probability of the minus token.</param>
public sealed record ComposedPanelRow(
    string Id, string Gold, string Answer, bool Correct, double LogPlus, double LogMinus);

/// <summary>
/// Shared preparation: one real preference training step from the verified
/// trained start and an independent finite difference of the same loss value.
/// The preparation is performed exactly once for the whole test class, so
/// the assigned dose of model calls is spent once, not on every fact.
/// </summary>
public sealed class ComposedDpoGradientFixture : IDisposable
{
    // ── Passport identifiers of the verified trained start ──────────────────────
    /// <summary>The fingerprint of the start weights, named by the experiment passport and by the bundle manifest.</summary>
    public const string StartWeightsSha256 =
        "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";

    /// <summary>The step counter of the donor optimizer of supervised training: provenance, not a dose.</summary>
    private const int DonorOptimizerStep = 400;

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

    // ── Panel reading settings fixed by the experiment ──────────────────────────
    /// <summary>The output seed; at zero temperature it does not affect the choice of the token.</summary>
    private const int ReadoutSeed = 20261027;

    /// <summary>Exactly one answer token, as the experiment passport requires.</summary>
    private const int ReadoutMaxNewTokens = 1;

    /// <summary>Greedy output: randomness takes no part in the choice of the token.</summary>
    private const float ReadoutTemperature = 0f;

    /// <summary>The cut-off by the number of candidates is switched off.</summary>
    private const int ReadoutTopK = 0;

    /// <summary>The cut-off by the total probability is switched off.</summary>
    private const float ReadoutTopP = 1f;

    // ── Agreement tolerances fixed by the experiment passport ───────────────────
    /// <summary>The maximum absolute error of the agreement of the two methods.</summary>
    public const double MaxAbsoluteTolerance = 1e-4;

    /// <summary>The maximum relative error of the agreement of the two methods.</summary>
    public const double MaxRelativeTolerance = 1e-2;

    /// <summary>The threshold below which a finite difference is considered near-zero.</summary>
    public const double NearZeroThreshold = 1e-6;

    /// <summary>Three values of the perturbation step: the original scale of the experiment.</summary>
    public static readonly double[] Epsilons = [1e-3, 3e-3, 1e-2];

    // ── The assigned budget: executed exactly, without hidden extra calls ───────
    /// <summary>The assigned number of forward passes of the model.</summary>
    public const int PlannedModelForwards = 36;

    /// <summary>The assigned number of backward passes.</summary>
    public const int PlannedBackwards = 4;

    /// <summary>The assigned number of optimizer updates.</summary>
    public const int PlannedUpdates = 1;

    /// <summary>The assigned number of greedy outputs of the panel.</summary>
    public const int PlannedGenerations = 8;

    /// <summary>The assigned number of loss value computations by finite difference.</summary>
    public const int PlannedFiniteDifferenceEvaluations = 12;

    /// <summary>The assigned number of warm-up runs: zero, the start is taken already trained.</summary>
    public const int PlannedBootstrapRuns = 0;

    // ── Narrow reflection access to the real product formulas ───────────────────
    // No copy of the formulas is brought into the test: the product members themselves are taken,
    // so a change of a formula shifts both the reference and the checked number.

    /// <summary>The real product sum of the log probabilities of the answer.</summary>
    private static readonly MethodInfo ProductComputeTargetLogProbs =
        typeof(DpoTrainer).GetMethod("ComputeTargetLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("COMPOSED_DPO_GRADIENT_PRODUCT_LOGPROBS_MISSING");

    /// <summary>The real product exact loss value and its derivative with respect to the margin.</summary>
    private static readonly MethodInfo ProductExactObjective =
        typeof(DpoTrainer).GetMethod("ExactObjective", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("COMPOSED_DPO_GRADIENT_PRODUCT_OBJECTIVE_MISSING");

    /// <summary>The real product contribution strength of a training vector.</summary>
    private static readonly MethodInfo ProductVectorSignal =
        typeof(DpoTrainer).GetMethod("VectorSignal", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("COMPOSED_DPO_GRADIENT_PRODUCT_VECTOR_SIGNAL_MISSING");

    /// <summary>The real product coefficient of the strength of divergence from the reference.</summary>
    private static readonly float ProductBeta =
        (float)(typeof(DpoTrainer).GetField("Beta", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingFieldException("COMPOSED_DPO_GRADIENT_PRODUCT_BETA_MISSING")).GetRawConstantValue()!;

    /// <summary>The temporary directory of the trainer: this is where the checkpoints of the step land.</summary>
    private readonly string _checkpointRoot =
        Path.Combine(Path.GetTempPath(), $"composed-dpo-gradient-{Guid.NewGuid():N}");

    // ── Counters of the actual work ─────────────────────────────────────────────
    /// <summary>The actual forward passes of the model, of all kinds.</summary>
    public int ModelForwards { get; private set; }

    /// <summary>The actual backward passes: the training ones inside the step and the control ones.</summary>
    public int Backwards { get; private set; }

    /// <summary>The optimizer updates actually applied.</summary>
    public int Updates { get; private set; }

    /// <summary>The actual greedy outputs of the panel: they are also what gives the forward passes of the panel.</summary>
    public int Generations { get; private set; }

    /// <summary>The actual computations of the loss value by finite difference.</summary>
    public int FiniteDifferenceEvaluations { get; private set; }

    /// <summary>The actual warm-up runs: training from scratch is not performed here.</summary>
    public int BootstrapRuns => 0;

    // ── The measured result of the shared preparation ───────────────────────────
    /// <summary>Six comparisons: two coordinates at three values of the perturbation step.</summary>
    public IReadOnlyList<ComposedGradientRow> Rows { get; }

    /// <summary>Two coordinates and both reconstructions of their derivative.</summary>
    public IReadOnlyList<ComposedGradientCoordinate> Coordinates { get; }

    /// <summary>The panel of four readings before the real step.</summary>
    public IReadOnlyList<ComposedPanelRow> PanelBefore { get; }

    /// <summary>The panel of four readings after the real step.</summary>
    public IReadOnlyList<ComposedPanelRow> PanelAfter { get; }

    /// <summary>The contribution strength of the training vector, computed by the product formula.</summary>
    public float VectorSignal { get; }

    /// <summary>The normalised weight of the only pair in the set of this step.</summary>
    public float VectorWeight { get; }

    /// <summary>The overall multiplier of the derivative: the weight of the pair times the contribution strength.</summary>
    public float ScaledWeight { get; }

    /// <summary>The first moment coefficient of the real preference optimizer.</summary>
    public float Beta1 { get; }

    /// <summary>The second moment coefficient of the real preference optimizer.</summary>
    public float Beta2 { get; }

    /// <summary>The step counter of the optimizer before the real step: it must be zero.</summary>
    public int OptimizerStepBefore { get; }

    /// <summary>The step counter of the optimizer after the real step: it must become one.</summary>
    public int OptimizerStepAfter { get; }

    /// <summary>The identifier of the exact loss function, returned from the real step.</summary>
    public string? ObjectiveVersion { get; }

    /// <summary>The fingerprint of the frozen base of the trained model before the step.</summary>
    public string FrozenBeforeSha256 { get; }

    /// <summary>The fingerprint of the same frozen base after the whole run.</summary>
    public string FrozenAfterSha256 { get; }

    /// <summary>The fingerprint of the reference model before the step.</summary>
    public string ReferenceBeforeSha256 { get; }

    /// <summary>The fingerprint of the reference model after the whole run.</summary>
    public string ReferenceAfterSha256 { get; }

    /// <summary>The fingerprint of the trainable adapters before the step.</summary>
    public string AdaptersBeforeSha256 { get; }

    /// <summary>The fingerprint of the trainable adapters after the step.</summary>
    public string AdaptersAfterSha256 { get; }

    /// <summary>The state of the trained model did not change while the panel was being read before the step.</summary>
    public bool BeforePanelStateStable { get; }

    /// <summary>The state of the trained model did not change while the panel was being read after the step.</summary>
    public bool AfterPanelStateStable { get; }

    /// <summary>How many trainable arrays were changed by the control zero upstream gradient.</summary>
    public int ZeroUpstreamChangedArrays { get; }

    /// <summary>The largest change of a single gradient number with a zero upstream gradient.</summary>
    public double ZeroUpstreamMaxAbsoluteChange { get; }

    /// <summary>How many times the untouched coordinates matched exactly after restoration.</summary>
    public int RestoredExactlyCount { get; }

    /// <summary>The path of the verified trained start from which this check began.</summary>
    public string StartBundleDirectory { get; }

    /// <summary>Perform the shared preparation: one real step and an independent finite difference.</summary>
    public ComposedDpoGradientFixture()
    {
        // ── 1. The verified trained start is identified by its fingerprint, not by the file name ──
        StartBundleDirectory = SharedLearnedStartDirectory(); // The folder of the verified trained start.
        var weightsPath = Path.Combine(StartBundleDirectory, "S0.weights.bin"); // The file of the saved start weights.
        var actualWeightsSha = Sha256(File.ReadAllBytes(weightsPath)); // The fingerprint of the actual bytes of the weights.
        if (actualWeightsSha != StartWeightsSha256) // A different fingerprint means a different start, not the same check.
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_START_WEIGHTS_SHA:" + actualWeightsSha);

        // The bundle manifest must name the same fingerprint: otherwise the bundle itself is inconsistent.
        using (var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(StartBundleDirectory, "bundle.json"))))
        {
            var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
                .Single(file => file.GetProperty("name").GetString() == "S0.weights.bin")
                .GetProperty("sha256").GetString(); // The fingerprint of the weights recorded by the bundle manifest.
            if (declared != StartWeightsSha256) // The manifest and the passport must name one and the same thing.
                throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_BUNDLE_SHA:" + declared);
        }

        // ── 2. The numeric settings of the model are read from the bundle's generation description ──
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

        // ── 3. The vocabulary: the very same byte-level adapter the experiment read with ──
        var tokenizer = BpeTokenizer.Load(Path.Combine(
            RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P1001", "src", "byte-identity-tokenizer.json"));
        if (tokenizer.VocabSize != config.VocabSize) // The width of the vocabulary must match the model.
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        var plusTokenId = tokenizer.Encode("+").Single(); // The id of the plus token: the answer is exactly one token.
        var minusTokenId = tokenizer.Encode("-").Single(); // The id of the minus token: the answer is exactly one token.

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
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_DONOR_ROWS"); // The donor must give exactly two rows.

        // The reading panel: two training rows and two exam rows; the right answer is computed from the prompt.
        var panel = new[]
        {
            (Id: "T1", Prompt: donorRows[0].Prompt, Gold: GoldFromPrompt(donorRows[0].Prompt)), // The training row of the step.
            (Id: "T2", Prompt: donorRows[1].Prompt, Gold: GoldFromPrompt(donorRows[1].Prompt)), // The second training row.
            (Id: "E1", Prompt: "C# result sign: 8-3 =", Gold: GoldFromPrompt("C# result sign: 8-3 =")), // The first exam.
            (Id: "E2", Prompt: "C# result sign: 3-8 =", Gold: GoldFromPrompt("C# result sign: 3-8 =")) // The second exam.
        };
        if (donorRows[0].Answer != panel[0].Gold || donorRows[1].Answer != panel[1].Gold)
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_GOLD_DIFFERS_FROM_DONOR"); // The reference answer must match the donor.

        // ── 5. Restoring the verified trained start: the policy and the reference ───
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapter settings of the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(StartBundleDirectory, "S0.rng.json")))
            ?? throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_RANDOM_STATE_UNREADABLE"); // The generator snapshot of the bundle.
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of snapshot identifiers.

        LlmModel BuildModel() // The same assembly for the policy, the reference and all the finite difference copies.
        {
            LlmModel built; // The model is declared outside the seed block so that it lives on after it.
            using (Initializers.UseDeterministicSeed(BaseSeed)) built = new LlmModel(config); // The base, with the same seed as the bundle.
            LoraApplicator.ApplySeeded(built, lora, AdapterSeed, AdapterStream); // The adapters, with the same seed and stream.
            built.LoadCheckpoint(Path.Combine(StartBundleDirectory, "S0.weights.bin")); // The trained start weights are laid on top.
            built.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check.
            return built; // A ready copy of the verified trained start.
        }

        var policy = BuildModel(); // The trained model of this check.
        var reference = BuildModel(); // An immutable reference model with the same start weights.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is never trained.

        var adapters = Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => lora.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray(); // All the attached query and value adapters of the trained model.
        var bindings = AdapterBindings(policy, adapters); // The named bindings of the adapters in a fixed order.
        var trainableParameters = policy.Parameters().Where(parameter => parameter.Value.RequiresGrad).ToArray(); // The trainable arrays.
        var frozenParameters = policy.Parameters().Where(parameter => !parameter.Value.RequiresGrad).ToArray(); // The frozen base.
        if (trainableParameters.Length == 0 || frozenParameters.Length == 0)
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_NO_TRAINABLE_SPLIT"); // Without both sets the check is meaningless.

        // The donor optimizer of supervised training remains provenance and is NOT imported.
        var donorOptimizer = AdamWPortableState.FromBytes(
            File.ReadAllBytes(Path.Combine(StartBundleDirectory, "S0.optimizer.bin")))
            ?? throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_DONOR_OPTIMIZER_UNREADABLE"); // The donor moments.
        if (donorOptimizer.Step != DonorOptimizerStep) // The passport named the donor step counter 400.
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_DONOR_STEP:" + donorOptimizer.Step);

        FrozenBeforeSha256 = ParametersSha256(frozenParameters); // The fingerprint of the frozen base before the step.
        ReferenceBeforeSha256 = ParametersSha256(reference.Parameters()); // The fingerprint of the reference model before the step.
        AdaptersBeforeSha256 = ParametersSha256(bindings.Select(binding => binding.Parameter)); // The fingerprint of the adapters before the step.
        var trainableBeforeSha = ParametersSha256(trainableParameters); // The fingerprint of the trainable arrays before the step.
        var rngBeforeSha = Sha256Text(JsonSerializer.Serialize(policy.CaptureRandomState(topologySha, loraSha, 0))); // The generator before the step.

        // ── 6. The panel BEFORE the step: four greedy outputs, one forward pass each ──
        ComposedPanelRow ReadRow(string id, string prompt, string gold)
        {
            var generator = new TextGenerator(policy, tokenizer); // The product generator on the current state.
            var produced = generator.GenerateWithFirstDecision(
                prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The same product output path plus a capture of the decision numbers.
            var forwards = produced.PrefillForwardCalls + produced.DecodeForwardCalls; // How many forward passes the reading cost.
            ModelForwards += forwards; // The forward passes of the panel are included in the total count.
            Generations++; // One greedy output: it is not added to the forward passes a second time.
            var logSoftmax = LogSoftmax(produced.Decision.Logits); // The log probabilities of all the tokens of the vocabulary.
            return new ComposedPanelRow(
                id, // The short name of the panel row.
                gold, // The right answer, computed from the prompt itself.
                produced.Receipt.Text, // The greedy answer, decoded by the real tokenizer.
                string.Equals(produced.Receipt.Text, gold, StringComparison.Ordinal), // Whether the answer matched the right one.
                logSoftmax[plusTokenId], // The confidence in the plus token.
                logSoftmax[minusTokenId]); // The confidence in the minus token.
        }

        PanelBefore = panel.Select(row => ReadRow(row.Id, row.Prompt, row.Gold)).ToArray(); // The panel before the step.
        BeforePanelStateStable = trainableBeforeSha == ParametersSha256(trainableParameters)
            && FrozenBeforeSha256 == ParametersSha256(frozenParameters)
            && AdaptersBeforeSha256 == ParametersSha256(bindings.Select(binding => binding.Parameter))
            && rngBeforeSha == Sha256Text(JsonSerializer.Serialize(policy.CaptureRandomState(topologySha, loraSha, 0)));

        // The scores of the frozen reference for the training row are taken from this same reading,
        // once: the reference received the same start weights as the policy, and the answer takes
        // exactly one token, so the sum of the log probabilities of the answer equals
        // the log probability of that token on the same prompt. That is why no additional
        // forward passes of the reference are performed in the finite difference.
        var t1Before = PanelBefore.Single(row => row.Id == "T1"); // The reading of the training row before the step.
        var referenceChosenLogP = (float)t1Before.LogPlus; // The reference score for the preferred answer.
        var referenceRejectedLogP = (float)t1Before.LogMinus; // The reference score for the rejected answer.

        // ── 7. The real product preparation of an exact preference pair ─────────────
        var preferences = new[]
        {
            new LogicalDpoPreferenceExample(donorRows[0].Prompt, donorRows[0].Answer, donorRows[1].Answer)
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator, // The preferred side is a donor row.
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator // The rejected side is also a donor row.
            }
        };
        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The standard preparation of an exact batch.
        if (!prepared.IsSuccess || prepared.Value is null || prepared.Value.Count != 1)
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_PREPARE_REFUSED:" + prepared.ErrorCode); // There is exactly one pair.
        var vectorBatch = prepared.Value[0]; // The only batch of the training vector of this step.
        var batch = vectorBatch.Batch; // The batch of the preference pair itself.
        if (batch.ExactMaterial is null || batch.MaterialVersion != DpoExactPairMaterial.Version)
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_MATERIAL_NOT_EXACT:" + batch.MaterialVersion);
        var chosenResponseMask = batch.ChosenResponseMask
            ?? throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_CHOSEN_RESPONSE_MASK_MISSING"); // The answer mask.
        var rejectedResponseMask = batch.RejectedResponseMask
            ?? throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_REJECTED_RESPONSE_MASK_MISSING"); // The answer mask.
        if (chosenResponseMask.Data.Count(value => value != 0f) != 1
            || rejectedResponseMask.Data.Count(value => value != 0f) != 1)
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_RESPONSE_MASK_UNEXPECTED"); // The answer is exactly one token.

        // ── 8. The real product recipient, profile and preference trainer ───────────
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora); // The real recipient of the changes.
        var profile = DpoExecutionProfile.Capture(batch, recipient.Bindings); // The real execution profile.
        var trainer = DpoTrainer.CreateForProjectLora(
            policy, reference, _checkpointRoot, DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient, profile, null, null,
            step => policy.CaptureRandomState(topologySha, loraSha, step), // A generator snapshot taken the product way.
            state => policy.RestoreRandomState(state, randomIdentity), // The generator is restored the product way.
            2); // The capacity of the reference answer memory, fixed by this experiment.

        var optimizerSettings = trainer.OptimizerSettings; // The actual settings of the preference optimizer.
        Beta1 = optimizerSettings.Beta1; // The first moment coefficient is taken from the trainer itself.
        Beta2 = optimizerSettings.Beta2; // The second moment coefficient is taken from the trainer itself.
        OptimizerStepBefore = trainer.ExportOptimizerState().Step; // The step counter before the real step.

        VectorSignal = (float)ProductVectorSignal.Invoke(null, [vectorBatch.TeachingVector])!; // The contribution strength by the product formula.
        VectorWeight = Math.Max(0.01f, vectorBatch.Weight) / Math.Max(1e-6f, Math.Max(0.01f, vectorBatch.Weight)); // The weight of the pair.
        ScaledWeight = VectorWeight * VectorSignal; // This is exactly the number by which the trainer multiplies the derivative.

        // ── 9. The only real preference training step ───────────────────────────────
        var timing = new DpoStepVectorTiming(); // Observation of the step phases: actual calls, not assumptions.
        var metrics = trainer.StepVector([vectorBatch], 1, timing); // The REAL step: two loss arms, two backward passes, one update.
        var timingSnapshot = timing.Snapshot(); // The actual counters of the step phases from the product observer.
        ModelForwards += (int)(timingSnapshot.ReferenceForward.CompletedCalls + timingSnapshot.PolicyForward.CompletedCalls);
        Backwards += (int)timingSnapshot.Backward.CompletedCalls; // The training backward passes of the step itself.
        Updates++; // The single optimizer update has been applied.
        ObjectiveVersion = metrics.ObjectiveVersion; // The identifier of the exact loss function, from the step itself.

        var optimizerAfterStep = trainer.ExportOptimizerState(); // The optimizer moments after the step.
        OptimizerStepAfter = optimizerAfterStep.Step; // The step counter after the real step.
        AdaptersAfterSha256 = ParametersSha256(bindings.Select(binding => binding.Parameter)); // The fingerprint of the adapters after the step.

        // ── 10. Reconstructing the derivative from the moments of a fresh optimizer ──
        // A fresh preference optimizer starts with zero moments, so after
        // exactly one update the first moment equals (1 - beta1) * derivative, and the
        // second equals (1 - beta2) * derivative squared. This gives an exact
        // reconstruction of the derivative and an independent reconstruction of its magnitude.
        Coordinates = new[] { "q_proj", "v_proj" }
            .Select(target =>
            {
                var adapter = (LoraLinear)policy.GetAttachedProjectionAdapter(0, target)!; // The adapter of the first layer.
                var parameter = adapter.AdapterParameters.Single(entry => entry.Suffix == "lora_b").Parameter; // Matrix B.
                var binding = recipient.Bindings.Single(item => ReferenceEquals(item.Parameter, parameter)); // Its binding.
                var entryState = optimizerAfterStep.Entries.Single(item => item.Key == binding.Key); // Its moments after the step.
                var firstMoment = entryState.FirstMoment[0]; // The first moment of coordinate zero.
                var secondMoment = entryState.SecondMoment[0]; // The second moment of coordinate zero.
                var applied = RecoverAppliedDerivative(firstMoment, Beta1); // The derivative together with the contribution multiplier.
                var magnitude = Math.Sqrt(Math.Max(0d, secondMoment / (1f - Beta2))) / ScaledWeight; // The magnitude from the second moment.
                return new ComposedGradientCoordinate(
                    target, binding.Key, firstMoment, secondMoment, applied, applied / ScaledWeight, magnitude);
            })
            .ToArray();

        // ── 11. The panel AFTER the step: four readings of the same kind on the changed state ─
        var trainableAfterStartSha = ParametersSha256(trainableParameters); // The trainable arrays before the readings.
        var frozenAfterStartSha = ParametersSha256(frozenParameters); // The frozen base before the readings.
        var adaptersAfterStartSha = ParametersSha256(bindings.Select(binding => binding.Parameter)); // The adapters before the readings.
        PanelAfter = panel.Select(row => ReadRow(row.Id, row.Prompt, row.Gold)).ToArray(); // The panel after the step.
        AfterPanelStateStable = trainableAfterStartSha == ParametersSha256(trainableParameters)
            && frozenAfterStartSha == ParametersSha256(frozenParameters)
            && adaptersAfterStartSha == ParametersSha256(bindings.Select(binding => binding.Parameter));

        // ── 12. An independent central finite difference on fresh copies of the start ──
        // Each computation takes its own copy of the verified trained start,
        // moves exactly one coordinate and computes the same loss value with the same
        // product formulas. The optimizer is not called here, and the executed graph
        // of the real step is not touched.
        var chosenIds = batch.ChosenIds; // The token ids of the preferred side.
        var rejectedIds = batch.RejectedIds; // The token ids of the rejected side.
        var referenceCloneSha = ParametersSha256(BuildModel().Parameters()); // The fingerprint of an untouched copy of the start.
        var losses = new Dictionary<(string Target, double Epsilon, int Sign), (float Loss, float Margin)>(); // The loss values.
        var zeroUpstreamDone = false; // The zero upstream gradient control is performed once.
        var zeroUpstreamChanged = -1; // How many arrays the zero upstream gradient changed.
        var zeroUpstreamMaxChange = -1d; // The largest change of a single gradient number.
        var restoredExactly = 0; // How many times the untouched coordinates matched exactly after restoration.

        foreach (var coordinate in Coordinates) // Both coordinates fixed in advance.
        {
            foreach (var epsilon in Epsilons) // Three values of the perturbation step.
            {
                foreach (var sign in new[] { +1, -1 }) // A perturbation up and down from the original value.
                {
                    var clone = BuildModel(); // An independent copy of the start for each computation.
                    var cloneAdapter = (LoraLinear)clone.GetAttachedProjectionAdapter(0, coordinate.Coordinate)!; // The same adapter.
                    var cloneParameter = cloneAdapter.AdapterParameters.Single(entry => entry.Suffix == "lora_b").Parameter; // Matrix B.
                    var original = cloneParameter.Value.Data[0]; // The original value of the perturbed coordinate.
                    cloneParameter.Value.Data[0] = (float)(original + sign * epsilon); // A perturbation of exactly one coordinate.

                    var chosenInput = new Tensor((float[])chosenIds.Data.Clone(), chosenIds.Shape); // A fresh input of the preferred side.
                    var chosenLogits = clone.Forward(chosenInput, training: true); // A forward pass of the policy on the perturbed copy.
                    ModelForwards++; // Counting the actual forward pass of the finite difference.
                    var chosenLogP = TargetLogProbs(chosenLogits, chosenInput, chosenResponseMask); // The sum over the labelled answer.

                    var rejectedInput = new Tensor((float[])rejectedIds.Data.Clone(), rejectedIds.Shape); // A fresh input of the rejected side.
                    var rejectedLogits = clone.Forward(rejectedInput, training: true); // A forward pass of the policy on the perturbed copy.
                    ModelForwards++; // Counting the actual forward pass of the finite difference.
                    var rejectedLogP = TargetLogProbs(rejectedLogits, rejectedInput, rejectedResponseMask); // The sum over the labelled answer.

                    var chosenReward = ProductBeta * (chosenLogP - referenceChosenLogP); // The same formula as in the trainer.
                    var rejectedReward = ProductBeta * (rejectedLogP - referenceRejectedLogP); // The same formula as in the trainer.
                    var margin = chosenReward - rejectedReward; // The preference margin at the perturbed weights.
                    var objective = ExactObjective(margin); // The same exact loss value by the product formula.
                    FiniteDifferenceEvaluations++; // One more computation of the loss value has been performed.
                    losses[(coordinate.Coordinate, epsilon, sign)] = (objective.Loss, margin); // The loss value and the margin of this point.

                    if (!zeroUpstreamDone) // The guard of the zero upstream gradient on the already built graph of the first copy.
                    {
                        var control = RunZeroUpstreamControl(clone, chosenLogits, rejectedLogits); // Two control backward passes.
                        Backwards += 2; // Counting the actual control backward passes.
                        zeroUpstreamChanged = control.ChangedArrays; // How many arrays changed in spite of the zero.
                        zeroUpstreamMaxChange = control.MaxAbsoluteChange; // The largest change of a single number.
                        zeroUpstreamDone = true; // The control is performed exactly once.
                    }

                    cloneParameter.Value.Data[0] = original; // Restoring the perturbed coordinate.
                    if (ParametersSha256(clone.Parameters()) == referenceCloneSha) restoredExactly++; // The untouched numbers matched exactly.
                }
            }
        }

        ZeroUpstreamChangedArrays = zeroUpstreamChanged; // The outcome of the zero upstream gradient guard.
        ZeroUpstreamMaxAbsoluteChange = zeroUpstreamMaxChange; // The largest change of a single gradient number.
        RestoredExactlyCount = restoredExactly; // How many restorations turned out to be exact.

        // ── 13. Six comparisons: the analytic derivative against the finite difference ─
        Rows = Coordinates
            .SelectMany(coordinate => Epsilons.Select(epsilon =>
            {
                var plus = losses[(coordinate.Coordinate, epsilon, +1)]; // The loss value under an upward perturbation.
                var minus = losses[(coordinate.Coordinate, epsilon, -1)]; // The loss value under a downward perturbation.
                var finiteDifference = (plus.Loss - minus.Loss) / (2d * epsilon); // The central finite difference.
                var absoluteError = Math.Abs(coordinate.AnalyticDerivative - finiteDifference); // The absolute error of the agreement.
                var scale = Math.Max(Math.Abs(coordinate.AnalyticDerivative), Math.Abs(finiteDifference)); // The scale of the comparison.
                var relativeError = scale > 0d ? absoluteError / scale : 0d; // The relative error of the agreement.
                return new ComposedGradientRow(
                    coordinate.Coordinate, // Which coordinate is compared.
                    coordinate.BindingKey, // The name of its binding in the checkpoint.
                    epsilon, // The value of the perturbation step.
                    coordinate.AnalyticDerivative, // The analytic derivative of the loss value.
                    finiteDifference, // The independent central finite difference.
                    absoluteError, // The absolute error of the agreement.
                    relativeError, // The relative error of the agreement.
                    Math.Abs(finiteDifference) < NearZeroThreshold, // Whether the finite difference is near-zero.
                    (plus.Margin + minus.Margin) / 2d); // Half the sum of the margins under a symmetric perturbation.
            }))
            .ToArray();

        // ── 14. The reference and the frozen base are unchanged after the whole run ──
        FrozenAfterSha256 = ParametersSha256(frozenParameters); // The frozen base after the whole run.
        ReferenceAfterSha256 = ParametersSha256(reference.Parameters()); // The reference model after the whole run.
    }

    /// <summary>Six comparisons in the form accepted by the current builder of derived numbers.</summary>
    internal IReadOnlyList<P1001DerivativeComparison> AsSummaryComparisons()
        => Rows.Select(row => new P1001DerivativeComparison
        {
            Coordinate = row.Coordinate, // Which coordinate is compared.
            BindingKey = row.BindingKey, // The binding name of this coordinate.
            Index = 0, // The zero index of matrix B: the coordinate is fixed in advance.
            Epsilon = row.Epsilon, // The value of the perturbation step.
            AnalyticDerivative = row.AnalyticDerivative, // The analytic derivative of the loss value.
            FiniteDifference = row.FiniteDifference, // The independent central finite difference.
            AbsoluteError = row.AbsoluteError, // The absolute error of the agreement.
            RelativeError = row.RelativeError, // The relative error of the agreement.
            NearZeroFiniteDifference = row.NearZeroFiniteDifference, // Whether the finite difference is near-zero.
            MarginSymmetry = row.MarginSymmetry // Half the sum of the margins under a symmetric perturbation.
        }).ToArray();

    /// <summary>
    /// Reconstruction of the derivative applied by the optimizer from the first moment
    /// of a fresh optimizer: after the single update starting from zero moments
    /// the first moment equals (1 - beta1) * derivative, so dividing by that fraction
    /// returns the derivative itself. Skipping the division gives a number ten times
    /// smaller and must break the agreement check.
    ///
    /// The division is performed in single precision, as in the experiment host: the
    /// moment itself is stored by the optimizer in single precision, so widening it
    /// to double precision BEFORE the division would give a different last digit and
    /// would diverge from the already saved numbers of the experiment by about one
    /// part in a hundred million.
    /// </summary>
    /// <param name="firstMoment">The first moment of the optimizer after the single update.</param>
    /// <param name="beta1">The first moment coefficient, taken from the trainer itself.</param>
    private static double RecoverAppliedDerivative(float firstMoment, float beta1)
        => firstMoment / (1f - beta1); // The share of the gradient in the first moment is removed exactly once.

    /// <summary>The same product sum of the log probabilities of the labelled answer.</summary>
    /// <param name="logits">The numbers obtained by a forward pass of the model.</param>
    /// <param name="ids">The token ids of the same input.</param>
    /// <param name="mask">The mask of the answer positions of this side of the pair.</param>
    private static float TargetLogProbs(Tensor logits, Tensor ids, Tensor mask)
        => (float)ProductComputeTargetLogProbs.Invoke(null, [logits, ids, mask, true])!; // Exact material sums over the answer.

    /// <summary>The same product exact loss value and its derivative with respect to the preference margin.</summary>
    /// <param name="margin">The preference margin between the sides of the pair.</param>
    private static (float Loss, float Derivative) ExactObjective(float margin)
        => ((float, float))ProductExactObjective.Invoke(null, [margin])!; // The product member itself is taken, not a copy of it.

    /// <summary>
    /// The guard of a zero external upstream gradient on the already built graph of a copy:
    /// the real gradient numbers are marked with a recognisable pattern, after which a backward
    /// pass with zero must not change a single number.
    /// </summary>
    /// <param name="model">A copy of the start whose graph is already built.</param>
    /// <param name="chosenLogits">The numbers of the preferred side of this graph.</param>
    /// <param name="rejectedLogits">The numbers of the rejected side of this graph.</param>
    private static (int ChangedArrays, double MaxAbsoluteChange) RunZeroUpstreamControl(
        LlmModel model, Tensor chosenLogits, Tensor rejectedLogits)
    {
        var parameters = model.Parameters().Where(parameter => parameter.Value.RequiresGrad).ToArray(); // The trainable arrays of the copy.
        var markers = new List<(Parameter Parameter, float[] Marker)>(parameters.Length); // Recognisable patterns for each array.
        foreach (var parameter in parameters)
        {
            var marker = new float[parameter.Value.Data.Length]; // A pattern instead of the real gradient numbers.
            for (var index = 0; index < marker.Length; index++) marker[index] = 0.25f + index * 0.03125f; // Exactly representable numbers.
            parameter.Value.Grad = new Tensor((float[])marker.Clone(), parameter.Value.Shape); // The pattern is put in place of the gradient.
            markers.Add((parameter, marker)); // The pattern is remembered for the comparison.
        }

        chosenLogits.Backward(new Tensor(new float[chosenLogits.Data.Length], chosenLogits.Shape)); // The first control pass.
        rejectedLogits.Backward(new Tensor(new float[rejectedLogits.Data.Length], rejectedLogits.Shape)); // The second control pass.

        var changedArrays = 0; // How many arrays changed in spite of the zero.
        var maxAbsoluteChange = 0d; // The largest change of a single number.
        foreach (var (parameter, marker) in markers)
        {
            var current = parameter.Value.Grad!.Data; // The gradient numbers after the control pass.
            var changed = false; // Whether this array changed.
            for (var index = 0; index < marker.Length; index++)
            {
                maxAbsoluteChange = Math.Max(maxAbsoluteChange, Math.Abs((double)current[index] - marker[index])); // The change of the number.
                if (BitConverter.SingleToInt32Bits(current[index]) != BitConverter.SingleToInt32Bits(marker[index])) changed = true;
            }

            if (changed) changedArrays++; // This array changed in spite of the zero.
        }

        foreach (var parameter in parameters) parameter.Value.Grad = null; // The copy stays clean after the control.
        return (changedArrays, maxAbsoluteChange); // The outcome of the guard, for a visible check.
    }

    /// <summary>Named bindings of only the query and value adapters that are actually attached.</summary>
    /// <param name="model">The trained model that owns the adapters.</param>
    /// <param name="adapters">The attached adapters of this model.</param>
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model, IReadOnlyList<LoraLinear> adapters)
    {
        var allowed = adapters.SelectMany(adapter => adapter.AdapterParameters).Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance); // The adapter parameters by reference identity.
        return model.GetCheckpointParameterEntries().Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal).ToArray(); // The bindings in a fixed order.
    }

    /// <summary>The right answer is computed from the prompt itself by ordinary integer subtraction.</summary>
    /// <param name="prompt">A prompt of the form "C# result sign: 9-4 =".</param>
    private static string GoldFromPrompt(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this profile.
        const string tail = " ="; // The unchanging tail of the prompt of this profile.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("COMPOSED_DPO_GRADIENT_PROMPT_NO_MINUS:" + body);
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

    /// <summary>The path of the verified trained start from which this experiment began.</summary>
    public static string SharedLearnedStartDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "_shared-learned-starts", "h64-rms-row", "v1");

    /// <summary>The path of the saved derivative comparisons of this experiment: the source of the expected numbers.</summary>
    public static string SavedComparisonPath() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P1001", "results", "attempt-0001", "derivative-comparison.json");

    /// <summary>Climbing from the build folder to the repository root: the paths do not depend on the launch location.</summary>
    private static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory); // The folder of the built tests.
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName; // The root is found.
            current = current.Parent; // Otherwise we climb one more level up.
        }

        throw new DirectoryNotFoundException("COMPOSED_DPO_GRADIENT_REPOSITORY_ROOT_NOT_FOUND"); // The root is not found.
    }

    /// <summary>The mandate to change the trainer for the check: the same product door the experiment host uses.</summary>
    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        /// <summary>Issue a live permit to change the trainer.</summary>
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();

        /// <summary>Release the issued permit.</summary>
        public void Dispose() { }
    }

    /// <summary>Delete the temporary checkpoint directory after all the tests of the class.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_checkpointRoot)) Directory.Delete(_checkpointRoot, recursive: true); // No temporary bytes remain.
    }
}

/// <summary>
/// Tests of the derivative of native preference training: agreement with an independent
/// finite difference, the reconstruction rules, the integrity of the frozen and
/// reference state, the composition of the panel and the execution of the assigned dose.
/// </summary>
public sealed class ComposedDpoGradientTests : IClassFixture<ComposedDpoGradientFixture>
{
    /// <summary>The shared preparation: one real step and an independent finite difference.</summary>
    private readonly ComposedDpoGradientFixture _measured;

    /// <summary>The channel for the human-readable readings of the test.</summary>
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    /// <summary>Accept the shared preparation of the class and the readings channel.</summary>
    /// <param name="measured">The shared preparation, performed exactly once.</param>
    /// <param name="output">The channel for the human-readable readings of the test.</param>
    public ComposedDpoGradientTests(ComposedDpoGradientFixture measured, Xunit.Abstractions.ITestOutputHelper output)
    {
        _measured = measured; // The ready measurements of the shared preparation.
        _output = output; // The channel into which the human-readable readings are written.
    }

    // ── The main point: the analytic derivative agrees with the finite difference ───

    /// <summary>
    /// The derivative taken from a real preference training step matches the
    /// independent central finite difference of the same loss value at both
    /// fixed coordinates and at all three values of the perturbation step.
    /// </summary>
    [Fact]
    public void AnalyticDerivativeOfRealPreferenceStep_AgreesWithIndependentCentralDifference()
    {
        Assert.Equal(6, _measured.Rows.Count); // Two coordinates at three values of the perturbation step.
        Assert.Equal(
            new[] { "q_proj", "q_proj", "q_proj", "v_proj", "v_proj", "v_proj" },
            _measured.Rows.Select(row => row.Coordinate).ToArray()); // The coordinates are fixed in advance, not picked to fit.
        Assert.Equal(
            ComposedDpoGradientFixture.Epsilons.Concat(ComposedDpoGradientFixture.Epsilons).ToArray(),
            _measured.Rows.Select(row => row.Epsilon).ToArray()); // The original scale of the perturbation step is kept.

        foreach (var row in _measured.Rows)
        {
            // The errors are recomputed independently from the source numbers of the row and are not
            // accepted from its own saved fields.
            var recomputedAbsolute = Math.Abs(row.AnalyticDerivative - row.FiniteDifference); // The absolute error, computed anew.
            var scale = Math.Max(Math.Abs(row.AnalyticDerivative), Math.Abs(row.FiniteDifference)); // The scale of the comparison.
            Assert.Equal(recomputedAbsolute, row.AbsoluteError, 15); // The saved field agrees with the recomputation.
            Assert.Equal(recomputedAbsolute / scale, row.RelativeError, 15); // And so does the relative error.

            // Agreement for each comparison separately, not "the coordinate agreed at least once".
            var agreed = row.NearZeroFiniteDifference
                ? row.AbsoluteError <= ComposedDpoGradientFixture.MaxAbsoluteTolerance // A near-zero value: only the absolute tolerance.
                : row.AbsoluteError <= ComposedDpoGradientFixture.MaxAbsoluteTolerance
                    || row.RelativeError <= ComposedDpoGradientFixture.MaxRelativeTolerance; // Otherwise one of the two is enough.
            Assert.True(agreed, $"COMPOSED_DPO_GRADIENT_DISAGREES:{row.Coordinate} шаг {row.Epsilon}: "
                + $"аналитическая {row.AnalyticDerivative:R}, конечная разность {row.FiniteDifference:R}, "
                + $"абсолютная погрешность {row.AbsoluteError:R}, относительная {row.RelativeError:R}");

            // The direction of the shift must match: agreement in magnitude without agreement
            // in sign would mean training in the opposite direction.
            Assert.True(Math.Sign(row.AnalyticDerivative) == Math.Sign(row.FiniteDifference),
                $"COMPOSED_DPO_GRADIENT_SIGN_DIFFERS:{row.Coordinate} шаг {row.Epsilon}");
        }

        _output.WriteLine("Согласие производных: " + string.Join("; ", _measured.Rows.Select(row =>
            $"{row.Coordinate} шаг {row.Epsilon.ToString("E1", CultureInfo.InvariantCulture)} "
            + $"погрешность {row.AbsoluteError.ToString("E3", CultureInfo.InvariantCulture)}")));
    }

    // ── The rule for taking the derivative from the first moment ────────────────

    /// <summary>
    /// The derivative is taken from the first moment only with a proven fresh
    /// optimizer and a known first moment coefficient, and the contribution multiplier
    /// of the training vector is removed exactly once.
    /// </summary>
    [Fact]
    public void FirstMomentRecovery_RequiresFreshOptimizer_AndRemovesVectorSignalExactlyOnce()
    {
        Assert.Equal(0, _measured.OptimizerStepBefore); // A fresh preference optimizer starts from zero.
        Assert.Equal(1, _measured.OptimizerStepAfter); // The single update moves the counter 0 -> 1.
        Assert.Equal(0.9f, _measured.Beta1); // The first moment coefficient is taken from the trainer itself.
        Assert.Equal(0.95f, _measured.Beta2); // The second moment coefficient is taken from the trainer itself.
        Assert.Equal(DpoExactPairMaterial.ObjectiveVersion, _measured.ObjectiveVersion); // The step used the exact loss function.

        Assert.Equal(1f, _measured.VectorWeight); // The only pair of the set carries the full weight.
        Assert.Equal(1.0833334f, _measured.VectorSignal); // The contribution strength of the training vector of this pair.
        Assert.Equal(_measured.VectorWeight * _measured.VectorSignal, _measured.ScaledWeight); // The overall multiplier of the derivative.

        foreach (var coordinate in _measured.Coordinates)
        {
            // The reconstruction rule: the first moment of a fresh optimizer equals the fraction
            // (1 - beta1) of the derivative, so dividing by this fraction returns it.
            // The division goes in single precision, the same precision in which the moment is stored.
            Assert.Equal(
                coordinate.FirstMoment / (1f - _measured.Beta1),
                (float)coordinate.DerivativeAsAppliedByOptimizer);

            // An independent reverse check by multiplication, not a repeat of the same division:
            // the fraction (1 - beta1) of the reconstructed derivative must return
            // the first moment saved by the optimizer.
            Assert.Equal(
                (double)coordinate.FirstMoment,
                (1d - _measured.Beta1) * coordinate.DerivativeAsAppliedByOptimizer,
                8);

            // The contribution multiplier is removed exactly once: the ratio of the applied
            // derivative to the derivative of the loss value itself equals this multiplier.
            Assert.Equal(
                (double)_measured.ScaledWeight,
                coordinate.DerivativeAsAppliedByOptimizer / coordinate.AnalyticDerivative,
                6);

            // Removing the multiplier twice gives a different number: a double removal must break the agreement.
            var removedTwice = coordinate.AnalyticDerivative / _measured.ScaledWeight; // What a double removal would give.
            var worstAbsoluteError = _measured.Rows
                .Where(row => row.Coordinate == coordinate.Coordinate)
                .Max(row => row.AbsoluteError); // The worst error of this coordinate with a correct removal.
            Assert.True(
                Math.Abs(removedTwice - coordinate.AnalyticDerivative) > worstAbsoluteError,
                $"COMPOSED_DPO_GRADIENT_DOUBLE_REMOVAL_INDISTINGUISHABLE:{coordinate.Coordinate}");

            // Skipping the division by (1 - beta1) also gives a different number, and it is also noticeable.
            Assert.True(
                Math.Abs((double)coordinate.FirstMoment - coordinate.DerivativeAsAppliedByOptimizer) > worstAbsoluteError,
                $"COMPOSED_DPO_GRADIENT_MISSING_BETA1_DIVISION_INDISTINGUISHABLE:{coordinate.Coordinate}");
        }

        _output.WriteLine("Снятие производной: " + string.Join("; ", _measured.Coordinates.Select(coordinate =>
            $"{coordinate.Coordinate} первый момент {coordinate.FirstMoment.ToString("E9", CultureInfo.InvariantCulture)}, "
            + $"применённая {coordinate.DerivativeAsAppliedByOptimizer.ToString("E9", CultureInfo.InvariantCulture)}, "
            + $"своя {coordinate.AnalyticDerivative.ToString("E9", CultureInfo.InvariantCulture)}")));
    }

    // ── The second moment: a consistency check, not a second finite difference ──

    /// <summary>
    /// The second moment confirms the MAGNITUDE of the same derivative. This is a check of the
    /// consistency of two reconstructions from one and the same backward pass,
    /// not an independent second check by finite difference: the second moment does not carry
    /// the sign and gives no new information about the correctness of the derivative.
    /// </summary>
    [Fact]
    public void SecondMoment_ConfirmsMagnitudeAsConsistencyCheck_NotAnIndependentFiniteDifference()
    {
        foreach (var coordinate in _measured.Coordinates)
        {
            // The magnitude reconstructed from the second moment matches the magnitude
            // of the derivative reconstructed from the first moment.
            Assert.Equal(
                Math.Abs(coordinate.AnalyticDerivative),
                coordinate.MagnitudeFromSecondMoment,
                7);

            // The second moment is non-negative and carries no sign: the direction of the shift cannot be
            // learned from it, so it cannot be an independent check.
            Assert.True(coordinate.SecondMoment >= 0f, $"COMPOSED_DPO_GRADIENT_SECOND_MOMENT_NEGATIVE:{coordinate.Coordinate}");
            Assert.True(coordinate.MagnitudeFromSecondMoment > 0d, $"COMPOSED_DPO_GRADIENT_SECOND_MOMENT_ZERO:{coordinate.Coordinate}");

            // Both reconstructions come from one backward pass, so their
            // agreement does not replace the finite difference: that one is computed separately and on
            // separate copies of the start.
            Assert.Contains(_measured.Rows, row => row.Coordinate == coordinate.Coordinate && row.FiniteDifference != 0d);
        }
    }

    // ── A near-zero comparison relies on the absolute tolerance ─────────────────

    /// <summary>
    /// The flag of a near-zero finite difference is derived from the number itself and the threshold,
    /// not set by hand; with a near-zero value the comparison relies
    /// only on the absolute tolerance, and all six comparisons satisfy this strict tolerance
    /// on their own.
    /// </summary>
    [Fact]
    public void NearZeroComparison_IsDerivedFromThreshold_AndLeansOnAbsoluteToleranceOnly()
    {
        foreach (var row in _measured.Rows)
        {
            // The flag is recomputed from the value of the finite difference and the threshold.
            Assert.Equal(
                Math.Abs(row.FiniteDifference) < ComposedDpoGradientFixture.NearZeroThreshold,
                row.NearZeroFiniteDifference);

            // Even under the strictest rule, the absolute tolerance alone, the comparison passes.
            Assert.True(
                row.AbsoluteError <= ComposedDpoGradientFixture.MaxAbsoluteTolerance,
                $"COMPOSED_DPO_GRADIENT_ABSOLUTE_TOLERANCE_EXCEEDED:{row.Coordinate} шаг {row.Epsilon}: {row.AbsoluteError:R}");
        }

        // At this scale not a single finite difference turned out to be near-zero:
        // the special rule exists, but the current numbers do not use it.
        Assert.Equal(0, _measured.Rows.Count(row => row.NearZeroFiniteDifference));
        Assert.All(_measured.Rows, row => Assert.True(
            Math.Abs(row.FiniteDifference) > ComposedDpoGradientFixture.NearZeroThreshold));
    }

    // ── Integrity of the frozen, reference and reading paths ────────────────────

    /// <summary>
    /// The real step changed only the permitted adapters: the frozen base and
    /// the reference model stayed the same byte for byte, reading the panel did not change
    /// the state, and a zero external upstream gradient did not change a single number.
    /// </summary>
    [Fact]
    public void FrozenBaseReferenceAndReadout_StayIntactWhileOnlyAdaptersMove()
    {
        Assert.Equal(_measured.FrozenBeforeSha256, _measured.FrozenAfterSha256); // The frozen base did not change.
        Assert.Equal(_measured.ReferenceBeforeSha256, _measured.ReferenceAfterSha256); // The reference model did not change.
        Assert.NotEqual(_measured.AdaptersBeforeSha256, _measured.AdaptersAfterSha256); // The adapters were changed by the real step.
        Assert.True(_measured.BeforePanelStateStable, "COMPOSED_DPO_GRADIENT_STATE_CHANGED_DURING_BEFORE_PANEL");
        Assert.True(_measured.AfterPanelStateStable, "COMPOSED_DPO_GRADIENT_STATE_CHANGED_DURING_AFTER_PANEL");

        Assert.Equal(0, _measured.ZeroUpstreamChangedArrays); // The zero upstream gradient did not change a single array.
        Assert.Equal(0d, _measured.ZeroUpstreamMaxAbsoluteChange); // Nor a single number inside them.
        Assert.Equal(
            ComposedDpoGradientFixture.PlannedFiniteDifferenceEvaluations,
            _measured.RestoredExactlyCount); // Each copy matched the untouched one exactly after restoration.
    }

    // ── Panel composition: two right answers out of four, same as the trivial answer ─

    /// <summary>
    /// The panel of four rows gives two right answers both before the step and after it.
    /// The trivial constant answer "plus" gives exactly as many, so this
    /// composition is not evidence of a gain in quality.
    /// </summary>
    [Fact]
    public void ReadoutPanel_KeepsTwoOfFourAndEqualsTheTrivialConstantBaseline()
    {
        Assert.Equal(4, _measured.PanelBefore.Count); // The panel has exactly four rows.
        Assert.Equal(4, _measured.PanelAfter.Count); // And the same number after the step.
        Assert.Equal(2, _measured.PanelBefore.Count(row => row.Correct)); // Two right answers before the step.
        Assert.Equal(2, _measured.PanelAfter.Count(row => row.Correct)); // Two right answers after the step.

        // The trivial constant answer "plus" explains the same composition, so
        // in itself it says nothing about the quality of the trained model.
        Assert.Equal(2, _measured.PanelAfter.Count(row => row.Gold == "+"));

        // The answers before and after matched row by row: retention, not a gain.
        Assert.Equal(
            _measured.PanelBefore.Select(row => row.Answer).ToArray(),
            _measured.PanelAfter.Select(row => row.Answer).ToArray());

        // The training row of the single step stayed right both before and after.
        Assert.True(_measured.PanelBefore.Single(row => row.Id == "T1").Correct);
        Assert.True(_measured.PanelAfter.Single(row => row.Id == "T1").Correct);

        _output.WriteLine("Панель после шага: " + string.Join("; ", _measured.PanelAfter.Select(row =>
            $"{row.Id} ответ «{row.Answer}», верный «{row.Gold}», совпало {(row.Correct ? "да" : "нет")}")));
    }

    // ── The assigned dose is executed exactly ───────────────────────────────────

    /// <summary>
    /// The assigned budget is executed exactly: thirty-six forward passes, four
    /// backward ones, one update, eight greedy outputs and twelve computations of the
    /// loss value by finite difference, without a warm-up from scratch.
    /// </summary>
    [Fact]
    public void AssignedBudget_IsSpentExactly()
    {
        Assert.Equal(ComposedDpoGradientFixture.PlannedModelForwards, _measured.ModelForwards); // Thirty-six forward passes.
        Assert.Equal(ComposedDpoGradientFixture.PlannedBackwards, _measured.Backwards); // Four backward passes.
        Assert.Equal(ComposedDpoGradientFixture.PlannedUpdates, _measured.Updates); // One optimizer update.
        Assert.Equal(ComposedDpoGradientFixture.PlannedGenerations, _measured.Generations); // Eight greedy outputs.
        Assert.Equal(
            ComposedDpoGradientFixture.PlannedFiniteDifferenceEvaluations,
            _measured.FiniteDifferenceEvaluations); // Twelve computations of the loss value.
        Assert.Equal(ComposedDpoGradientFixture.PlannedBootstrapRuns, _measured.BootstrapRuns); // There was no warm-up from scratch.

        // The greedy outputs gave the forward passes of the panel and are not added to them again:
        // eight outputs plus four passes of the step plus twenty-four passes of the finite
        // difference give exactly thirty-six.
        Assert.Equal(
            _measured.Generations + 4 + (ComposedDpoGradientFixture.PlannedFiniteDifferenceEvaluations * 2),
            _measured.ModelForwards);
    }

    // ── The link to the already saved evidence of the experiment ────────────────

    /// <summary>
    /// The live numbers of this check reproduce the already saved comparisons of the experiment:
    /// the expected numbers are taken from the saved file, not from the output of the new code,
    /// and are independently recomputed there from the source values of each row.
    /// </summary>
    [Fact]
    public void LiveComparisons_ReproduceSavedExperimentEvidence()
    {
        using var saved = JsonDocument.Parse(File.ReadAllBytes(ComposedDpoGradientFixture.SavedComparisonPath()));
        var savedRows = saved.RootElement.GetProperty("rows").EnumerateArray().Select(row => new
        {
            Coordinate = row.GetProperty("coordinate").GetString()!, // Which coordinate was compared.
            Epsilon = row.GetProperty("epsilon").GetDouble(), // At which perturbation step.
            Analytic = row.GetProperty("analytic_derivative").GetDouble(), // The analytic derivative.
            FiniteDifference = row.GetProperty("finite_difference").GetDouble(), // The finite difference.
            AbsoluteError = row.GetProperty("absolute_error").GetDouble(), // The saved absolute error.
            RelativeError = row.GetProperty("relative_error").GetDouble() // The saved relative error.
        }).ToArray();
        Assert.Equal(_measured.Rows.Count, savedRows.Length); // The composition of the comparisons must match.

        // The comparison tolerances are taken from the saved file itself, not invented here.
        var savedTolerances = saved.RootElement.GetProperty("tolerances"); // The section of the registered tolerances.
        Assert.Equal(ComposedDpoGradientFixture.MaxAbsoluteTolerance, savedTolerances.GetProperty("max_absolute").GetDouble());
        Assert.Equal(ComposedDpoGradientFixture.MaxRelativeTolerance, savedTolerances.GetProperty("max_relative").GetDouble());
        Assert.Equal(ComposedDpoGradientFixture.NearZeroThreshold, savedTolerances.GetProperty("near_zero_threshold").GetDouble());

        // The contribution multiplier of the training vector is recorded in the same file and must match.
        // The comparison goes in single precision: it is in this precision that the multiplier was computed
        // by the product formula and written to the saved file, so widening it to
        // double precision would compare different records of one and the same number.
        Assert.Equal(
            _measured.VectorSignal,
            (float)saved.RootElement.GetProperty("derivative_scaling").GetProperty("vector_signal").GetDouble());

        foreach (var savedRow in savedRows)
        {
            // The saved fields are independently recomputed from the source numbers of the same row.
            var recomputedAbsolute = Math.Abs(savedRow.Analytic - savedRow.FiniteDifference); // The absolute error, computed anew.
            Assert.Equal(recomputedAbsolute, savedRow.AbsoluteError, 15); // The saved field agrees with the recomputation.
            Assert.Equal(
                recomputedAbsolute / Math.Max(Math.Abs(savedRow.Analytic), Math.Abs(savedRow.FiniteDifference)),
                savedRow.RelativeError,
                15); // And so does the relative error.

            // The live row of the same comparison must reproduce the saved numbers.
            var live = _measured.Rows.Single(row => row.Coordinate == savedRow.Coordinate && row.Epsilon == savedRow.Epsilon);
            Assert.Equal(savedRow.Analytic, live.AnalyticDerivative, 12); // The analytic derivative is reproduced.
            Assert.Equal(savedRow.FiniteDifference, live.FiniteDifference, 12); // The finite difference is reproduced.
        }

        // The derived accuracy numbers are computed by the CURRENT shared builder, which
        // is compiled both into the experiment host and here: the comparison rule is not repeated here.
        var figures = P1001DerivativeAccuracySummary.Build(
            _measured.AsSummaryComparisons(),
            ComposedDpoGradientFixture.MaxAbsoluteTolerance,
            ComposedDpoGradientFixture.MaxRelativeTolerance,
            ComposedDpoGradientFixture.NearZeroThreshold);
        Assert.Equal(6, figures.ComparisonCount); // Six comparisons entered the calculation.
        Assert.Equal(6, figures.AgreedComparisonCount); // All six fitted within the tolerance individually.
        Assert.True(figures.AllComparisonsAgreed); // The agreement is counted for each comparison.
        Assert.True(figures.EveryCoordinateAgreedOnSomeEpsilon); // The former, weaker verdict holds too.
        Assert.Equal(0, figures.NearZeroComparisonCount); // There are no near-zero finite differences.
        Assert.False(figures.NearZeroRuleApplied); // The special rule for a near-zero value was not applied.

        // The worst comparison and the headroom on the absolute tolerance matched the accepted correction:
        // the headroom is 3.713, not the once claimed "no less than four times".
        Assert.Equal("v_proj[0] шаг 1.0E-003", figures.MaxAbsoluteErrorRow); // The same comparison remained the worst.
        Assert.Equal(2.6932268261364856e-05, figures.MaxAbsoluteError, 12); // And the same largest error.
        Assert.Equal(3.7130181175067603, figures.AbsoluteToleranceMarginFactor, 6); // And the same headroom on the tolerance.
        Assert.True(figures.AbsoluteToleranceMarginFactor < 4d, "COMPOSED_DPO_GRADIENT_MARGIN_OVERSTATED");

        _output.WriteLine(
            $"Наибольшая абсолютная погрешность {figures.MaxAbsoluteError.ToString("E6", CultureInfo.InvariantCulture)} "
            + $"на сравнении {figures.MaxAbsoluteErrorRow}; запас по абсолютному допуску "
            + $"{figures.AbsoluteToleranceMarginFactor.ToString("F6", CultureInfo.InvariantCulture)} раза.");
    }

    // ── The boundary of the conclusion is recorded in code, not only in the report text ──

    /// <summary>
    /// This check covers two coordinates fixed in advance on one training
    /// row of one profile. It does not prove all coordinates, a multi-token
    /// answer mask or other subject domains, and it introduces no new product
    /// algorithm: this is a regression check of code that already works.
    /// </summary>
    [Fact]
    public void EvidenceBoundary_IsTwoPinnedCoordinatesOfOneLessonNotAGeneralLaw()
    {
        Assert.Equal(2, _measured.Coordinates.Count); // Exactly two coordinates are checked.
        Assert.Equal(
            new[] { "lora.block_0000.q_proj.lora_b", "lora.block_0000.v_proj.lora_b" },
            _measured.Coordinates.Select(coordinate => coordinate.BindingKey).ToArray()); // Exactly these bindings.

        // The answer takes exactly one token: a multi-token answer mask is not checked here.
        Assert.All(_measured.PanelAfter, row => Assert.Equal(1, row.Answer.Length));

        // One start, one training row, one update: the spread was not estimated.
        Assert.Equal(1, _measured.Updates);
        Assert.Equal(ComposedDpoGradientFixture.StartWeightsSha256,
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(
                Path.Combine(ComposedDpoGradientFixture.SharedLearnedStartDirectory(), "S0.weights.bin"))))
                .ToLowerInvariant()); // The start is that very same verified trained one, not a new base.

        _output.WriteLine(
            "Граница вывода: две закреплённые координаты, одна учебная строка, один профиль, один старт. "
            + "Не доказаны все координаты, многознаковая маска ответа и другие предметные области. "
            + "Это регрессионное покрытие уже работающего кода, а не новый продуктовый алгоритм.");
    }
}
