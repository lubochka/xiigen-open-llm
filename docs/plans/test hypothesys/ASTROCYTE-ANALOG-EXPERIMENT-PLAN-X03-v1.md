# Astrocyte analogue — Experimental plan
## A slow global layer on top of a fast transformer
## Solution: LlmFromScratch.sln — Experimental Plan X-03 v1.0

**Document type:** experimental plan\
**Dataset:** WikiText-103 (MIT) + a modified version with a deliberate deprivation of topics\
**Related to:** Experimental Plan X-01 (accelerated training), X-02 (three specialized pipelines)\
**This document does not concern XIIGen.**

---

## The main hypothesis

Modern transformers work on one time scale: each step updates the weights on the basis of one batch. There is no mechanism that accumulates knowledge about the state of the system over thousands of steps and uses it for structural rebuilding.

The astrocyte network in the brain does exactly this: it works on a slow timescale (seconds-minutes vs milliseconds for neurons) and controls not the information but the conditions of its processing: topology, resources, temperature.

Hypothesis: adding a slow asynchronous layer on top of the transformer, which observes activation patterns and updates the topology of connections every K steps, should improve:
- The speed of convergence (reaching the target perplexity faster)
- Robustness under a shift of the input data distribution
- Resistance to catastrophic forgetting

---

## What the project already has: five partial analogues

From the analysis of the existing components:

| Component | Which astrocyte function it performs | What is missing |
|---|---|---|
| Graph RAG (subproject 08) | Connects semantically unrelated regions | Static, not updated during inference |
| PageRank (subproject 07) | A global signal of node importance | Static, does not react to the current activity |
| Semantic objects (brick A) | Structural knowledge is laid down in advance | Preloaded, does not adapt |
| Sparse attention mask (brick D) | Topology as a parameter, not weights | Fixed after training |
| K-Means families + hierarchical softmax (brick F) | Routing of computational resources | No slow observer layer |

**General conclusion from the previous analysis:** none of these components is a real astrocyte layer, because all of them are either static or work on the same time scale as the main network.

---

## Architecture of the two layers

```
┌──────────────────────────────────────────────────────┐
│  SLOW LAYER (astrocyte analogue)                     │
│                                                       │
│  ActivationStatisticsMonitor                         │
│  ├── collects statistics every step (cheaply)        │
│  ├── aggregates over sliding windows 100/1000/10000             │
│  └── detects overloaded and idle heads               │
│                                                       │
│  TopologyOptimizer                                   │
│  ├── every K steps reads the statistics              │
│  ├── updates the link graph (who talks to whom)      │
│  └── writes a new CSR attention mask                 │
│                                                       │
│  DeprivationDetector                                 │
│  ├── tracks the distribution of concept families     │
│  └── reallocates capacity when a type is absent      │
└──────────────────┬───────────────────────────────────┘
                   │ topology mask (CSR) ↓
                   │ activation stats ↑
┌──────────────────▼───────────────────────────────────┐
│  FAST LAYER (standard transformer)                   │
│                                                       │
│  Every token, every step:                            │
│  ├── applies the attention mask from the slow layer  │
│  ├── forward pass → logits                           │
│  └── loss → backward → optimizer step               │
└──────────────────────────────────────────────────────┘
```

Key principles of the separation:
- The slow layer does not see tokens: it sees activation patterns (which heads are active, which are not)
- The fast layer does not decide who talks to whom: this structure is given to it by the slow layer
- The topology update happens every K steps, not every step (K = 100–1000)

---

## Four phases of experiments

### Phase 1 — Tests of the existing analogues (base measurement)

Before building a new component, measure how well the existing analogues already compensate for the absence of an astrocyte layer.

**Test A — Graph RAG as a slow coordinator**

Question: when batches are formed by semantic proximity through the graph (brick B from X-01), do the activation patterns of the attention heads change compared with random batching?

Metric: the activation entropy of the attention heads: are they evenly distributed or specialized?

Expectation: graph batching should create more specialized heads (lower activation entropy). If so, this confirms that Graph RAG partly performs the coordinating function of astrocytes.

