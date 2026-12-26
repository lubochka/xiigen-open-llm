# EXPERIMENT-RESULTS-MAP.md — E01-E50 validated results

Last updated: 2026-05-01 (59 runs including V2 variants — 30 PASSED, 5 SCALE_UP, 27 FAILED)

## Validated for production use

| Experiment | Component | Delta | Use in |
|---|---|---|---|
| E01 | AstTokenizer | +93% perplexity | 12.SemanticCompiler Compression/ |
| E03 | N-gram (bigram→trigram) model | +64% perplexity | 12.SemanticCompiler Compression/ |
| E04 | BM25 (Best Match 25) search | +100% recall@3 | 22 AstRelevanceRanker |
| E05 | Syntax filter | +30% top1_accuracy | 12.SemanticCompiler Compression/ |
| E08 | SyntaxRoles | +56% top1_accuracy | 22 TaskDecomposer |
| E09 | K-NN (K-Nearest Neighbours) structural | +45% top1_accuracy | 22 AstRelevanceRanker |
| E10 | Regex prep | +26% parse speed | 09.Inference |
| E11 | Step speed | +54% ms_per_step | 09.Inference, 22 ContextWindowManager |
| E12 | Matrix optimization | +43% benchmark_ms | 33.MatrixAlgorithms |
| E15 | Semantic tokenizer | +10% perplexity | 12.SemanticCompiler Compression/ |
| E16 | Synonym collapse | +8% perplexity | 12.SemanticCompiler Compression/ |
| E17 | Logic predicates | +97% perplexity | 12.SemanticCompiler Compression/ |
| E18 | PatternClassifier | +15% top1_accuracy, 95% domain | 12 RouteClassifier, 22 |
| E19 | Complexity router | +18% binary_accuracy | 12 RouteClassifier |
| E21 | BoundaryDetect | +143% boundary_accuracy | 22 TaskDecomposer |
| E23 | TemplateBeautifier | +833% template_match_rate | 12 Beautification/ |
| E25 | PatternClassifier (SVO/SOV/VSO) | +155% top1_accuracy | 12 Translation/ |
| E26 | ContextualDictionary | +150% disambiguation_accuracy | 12 Translation/ |
| E27 | PatternReorderer | +250% exact_match_rate | 12 Translation/ |
| E32 | EpisodeDecomposer | +11% count_accuracy | 15 OrchestratorModel |
| E34V2 | Hybrid BM25+K-NN matcher | +8% hit_at_1 | 22 AstRelevanceRanker |
| E35 | DependencyDetector | +30% dependency_accuracy | 22 AgentOrchestrator, 15 |
| E38V2 | SkillRetriever (fair K=5 baseline) | +100%, 86% load reduction | 22 ContextWindowManager |
| E38 | SkillRetriever (precision_at_5_fair) | +100% | 22 ContextWindowManager |
| E39 | QualityOrchestrator | +20% check_f1 | 22 QualityOrchestrator |
| E40V2 | TrustScorer (StratifiedSplit) | +50% trust_accuracy | 22 TrustScorer |
| E41 | IdleDetector | +100% idle_accuracy | 16 AutonomousLearning |
| E43 | ReplayBuffer 70/30 | +23% retention_accuracy | 16 AutonomousLearning |
| E49 | OrchestratorExpander | +44% dependency_accuracy | 17 DynamicDomains, 22 |
| E50 | DomainGraphClosure | +75% final_edge_delta | 17 DynamicDomains |

## Scale-up required (needs more data — SCALE_UP status)

| Experiment | Reason |
|---|---|
| E14 | ContextAction K-NN: data too separable at Tier 3 |
| E20 | StackDetector: synthetic data 100% trivial at Tier 3 |

## Failed — architectural finding

| Experiment | Why |
|---|---|
| E06 | PageRank MRR (Mean Reciprocal Rank): -22% — BM25 simpler and better |
| E07 | Structural context token: -13% — adds noise to K-NN vectors |
| E13 | Method K-NN: 0% — methods too short to embed meaningfully |
| E22 | DatasetRouter: +1% macro_f1 — only 3 languages in Tier 3, needs TS+PY |
| E24 | AttributedRouter: -37% — noise ratio increases with attribution |
| E28-E31 | ContinuousLearning: bigram (B-gram) cannot show gradient signal |
| E33 | StopSignalDetector: 0% after self-healing fix — trivially solvable data |
| E36 | FeedbackCorrector: 0% — pattern matching too rigid |
| E37 | MergerSynthesizer: 0% — all candidates equal quality |
| E40 | TrustScorer: 0% — seed-42 collapse; fixed in E40V2 with StratifiedSplit |
| E42/V2 | DiskManager: knowledge_retention=1.00 baseline, no room to improve |
| E44/V2 | DatasetWeighter: -98% with ×10 constant; needs gradient proxy |
| E45/V2 | CurriculumOrganizer: 0% — curriculum order indistinguishable at Tier 2 |
| E46 | ConfidenceGate: 0% — data too separable, both thresholds achieve 1.00 |
| E47 | ModelHubSearcher: -8% — exact tag match beats BM25 on overlapping queries |
| E48 | DomainBootstrapper: 0% — warm start = cold start at Tier 2 |

## Key architectural findings

