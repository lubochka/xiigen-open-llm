# Progressive training — Experimental plan X-04 v1.0
## Five stages: the model takes part in creating its own next training data
## Solution: LlmFromScratch.sln

**Related to:** X-01 (accelerated training), X-02 (three pipelines), X-03 (astrocyte analogue)\
**This document does not concern XIIGen.**

---

## The main idea — three nested loops

Instead of one big training run on the whole dataset: three loops of different scale:

```
Outer loop (stages 0–4, days–weeks):
  Each stage produces a better model
  Each better model produces better training data for the next stage

Middle loop (self-improvement inside stage 3, hours):
  The specialist generates code → the compiler checks → we add it to the corpus
  The base model rates the quality → we select the best
  We redistribute resources to the weak families

Inner loop (astrocyte layer, every K steps):
  Activation monitor → topology update → next 100 steps
```

Key observation: the model does not need to see all the data at once. It needs to see the right data at the right moment. This is exactly how a human learns: they do not read the whole library at once, they start with the simple and gradually move to the complex.

---

## Stage 0 — Foundation (1–2 days, without a model)

**What happens:** deterministic data processing. There is not a single neural network yet.

Tasks:
1. Run all the code through the compiler-RAG pipeline (Plan X-02, Pipeline 1)
   - Roslyn → lexer → AST → semantic graph
   - Result: each function = a structured node with a type, a pattern, a family

2. Train a BPE tokenizer with a technical vocabulary (Plan X-02, Pipeline 3)
   - Preliminary vocabulary: technical terms as reserved merges
   - Result: `O(n log n)` = one token, `async/await` = one token

3. Run K-Means on static embeddings (subproject 14)
   - Use GloVe or word2vec pre-trained weights as the initial embeddings
   - Get 5,000 conceptual families
   - Result: each token knows its family before training starts

4. Build semantic objects (Plan X-01, Brick A)
   - FrameNet + SRL + WordNet + K-Means cluster + PageRank
   - Result: each token = a structured object, not a number

**Criterion for moving to Stage 1:**
- All corpus files are indexed into the AST graph
- Semantic objects are created for the whole vocabulary
- Training shards are written in uint16 format

---

## Stage 1 — First working model (2–4 hours of training)

**What happens:** training a small model on only two or three of the simplest conceptual families.

Why start small?
- A model trained on 5% of the data in 3 hours can already do useful work
- It immediately starts helping with data preparation for the next stage
- Errors are cheaper to find on a small model than on a big one

Which families to choose first: conceptual families with the highest PageRank and the lowest variance, the most "typical" patterns that occur everywhere. Candidates: error handling, logging, utilities.

**The model's first participation in its own training:**

```csharp
// Stage1ModelContribution: how the stage 1 model helps prepare the stage 2 data
public class Stage1ModelContribution : BaseService
{
    private readonly IModelProvider stage1Model;

    // Estimate the difficulty of a training example for stage 2.
    // Simple examples (confident prediction) go to the start of the curriculum.
    // Hard examples (uncertain prediction) go to the end.
    // This idea comes from Active Learning: the model itself says where it needs help.
    public async Task<OperationResult<double>> ScoreDifficultyAsync(
        string codeExample)
    {
        // Run the example through the model and get the probability of the next token
        var logits = await stage1Model.ForwardAsync(Tokenize(codeExample));

        // Entropy of the distribution = a measure of uncertainty
        // High entropy → the model does not know what comes next → a hard example
        // Low entropy → the model is confident → a simple example
        double entropy = ComputeEntropy(Softmax(logits));

        return OperationResult<double>.Ok(entropy);
    }

    // Find the training examples on which the model is most uncertain.
    // These are exactly the examples to add to the stage 2 corpus first.
    // This is "active learning": the model shows where it needs to be trained.
    public async Task<OperationResult<List<string>>> GetHighestPriorityExamplesAsync(
        List<string> candidateExamples,
        int topK)
    {
        // Estimate the difficulty of each example
        var scores = new List<(string example, double difficulty)>();
        foreach (var example in candidateExamples)
        {
            var score = await ScoreDifficultyAsync(example);
            scores.Add((example, score.Value));
        }

        // Return the top K hardest: these are exactly the ones to train on next
        var topExamples = scores
            .OrderByDescending(s => s.difficulty)
            .Take(topK)
            .Select(s => s.example)
            .ToList();

        return OperationResult<List<string>>.Ok(topExamples);
    }
}
```