Implementation:
```csharp
// ActivationEntropyMeasurer measures how evenly each head
// uses its attention: a specialized head has a low entropy
public class ActivationEntropyMeasurer : BaseService
{
    // For each attention head in each layer, compute the entropy of its weights
    // A head with entropy ≈ 0 always looks at the same positions (specialized)
    // A head with entropy ≈ log(seqLen) looks evenly at everything (not specialized)
    public OperationResult<Dictionary<string, double>> MeasureHeadEntropy(
        float[,,,] attentionWeights,  // [batch, heads, seq, seq]
        int layerIndex)
    { ... }
}
```

**Test B — PageRank as an importance signal**

Question: does the PageRank score of a token (from the semantic object) correlate with its attention weights in the trained model?

Metric: the Spearman rank correlation between the static PageRank and the average attention weight to this token.

Expectation: a correlation > 0.4 confirms that PageRank captures something real about the importance of tokens.

**Test C — Static sparse mask**

This test is already described as Experiment D in plan X-01 (sparse attention). Here we need an additional measurement: how do the activation patterns change with the mask compared with dense attention?

Additional metric: the percentage of heads that "idle" (mean activation < 0.01) with a dense vs a sparse mask.

---

### Phase 2 — Dynamic attention mask (the first real step)

The most important change: the attention mask stops being fixed. Every K steps `ActivationStatisticsMonitor` collects statistics and `DynamicGraphMaskUpdater` rewrites the CSR mask.

**New components:**

```csharp
// ActivationStatisticsMonitor collects lightweight statistics
// after each forward pass without a significant slowdown of training.
// Keeps a running average of the activity of each attention head.
public class ActivationStatisticsMonitor : BaseService
{
    // Statistics for each head: [layer_index, head_index] → mean activation value
    private readonly Dictionary<(int layer, int head), RunningAverage> headActivations = new();

    // Called after each forward pass: a cheap operation O(heads × seq)
    // attentionWeights — tensor of attention weights from the last run [heads, seq, seq]
    // layerIndex — which transformer block has just finished
    public OperationResult<bool> RecordStep(float[,,] attentionWeights, int layerIndex)
    {
        // For each head, compute the mean activation value over the whole attention matrix
        // A head with a low mean value is idle and wastes computation
        int headCount = attentionWeights.GetLength(0);
        for (int headIndex = 0; headIndex < headCount; headIndex++)
        {
            double meanActivation = ComputeMeanActivation(attentionWeights, headIndex);

            // Update the running average for this head
            var key = (layerIndex, headIndex);
            if (!headActivations.ContainsKey(key))
                headActivations[key] = new RunningAverage(windowSize: 1000);

            headActivations[key].Update(meanActivation);
        }

        return OperationResult<bool>.Ok(true);
    }

    // Returns the list of heads that were practically inactive over the last N steps
    // These heads are candidates for "switching off" or redirection in the slow layer
    public OperationResult<List<(int layer, int head)>> GetIdleHeads(
        double idleThreshold = 0.01)
    {
        var idleHeads = headActivations
            .Where(kv => kv.Value.CurrentAverage < idleThreshold)
            .Select(kv => kv.Key)
            .ToList();

        return OperationResult<List<(int layer, int head)>>.Ok(idleHeads);
    }
}
```

```csharp
// DynamicGraphMaskUpdater rewrites the CSR attention mask every K steps
// on the basis of the activation statistics and the current link graph.
//
// Update logic:
//   1. Get the list of idle heads from ActivationStatisticsMonitor
//   2. For each idle head, widen its visibility zone
//      (a sparse head that sees little → let it see more random positions)
//   3. For each overloaded head (high variance of activations), narrow the zone
//      (it tries to cover too much → focus it on the nearest neighbours)
//   4. Write the new CSR mask and pass it to the transformer
public class DynamicGraphMaskUpdater : BaseService
{
    private readonly ActivationStatisticsMonitor monitor;
    private readonly IGraphStorage graphStorage;          // the graph from subproject 07

    // Update the attention mask on the basis of the current activation statistics
    // updateInterval — every how many steps to call this function
    //   recommended value: 100–500 steps (1–5% of an epoch)
    public async Task<OperationResult<CsrSparseMatrix>> UpdateMaskAsync(
        int currentStep,
        int updateInterval,
        int sequenceLength)
    {
        // Check whether the moment of the update has come
        if (currentStep % updateInterval != 0)
        {
            // It is not yet time to update: return null as the signal "use the current mask"
            return OperationResult<CsrSparseMatrix>.Ok(null!);
        }

        // Get the list of heads that do not work and of heads that are overloaded
        var idleHeads = (await monitor.GetIdleHeads(idleThreshold: 0.01)).Value!;
        var overloadedHeads = (await monitor.GetOverloadedHeads(varianceThreshold: 0.1)).Value!;

        // Build a new mask: combine the local window + graph neighbours + random positions
        // Idle heads get more random positions: "exploration"
        // Overloaded heads get only the local window: "focus"
        var newMask = BuildAdaptiveMask(
            sequenceLength,
            idleHeads,
            overloadedHeads);

        return OperationResult<CsrSparseMatrix>.Ok(newMask);
    }
}
```