- **E20 CRITICAL:** StackDetector MUST run before E15 normalization — markers destroyed otherwise
- **E44 CRITICAL:** max_weight = total_examples / (num_classes × rare_examples) — constant ×10 caused forgetting
- **E40:** StratifiedSplit required for all experiments with fixed random seed
- **E34V2:** BM25 + K-NN fusion beats either alone — D-10 in DECISIONS-LOCKED.md
- **E33:** Self-healing distribution can flip PASSED→FAILED if both arms reach 1.00 trivially

## Note 31.10.2026 — the E28 memory of transitions is separated by project

A transfer of the measured result of experiment 72 "a project condition in the memory of transitions"
(report `experiments-v2/RP01-MICRO/P7201/results/attempt-0001/report.md`:
the exam 3 of 4 → 4 of 4, the control of lessons 9 of 12 → 12 of 12, 4 rows were
gained, zero lost, the price is 46 bytes of state and 1 224 bytes of allocations in
training). The rows of the tables above did not change.

Three things were changed in `35.ExperimentsV2/Experiments/E28ProjectAdaptor.cs`:

1. the extracted pairs of predicates carry the name of their project; before, the
   belonging of a file to a project was lost before the memory was built;
2. the key of the memory of transitions became composite, "project plus current predicate":
   a common key put the observations of two projects into one record and for a request of
   one project returned verbatim the law of the other;
3. when there is no record, the answer no longer coincides with the lawful label 0
   ("a check for empty"): the flag "a record was found" is returned separately,
   therefore a refusal is distinguishable from a prediction.

A consequence for the figure of experiment E28 itself: the "tuned" memory of project A
no longer answers requests of project B with a law that is foreign to B but goes to the
fallback path and gets the law of its own project, therefore the former difference between the
arms on this input disappears. The former difference was created exactly by this
collision of keys. Assigning a real project feature independently of
the order of the list of files is a separate sub-case of card P72 ("check label
construction"), it was not measured and is not done by this transfer.

Permanent coverage: `Tests/ExperimentFixes/ProjectKeyedTransitionMemoryTests.cs`.

## Note 31.10.2026 — the current action returned into the address of the memory of a transition

A transfer of the measured result of the experiment "the address of the cache memory for predicting the next
predicate" (experiment number P47-PRIMARY-01, sub-case P47.1; report
`experiments-v2/RP01-MICRO/P4701/results/attempt-0001/report.md`: the exam
4 of 4 → 4 of 4, the training controls 8 of 12 → 12 of 12, destructive collisions of
addresses 4 → 0, zero lost right rows). The rows of the tables above did not change.

What was wrong. The address of the memory was only the portrait of the file, the shares of the kinds of
actions in this file. There is one portrait for the whole file, while there are many questions to the file:
"what goes after the check for an empty reference?" and "what goes after returning a
value?" got into one row of the memory. Several answers were recorded, while the
earliest record always answered, because with equal similarity the reading
keeps the one that it met earlier. The other records physically lay in the
memory, but their turn never came.

One thing was changed in `35.ExperimentsV2/Experiments/E30PredicateCache.cs`:

1. the address of the memory is now built for EVERY pair "the current action and the next one"
   and not one for a file: a block of the current
   action (22 positions) is added to the portrait of the file (22 positions), 44 positions in total. The predicted action is not
   part of the address in any form, otherwise the memory would read the answer from the question itself;
2. the width of the block is 22 and not 6 from the set of the experiment: the data of the experiment contained only
   the numbers 0-5, while the code parser numbers predicates from 0 to 21. A block of width 6
   would silently lose the higher numbers. The plan directly forbids carrying "6" over as a
   universal size of the product's vocabulary of predicates;
3. a number of the current action outside the range 0-21 leaves the block at zero but is
   counted and gets into the notes of the experiment result as a separate warning:
   such pairs are not dropped silently.

The similarity threshold 0.85, the measure of distance, `PredicateCache` itself (writing, reading,
assembling the portrait of a file) and the common mechanism of approximate neighbour search did not
change: the file `35.ExperimentsV2/Infrastructure/PredicateCache.cs` stayed
byte for byte the former one.

The status of the transfer is **CONDITIONALLY_PRODUCT_BINDING**, in words: this is a correction
of an experimental consumer. The move to the product requires assigning a real
consumer and showing its chain training → address → search → answer. While no such
consumer is found, one must not write "all mechanisms of neighbour search
are corrected". A product defect does not follow from the name of a file in project 21.

What the transfer does not prove. The new address must not be passed off as a continuation of the old
memory with the same schema identifier: a change of the schema needs an agreed
recoding of the saved lessons or an explicitly incompatible format, and experiment P47 did not
prove the loading of this structure in a new process (this memory has no saving of state
at all). Isolation between projects is not proven: the similarity of another project's addresses is
0.833333 with the threshold 0.85, that is, the separation rests on the threshold and not on the
structure of the address. Experiment E30's own figure on a real set of files
was not rerun after this edit, therefore the direction of its change is not
measured.

A trace for the former evidence: experiment P47 connects this file directly by its
product path and compares its fingerprint before the run. The fingerprint changed
(it was `291784f0af4fce68…`, it became `fdbf17d530779f9b…`), therefore a repeated run of
attempt-0001 will stop at this comparison. This is expected, and the recorded
results of that attempt stay historical evidence. The files of the experiment did not
change.

Permanent coverage: `Tests/PredicateTransitionAddressLearningTests.cs` (nine
checks on the exact data of the experiment plus a check of the connection in the real path
of the product). The journals of the four runs are in
`experiments-v2/_runners/FIX-E30-PREDICATE-ADDRESS-attempt-0001/`.