**Criterion for moving to Stage 2:**
- Loss on the training families < 2.5
- The model correctly completes >70% of simple completions in the trained families
- A list of priority examples for Stage 2 is ready (scored by difficulty)

---

## Stage 2 — Specialists (in parallel, 1–2 hours per specialist)

**What happens:** LoRA continued training on each conceptual family separately.

Why specialists instead of one big model?
- The authentication specialist sees only authentication patterns: its corpus is 50 times cleaner
- The specialist writes better authentication code than a general model trained on everything at once
- When the specialists disagree with each other on a borderline example, this is a signal for DPO

**DPO loop through the specialists:**

```csharp
// SpecialistDpoPairGenerator creates preference training pairs
// using disagreement between specialists as a quality signal.
public class SpecialistDpoPairGenerator : BaseService
{
    // Generate a DPO pair (preferred answer, rejected answer)
    // for the given prompt using two specialists.
    //
    // Idea: if the authentication specialist and the base model
    //       give different answers to a question about authentication,
    //       the specialist is usually right.
    public async Task<OperationResult<DpoPair>> GeneratePairAsync(
        string prompt,
        IModelProvider domainSpecialist,
        IModelProvider baseModel)
    {
        // The specialist generates the "preferred" answer
        var specialistResponse = await domainSpecialist.GenerateAsync(prompt);

        // The base model generates the "rejected" answer
        var baseResponse = await baseModel.GenerateAsync(prompt);

        // If the answers are very similar, skip (not an informative pair)
        double similarity = ComputeTextSimilarity(
            specialistResponse.Value!, baseResponse.Value!);

        if (similarity > 0.85)
        {
            return OperationResult<DpoPair>.Fail(
                "Responses too similar — not a useful preference pair.",
                "PAIR_TOO_SIMILAR");
        }

        // The compiler checks the correctness of the code in both answers
        bool specialistCompiles = CompilerCheck(specialistResponse.Value!);
        bool baseCompiles = CompilerCheck(baseResponse.Value!);

        // Only if the specialist's answer compiles and the base model's does not is it a reliable pair
        if (!specialistCompiles || !baseCompiles)
        {
            return OperationResult<DpoPair>.Fail(
                "One or both responses failed compilation — unreliable pair.",
                "COMPILATION_FAILURE");
        }

        return OperationResult<DpoPair>.Ok(new DpoPair
        {
            Prompt   = prompt,
            Chosen   = specialistResponse.Value!,   // the specialist is preferable
            Rejected = baseResponse.Value!           // the base one is rejected
        });
    }
}
```

**Criterion for moving to Stage 3:**
- Each specialist outperforms the base model on its own family
- >1000 DPO pairs generated per specialist
- A human reviewer checked a random sample of 50 pairs: >80% agree with the choice

---

## Stage 3 — Self-improvement loop (days–weeks, iterative)

**What happens:** the specialists generate synthetic examples, the base model rates the quality, good examples extend the corpus, the base model is retrained.

This is the most powerful part of the whole system. Each iteration enlarges the corpus 2–5 times.

**Three types of synthetic data that the model generates for itself:**

Type 1 — Synthetic code (the compiler as a filter):
```
The specialist generates a function → Roslyn checks → it compiles → we add it
```

Type 2 — Augmented documentation (Pipeline 2 as a filter):
```
The specialist writes code → Pipeline 2 generates documentation → Pipeline 3 annotates
→ if the documentation is technically accurate → the pair (code, documentation) goes into the corpus
```

Type 3 — Refactoring examples (two specialists as a filter):
```
Specialist A writes code → Specialist B improves it → if B is better by the metric → the pair goes into DPO
```

**Role of the astrocyte layer in the self-improvement loop:**