**Experiment 2A — Comparison of a static and a dynamic mask:**

| Parameter | Configuration |
|---|---|
| Baseline | The sparse mask is fixed before training |
| Experiment | Dynamic mask, updated every K=100 steps |
| Dataset | WikiText-103 train, 5 epochs |
| Metric 1 | Perplexity on the test split after each epoch |
| Metric 2 | Percentage of idle heads at the end of training |
| Metric 3 | Time to reach perplexity = 100 |

Expected result: the dynamic mask should have fewer idle heads and converge faster. If not, the hypothesis about the static wastefulness of heads is wrong.

---

### Phase 3 — The full astrocyte layer (a slow asynchronous optimizer)

The transition from "we update the mask every K steps" to "a separate layer on a different time scale".

The key difference from phase 2: the slow layer runs in a separate thread and does not block the main training loop. While the transformer takes steps 1–100, the slow layer analyses the accumulated statistics. At step 100 the new mask is written atomically.

**New component:**

```csharp
// AstrocyteLayer runs asynchronously from the main training loop.
// Main task: observe, accumulate, update the topology.
//
// Analogy: neurons process the signal (tokens).
//           Astrocytes control the conditions of the signal's existence (who talks to whom).
public class AstrocyteLayer : BaseService
{
    // A monitor that collects statistics from every step of the fast layer
    private readonly ActivationStatisticsMonitor activationMonitor;

    // The mask updater decides how to rebuild the topology
    private readonly DynamicGraphMaskUpdater maskUpdater;

    // Three sliding windows of different scale:
    //   - Short (100 steps): reacts to the latest changes
    //   - Medium (1000 steps): reveals stable patterns
    //   - Long (10000 steps): keeps the "long-term memory" of the system
    private readonly TimeWindowAggregator shortWindow  = new(windowSize: 100);
    private readonly TimeWindowAggregator mediumWindow = new(windowSize: 1000);
    private readonly TimeWindowAggregator longWindow   = new(windowSize: 10000);

    // Start the slow layer in a background thread
    // cancellationToken — stops it when training ends
    public async Task RunAsync(
        Channel<ActivationSnapshot> snapshotChannel,
        Channel<CsrSparseMatrix> maskUpdateChannel,
        CancellationToken cancellationToken)
    {
        // Read the activation snapshots from the fast layer
        await foreach (var snapshot in snapshotChannel.Reader.ReadAllAsync(cancellationToken))
        {
            // Update all three time windows
            shortWindow.Update(snapshot);
            mediumWindow.Update(snapshot);
            longWindow.Update(snapshot);

            // If the topology update threshold has been reached, compute a new mask
            if (ShouldUpdateTopology(snapshot.StepNumber))
            {
                var newMask = await ComputeNewTopology();

                // Atomically write the new mask into the channel
                // The fast layer reads it at the next step
                await maskUpdateChannel.Writer.WriteAsync(newMask, cancellationToken);
            }
        }
    }

    // Decide whether the topology needs to be updated now
    // The topology is updated when a significant change in the activation patterns has occurred
    private bool ShouldUpdateTopology(int stepNumber)
    {
        // Minimum interval: every 100 steps
        if (stepNumber % 100 != 0) return false;

        // Additional condition: the short window has deviated from the long one by more than the threshold
        // This means that the system is now in a fundamentally different mode than before
        double divergence = ComputeWindowDivergence(shortWindow, longWindow);
        return divergence > 0.15;  // a 15% divergence counts as significant
    }
}
```

**Experiment 3A — Asynchronous layer vs synchronous:**

We compare three configurations:
1. The mask is fixed
2. The mask is updated synchronously every K steps (phase 2)
3. The mask is updated by the asynchronous layer when a significant change is detected

Metric: flexibility of adaptation: how fast perplexity recovers after a deliberate change of the dataset distribution at step 5000.

---

### Phase 4 — Reaction to deprivation (the newest part)

The most interesting experiment. It reproduces the experiment with mice: when input data of a certain type were removed, the astrocyte network rebuilt itself.

**Deprivation protocol:**

Modify WikiText-103 so that certain topic clusters (for example: articles about mathematics, or about sport) are absent from the batches from step 5000 to step 15000. Then return them. Measure:
- How does the attention mask change during deprivation?
- Does quality recover quickly after the data are returned?

**New component:**

```csharp
// DeprivationDetector tracks the distribution of concept families in the input data.
// When a family does not appear for N steps, this is deprivation.
// Reaction: reallocate computational capacity from the deprived heads to the active ones.
//
// Analogy with the experiment: the mice's whiskers were trimmed (deprivation of tactile input) →
//   the astrocytes reallocated resources from the somatosensory zone to other zones.
public class DeprivationDetector : BaseService
{
    // For each concept family: how many steps have passed since its last appearance
    private readonly Dictionary<string, int> stepsSinceLastSeen = new();

    // Threshold: how many steps without a family count as deprivation
    private const int DeprivationThresholdSteps = 500;

    // Record the appearance of concept families in the current batch
    // conceptFamilies — list of families (from the semantic objects of brick A)
    // currentStep — number of the current training step
    public void RecordBatch(List<string> conceptFamilies, int currentStep)
    {
        // For each family that appeared, reset the counter to zero
        foreach (var family in conceptFamilies)
        {
            stepsSinceLastSeen[family] = 0;
        }

        // For all other families, increase the absence counter
        foreach (var family in stepsSinceLastSeen.Keys.ToList())
        {
            if (!conceptFamilies.Contains(family))
            {
                stepsSinceLastSeen[family]++;
            }
        }
    }

    // Return the list of families that are now in a state of deprivation
    public OperationResult<List<string>> GetDeprivedFamilies()
    {
        var deprived = stepsSinceLastSeen
            .Where(kv => kv.Value > DeprivationThresholdSteps)
            .Select(kv => kv.Key)
            .ToList();

        return OperationResult<List<string>>.Ok(deprived);
    }
}
```

**Experiment 4A — Robustness to a distribution shift:**

Configuration:
- Dataset: WikiText-103, split into topic clusters through K-Means (subproject 14)
- Steps 0–5000: training on the full dataset
- Steps 5000–15000: deprivation — remove the mathematics and computer clusters
- Steps 15000–20000: return all clusters

Measurements in three configurations:
1. Without the astrocyte layer (baseline)
2. With the astrocyte layer (dynamic mask, without the deprivation reaction)
3. With the full astrocyte layer, including DeprivationDetector

| Metric | What it shows |
|---|---|
| Perplexity on the deprived clusters during the deprivation period | How much the model "forgets" |
| Perplexity after the data are returned (steps 15000–16000) | How quickly it recovers |
| Activity of the heads during the deprivation period | Whether the resources were reallocated |

**Experiment 4B — Catastrophic forgetting:**

Standard test: train on topic A, then on topic B, check topic A.

Expectation: with the astrocyte layer the degradation on topic A should be smaller, because:
- The slow layer remembers the patterns of topic A through the long time window
- During training on topic B, the heads responsible for topic A are not completely overwritten

---

## Structure of the new code