```csharp
// SelfImprovementOrchestrator coordinates the self-improvement loop.
// The astrocyte layer (from plan X-03) decides what to generate next.
public class SelfImprovementOrchestrator : BaseService
{
    private readonly AstrocyteLayer astrocyteLayer;
    private readonly DeprivationDetector deprivationDetector;

    // One self-improvement cycle: choose a family → generate → check → add
    public async Task<OperationResult<int>> RunOneIterationAsync(
        List<IModelProvider> specialists,
        IModelProvider baseModel)
    {
        // The astrocyte layer says which families are "weak" right now
        // (have not received training examples for a long time or show a high loss)
        var weakFamilies = await astrocyteLayer.GetWeakConceptFamiliesAsync();

        // The deprivation detector says which families have almost never appeared in the latest batches
        var deprivedFamilies = await deprivationDetector.GetDeprivedFamiliesAsync();

        // Choose the families that are both weak AND deprived
        // These are exactly the families that need the most data
        var priorityFamilies = weakFamilies.Value!
            .Intersect(deprivedFamilies.Value!)
            .ToList();

        int addedExamples = 0;

        // For each priority family, ask the specialist to generate examples
        foreach (var family in priorityFamilies)
        {
            var specialist = FindSpecialistFor(family, specialists);
            var syntheticExamples = await GenerateSyntheticExamples(specialist, family);
            var validatedExamples = await ValidateWithCompiler(syntheticExamples);
            await AddToTrainingCorpus(validatedExamples);
            addedExamples += validatedExamples.Count;
        }

        return OperationResult<int>.Ok(addedExamples);
    }
}
```

**When to stop Stage 3:**
- Adding new synthetic examples no longer improves the perplexity on the validation set
- The quality of the generated examples plateaus (the compiler rejects >60% of generations)
- Or: we reached a good result by our metrics → we start Stage 4

---

## Stage 4 — Continuous training with the astrocyte layer (ongoing)

**What happens:** the model learns from the production data stream without full retraining.

Three key principles:

**Principle 1 — Gradual addition, not replacement:**
New data do not replace the old knowledge: they are added to it. The long time window of the astrocyte layer (10,000 steps) remembers the distribution of the previous stages and "holds back" the topology from fully rebuilding itself for the new data.

**Principle 2 — Deprivation as a signal, not a problem:**
When a certain pattern disappears from the input data stream, this does not mean that it must be forgotten. It is a signal to the deprivation detector: keep the capacity of the heads for this pattern, do not redistribute it. The model remembers authentication patterns even if the last 1000 batches were only about UI.

**Principle 3 — Specialists as long-term memory:**
The specialists from Stage 2 are not retrained in Stage 4. They remain as "preserved experts", always available through RAG when the base model is not sure about a specialised question.

---

## Comparison with the usual approach

| Parameter | Usual training | Progressive approach |
|---|---|---|
| When the first working result appears | After full training (days–weeks) | After 3–4 hours (Stage 1) |
| Size of the initial dataset | 100% of the corpus | 5–10% (the simplest families) |
| Participation of the model in creating data | No | Starting from Stage 1 |
| Catastrophic forgetting | A constant problem | Mitigated by the long window of the astrocyte layer |
| Moving to new data (a new framework) | Retraining or drift | Continuous adaptation in Stage 4 |
| Inspectability | Hard: one big model | Easy: the specialists are separated by domain |

---

## Expected results

| Stage | Time | Perplexity | What the model can do |
|---|---|---|---|
| 0 | 1–2 days | — | Structured corpus is ready |
| 1 | 2–4 hours | 120–180 | Fills in code in 2–3 families |
| 2 | 6–14 hours | 80–100 (specialists) | Expert in each family |
| 3 | Days–weeks | 50–70 | Quality × data volume |
| 4 | Ongoing | Improving | Adapts without forgetting |

---

## Implementation — order

1. Instrument the Training Loop (subproject 04) to record snapshots of activations
2. Add `Stage1ModelContribution.ScoreDifficultyAsync`: active learning
3. Add `SpecialistDpoPairGenerator` on top of the existing DPO (subproject 11)
4. Add `SelfImprovementOrchestrator`: it coordinates Stage 3
5. Integrate `AstrocyteLayer` from plan X-03 as the orchestrator of Stage 4

Subprojects involved: 01, 03, 04, 05, 06, 07, 08, 10, 11, 13, 14, 18, X-01 Bricks A/D/F, X-02 Pipelines 1/2/3, X-03 all of it.

---

*Experimental plan X-04 v1.0 — five stages of progressive training where the model takes part in creating its own data starting from Stage 1. It does not concern XIIGen.*