```
ExperimentRunner/
└── AstrocytePipeline/
    ├── Monitoring/
    │   ├── ActivationStatisticsMonitor.cs  — collection of statistics at every step
    │   ├── TimeWindowAggregator.cs         — three sliding windows (100/1000/10000)
    │   ├── ActivationSnapshot.cs           — a snapshot of one step for passing to the slow layer
    │   └── RunningAverage.cs               — a running average for each head
    ├── Topology/
    │   ├── DynamicGraphMaskUpdater.cs      — rewrites the CSR mask on the basis of statistics
    │   ├── TopologyUpdateScheduler.cs      — decides when to update (interval vs divergence)
    │   └── AdaptiveMaskBuilder.cs          — builds a new mask with different radii for the heads
    ├── SlowLayer/
    │   ├── AstrocyteLayer.cs               — the asynchronous slow layer
    │   ├── WindowDivergenceComputer.cs     — measures the divergence between the time windows
    │   └── TopologyOptimizer.cs            — makes the decision about rebuilding the topology
    ├── Deprivation/
    │   ├── DeprivationDetector.cs          — detects the absence of concept families
    │   ├── CapacityReallocator.cs          — reallocates the capacity of heads under deprivation
    │   └── DeprivationExperimentSetup.cs   — creates a modified dataset for the test
    └── Tests/
        ├── ActivationMonitorTests.cs
        ├── DynamicMaskTests.cs
        ├── AstrocyteLayerIntegrationTests.cs
        └── DeprivationExperimentTests.cs
```

---

## Expected results by phase

| Phase | Experiment | Expected result | If not, what it means |
|---|---|---|---|
| 1 | Graph batching and head entropy | Lower head entropy with graph batching | Graph RAG does not perform a coordinating function |
| 1 | PageRank vs attention weights | Spearman correlation > 0.4 | PageRank does not capture the real importance of tokens |
| 2 | Static vs dynamic mask | Convergence 5–15% faster | The static wastefulness of heads is insignificant |
| 2 | Idle heads | Fewer heads with mean < 0.01 | The dynamic mask does not help specialization |
| 3 | Adaptation to a shift | Perplexity recovers in 200–500 steps instead of 1000–2000 | The slow layer does not detect the shift in time |
| 4 | Deprivation reaction | The model with DeprivationDetector loses < 10% on the deprived topics | Concept families do not correlate with heads |
| 4 | Catastrophic forgetting | Degradation on topic A is 2× smaller with the astrocyte layer | The long window does not preserve the needed patterns |

---

## Connection with the existing subprojects

| Subproject | Role in this plan |
|---|---|
| 03 Transformer | The fast layer: receives and applies the mask |
| 04 Training Loop | Modified to pass activation snapshots to AstrocyteLayer |
| 07 Graph Engine | The link graph: the source of the initial topology |
| 08 Graph RAG | Experiment 1A: tested as an astrocyte analogue |
| 14 K-Means | Concept families for DeprivationDetector |
| 28M CSR Sparse | Storage and fast update of the sparse attention mask |
| X-01 Brick D | The base implementation of sparse attention: the starting point |
| X-01 Brick B | Graph batching: used in Experiment 1A |

---

## Order of implementation

**First of all, phase 1:** instrument the existing code to collect activation statistics. This is cheap (one `.RecordStep()` call per forward pass) and immediately gives data for all later experiments.

**Second step, phase 2:** `DynamicGraphMaskUpdater`. This is an extension of the already implemented brick D from X-01. The most tangible check of the main hypothesis.

**Third step, phase 4 (deprivation):** earlier than phase 3, because it is the most concrete and verifiable experiment. A dataset with deprivation is easy to create, and the result is easy to measure.

**Last, phase 3 (the full asynchronous layer):** the most complex in engineering terms — it requires correct synchronization between threads. Implement it only if phases 1–2 showed positive results.

---

## Why this matters beyond this project

A real astrocyte layer is the first step towards **homeostasis** in AI systems. Existing models know nothing about their own state: they do not notice that they are "tired", do not see that one module is overloaded, do not feel that they have not received a certain type of data for a long time.

A slow layer that accumulates the global state of the system over thousands of steps and uses it for structural rebuilding is an architectural primitive that does not yet exist in any published approach.

If the experiments confirm even part of the hypotheses, this is ready material for a paper.

---

*Experimental plan X-03 v1.0 — testing an astrocyte analogue: a slow global layer on top of a fast transformer. Related to X-01 and X-02. Does not concern XIIGen.*
