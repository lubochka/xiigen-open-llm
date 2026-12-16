# A short calibration and training on programmatically created pairs

## A diagnostic of the first token choice — 16 October 2026

The separate explicit command `first-decision-enru` compares C50 and C100 on the already disclosed `enru-e01` without reading the chosen/rejected answers. This is a new diagnostic launch with one token per state and not a repetition of the former exam of 128 tokens. The exact SHA256 of the panel, the 70 UTF-8 bytes of the prompt and both checkpoints are fixed; `MaxNewTokens=1, temperature=0, topK=0, topP=1, seed=20261014`. The load of every arm creates an independent model context through the former `LoadModels`/`OpenStudent`; the generation creates a fresh KV cache. Two arms give two prefills and two choices of the sampler, without a decode continuation, training, a scorer, an external author or a grader.

The opt-in observation is inside the same `TextGenerator.GenerateCore`: a private copy of the final float32 logits is taken before the acting sampler, the actually chosen token ID after it. The ordinary `Generate`/`GenerateDetailed` and the schema `TextGenerationReceipt` are kept. The weights of the checkpoint, all parameters and the tokenizer are checked before/after; the keys and keyed values of the base/adapter are saved separately. The full vectors, their little-endian raw bits/SHA256, the input token IDs, the top-5, the gap top-1/top-2, a check of the real choice against the argmax with the first index at a tie, the source/runtime pins and the times are in the create-only directory `.kiro/xiigen-slices/work/results/RP01-first-decision-20261016/<new-run-id>`. `issued.json` and the separate arm intents are recorded before the calls. There is no repetition/overwrite; an unknown partial effect is first compared by hand. Ctrl+C is kept, there is no hidden timeout or RAM threshold.

The comparison reports the exact raw-bit equality, the maximum absolute difference of the logits and of the log-softmax stably computed in double. A uniform shift of the raw logits is classified separately, because it does not change the probabilities. There is no scientific acceptance threshold; even a non-zero difference of the distributions with the former argmax does not prove useful training. One token ID can be decoded into an invalid separate UTF-8 fragment. The process's own memory/the GC limit are not passed off as the memory of the whole PC or a hard limit of the process. The old answers and grades do not change.

```powershell
dotnet tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll first-decision-enru C:/Projects/llm_mvp_core <frozen-panel-free4.jsonl> e5f7a31f28cad6d0dd2de31843bb1efa55d06f57cf881cce84d9418f288861a8 <new-run-id> <C50.bin> 6f4d0284ea823ba99932b0f28576855c14205703115b48c983c7a9f03749179b <C100.bin> 3acb5a9080d0454942c261eca4c1b886aab011db83729947509be4463785fab5
```

The only issued paired launch `paired-20261016-01` ended with the native exit 0: [comparison.json](../../.kiro/xiigen-slices/work/results/RP01-first-decision-20261016/paired-20261016-01/comparison.json). Actually 2 prefills, 2 choices and 0 decodes; both chosen IDs are `388` and match the argmax. The status is `CHANGED_DISTRIBUTION_SAME_ARGMAX`: max |Δlogit| `0.01064920425415039`, max |Δlog-softmax| `0.010844490962134579`; the raw bits differ, the shift is non-uniform. There are 629 finite logits in both states; the aggregate state of the 39 base tensors matches between the arms, the aggregate state of the 16 adapter tensors differs, inside every arm all parameters and the checkpoint before/after are unchanged. The useful quality was not evaluated.

The load of C50/C100 is `1766.8644/1399.6138 ms`, prefill — `438.3026/305.9748 ms`, the intervals of an arm from the beginning of the load to the building of the completed receipt are `2497.5008/1934.505 ms`. The paired interval from the issuing of the intent to the building of the comparison is `4700.318 ms`; it excludes the preliminary reading/pinning and the final record of the comparison. These nested times are not summed as independent expenses. The peak working set of its own process by the end of the second arm is `565198848 bytes`. The saved `rawBitsInt32` allow the exact float32 to be restored; when recomputing from the decimal JSON `values` a rounding to float32 is first required.

## The actual result of two domains — 16 October 2026

EN→RU500 really continued the full C# state 50→100: 500 unique pairs, 50 new updates, 39 unchanged base tensors and 16 LoRA tensors that changed in a finite way. The reference stayed a separate frozen copy of C50; the saved weights/optimizer/RNG were reopened and compared. This is a change of parameters and not a proof of a useful skill.

The independent blind evaluation was frozen before the arms were disclosed. For the four EN→RU cases the average share of fulfilled semantic clauses stayed `0→0`, fully right answers `0/4→0/4`, invalid `4/4→4/4`. The denominators of the cases are 2,3,3,3. Critical contradictions cannot be evaluated from an incoherent answer; the absence of a recorded contradiction does not mean correctness. The average preference margin over 20 cases changed `0.012293052673339844→0.012403059005737304`, paired Δ `+0.00011000633239746093`; chosen-preferred stayed `12/20→12/20`. This is a small shift of preference, without a shown semantic improvement.

Three C# retention answers matched the saved C50 answers byte for byte. Their old frozen grades are linked again with the exact original JSON and UTF-8: `0/3→0/3` right, all three invalid. There was no new grading or baseline Generate for identical bytes. Such a result does not prove the preservation of an originally useful skill. The original B0 was random and untrained; this is a limitation of the source and not a proof of the only cause of the failure. The panel is now disclosed for diagnostics and is not a new future blind confirming exam; 500 rows do not mean 500 independent semantic families.

Actually performed: EN→RU `80 scorer/8 Generate` and C# retention `6/3`. Main product whole — `2330.1254304 s` (owner native wall `2330.4531116 s`); four EN→RU processes, `183.1306279 s`, retention — `23.3167834 s`. The sum of the owner native wall is `2536.9005229 s`, product clocks — `2535.3445335 s`; the peak of its own process is `2430550016 bytes`, not of the whole PC. The nested savings are not added repeatedly. The inner compute stays `NULL_NOT_INSTRUMENTED`; orchestration, data preparation and the API cost are `NOT_TOTALIZED` and not zero. A comparison of different C#/EN→RU loads does not prove a whole-training speedup. `MaxAnswerChars=4096` does not cut the text: native kept the full answers, there are no excesses of 4096; the examiner separately left truncation/limit over the raw as UNKNOWN.

The result: `PARAMETERS_CHANGED_PREFERENCE_MARGIN_ONLY_NO_SEMANTIC_IMPROVEMENT`, `RESEARCH_ONLY_NOT_ADOPTED`. The current limited volume of the execution of RP01 is performed: two campaigns of 500 pairs, a check of the preservation of former answers and a public comparison of the memory tolerance 05C; the independent factual check is finished. A useful improvement of free answers is not established, both neural candidates stay RESEARCH_ONLY_NOT_ADOPTED. This is the end of the current experiments and of a narrow correction and not the readiness of the whole platform. [The independent factual check of RP01 and 05C](../../.kiro/xiigen-slices/work/results/RP01-05C-domain-law-20261016/independent-review/review.md). [Scientific result](../../.kiro/xiigen-slices/work/results/RP01-enru-continuation-20261016/runtime-20261016-01/analysis-20261016-01/scientific-result.json), [pure-file checker](../../.kiro/xiigen-slices/work/results/RP01-enru-continuation-20261016/runtime-20261016-01/analysis-20261016-01/recompute-scientific-result.js), [hash/binding proof](../../.kiro/xiigen-slices/work/results/RP01-enru-continuation-20261016/runtime-20261016-01/analysis-20261016-01/analysis-proof.json), [native custody](../../.kiro/xiigen-slices/work/results/RP01-enru-continuation-20261016/runtime-20261016-01/runtime-custody-packet.json). The repetition of the pure-file check: `node <checker-path> --verify`; it does not call the Student or the grader. The commands below are kept as the contract of a performed launch and not as a permission to repeat it.

## Measuring the phases in the next permitted launch — 16 October 2026

A separate observation `DpoStepVectorTiming` is added to the acting `StepVector`. The old call without this argument and the serialization `DpoMetrics` are kept. This offline runner switches the observation on for every new call: `training_step_phases` appears in `stages.jsonl`, and in the new `receipt.json` there is `stepVectorTiming` with a summary and separate attempts. The change does not launch training and does not permit a repetition of an old attempt. The old receipts and the results above are not changed; the internal times absent in them stay unknown.

For reference and policy one helper call means one forward of **one side** of a pair together with the count of its likelihood; for backward it is the building of the gradient of the logits and the backward pass of one side. With N successfully processed `DpoVectorBatch` 2N finished calls of each of these phases are expected, while `ApplyOptimizer` is called once per whole set. The number of sets, of sides of a pair and of optimizer updates must not be substituted for one another.

`applyOptimizer` measures the whole existing helper: the check of the recipient before and after AdamW, the choice of parameters and the update itself. The subsequent `ZeroGrad` is not part of this phase. The pure time of the AdamW core is still not measured: `uninstrumented.optimizerOnlyMilliseconds=null`. The external `ElapsedMilliseconds` of an attempt includes the admission, the snapshot, the publication and the release of resources; the existing `training_step_total` has its own external boundaries of the journal. The internal intervals are contained in these external times and are not added to them repeatedly. Separate overheads and the remainder of the external time are not automatically ascribed to the phases.

Every phase reports `startedCalls`, `completedCalls`, `incompleteCalls` and the sum of the time of **only finished** helper calls. If not a single one finished, the time is `null`; an unfinished call receives no invented time. Fully finished phases are saved even with a subsequent refusal of the publication and a rollback. `THREW` describes the outcome of the call but does not by itself establish the state of commit/rollback; the former transaction receipts are kept for it. The summary includes the performed work of all attempts, including cancelled effects.

Inside the trainer the measurement does only a reading of the monotonic clock and an update of scalars in memory: without a callback and a disk record per pair. A new diagnostic event is recorded after the return and the increase of the completion counters; its non-fatal error is reflected in `journalWriteFailures` and does not turn a returned update into an error of the trainer. At a crash of the process the memory of the last attempt may not get into the journal; the absence of a record does not prove zero work. The check on small deterministic fixtures is an engineering check of the accounting and of the numeric compatibility, without a conclusion about a speedup or useful training.

## The continuation C# step 50 → EN→RU step 100 — 16 October 2026

The new explicit arm `train-enru` continues the **full research state** of the finished C# Main500. The calibration and C# Main500 are not launched again for it. The saved root B0 is used by the acting loader only for the canonical configuration and topology; B0 was initialized randomly and is not a pretrained model. Then all C50 base+LoRA weights are imported into separate policy/reference. The reference is a separate frozen copy of C50, declared in advance, for the whole EN→RU launch. This is research without an acceptance of the candidate into production.

The fixed source: `training-artifacts/experiments/code-documentation-simulation/simulation-csharp-main500-20261015-01`. The real bytes of the checkpoint, AdamW, RNG, state/profile, metrics, the completed marker and the receipt are checked. A source with an unknown/partial effect is refused. Through the existing `DpoContinuationProof` and `TryRestoreContinuationState` the **real step 50, all 16 keyed moment slots and the RNG** are restored, with a check of the match of the bytes after the import and a repeated check that the source is unchanged. The material, framing, summed-response objective and the permitted parameter map must match the new recipient exactly. The production accepted-manifest loader is not weakened; the research state is not passed off as a production manifest.

The EN→RU import accepts only the exact 500 rows `simulation-enru-500-v1`, `domain=en-ru`, `pair_kind=TRANSLATION`, `provenance=simulation`, SHA256 `39e462279314d1b4076a8ac25ebf4f46b4ade5649dc022f16b5425277bdffb03`. The file and the already fixed order are not rewritten. The acting translation lease uses the namespace `translation-dpo`. The single former DPO trainer receives exactly 50 minibatches of 10 pairs, one epoch, LR `1e-5`, beta `0.1`, the existing AdamW `(0.9,0.95,decay=0.01,eps=1e-8)`. The base of 39 tensors is frozen; the same 16 q/v LoRA tensors are permitted. All checkpoint/optimizer/RNG/metrics keep the **global steps 51…100**; `completedNewUpdates=50` is accounted for separately from `finalGlobalStep=100`.

The implementation was prepared without training and inference; the subsequent separate runtime work order is performed and described above. For an already issued attempt do not launch the commands below again:

```powershell
$k = 'C:/Projects/llm_mvp_core'
$cli = "$k/tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll"
$train = "$k/training-data/dpo/translation-en-ru/simulation-enru-500-v1/train500.jsonl"
$c50 = "$k/training-artifacts/experiments/code-documentation-simulation/simulation-csharp-main500-20261015-01/checkpoints/dpo_policy_step_000050.bin"
$c50sha = '6f4d0284ea823ba99932b0f28576855c14205703115b48c983c7a9f03749179b'
dotnet $cli inspect-enru-source $k
dotnet $cli inspect-enru $k $train 39e462279314d1b4076a8ac25ebf4f46b4ade5649dc022f16b5425277bdffb03 500
# First a tokenizer-only preflight of both panels from the next block; then a separate permitted launch:
dotnet $cli train-enru $k $train 39e462279314d1b4076a8ac25ebf4f46b4ade5649dc022f16b5425277bdffb03 <new-enru-run-id> 10 50 none
```

A create-new once guard links content/domain/arm independently of a new run ID. An unknown or interrupted action is not reset and is not repeated automatically. There is no common crash-resume API. The existing C# `inspect/calibrate/train/evaluate` and their former marker names are kept. `none` adds no time deadline; an explicit cancellation and an optional positive finite budget are kept.

**Before `train-enru` and the first future forward/scorer/Generate** both panels pass a tokenizer-only preflight. It reads only an explicitly passed pinned file programmatically, does not print the bodies and does not allocate `LlmModel`. It checks separate lossless prompt/chosen/rejected roundtrips, response-only masks/targets, context fit and, for the free arm, the length of every Gold answer ≤128 BPE tokens. Only hash/count/target min-max summaries are printed. A presence of ≤99 UTF-8 bytes does not by itself replace this check:

```powershell
$panel = "$k/.kiro/xiigen-slices/work/results/RP01-enru500-independent-panel-20261016"
dotnet $cli preflight-enru $k "$panel/panel-score-only16.jsonl" 6fb632366bbb0676766704cd4a7f97a1460d69b6475992fdb08ad11a8eaf5795 0
dotnet $cli preflight-enru $k "$panel/panel-free4.jsonl" e5f7a31f28cad6d0dd2de31843bb1efa55d06f57cf881cce84d9418f288861a8 128
dotnet $cli evaluate-enru $k "$panel/panel-score-only16.jsonl" 6fb632366bbb0676766704cd4a7f97a1460d69b6475992fdb08ad11a8eaf5795 <new-C0-score-id> $c50 $c50sha 0
dotnet $cli evaluate-enru $k "$panel/panel-free4.jsonl" e5f7a31f28cad6d0dd2de31843bb1efa55d06f57cf881cce84d9418f288861a8 <new-C0-free-id> $c50 $c50sha 128
dotnet $cli evaluate-enru $k "$panel/panel-score-only16.jsonl" 6fb632366bbb0676766704cd4a7f97a1460d69b6475992fdb08ad11a8eaf5795 <new-T-score-id> <saved-step100.bin> <observed-step100-sha> 0
dotnet $cli evaluate-enru $k "$panel/panel-free4.jsonl" e5f7a31f28cad6d0dd2de31843bb1efa55d06f57cf881cce84d9418f288861a8 <new-T-free-id> <saved-step100.bin> <observed-step100-sha> 128
```

The EN→RU control always explicitly chooses C50; `B0`/null are refused. Both arms use the same code, config, BPE, settings `(temperature=0,topK=0,topP=1,seed=20261014,maxAnswerChars=4096)`, one repetition. These four evaluations give 80 public calls of the scorer and 8 Generate; full20 is not evaluated additionally. The semantic evaluation is performed by an independent owner, the code does not replace it.

Free answers go by the real normal typed path: raw English → `SimulationEnRuPrompt.Build` (exactly one `Translate English to Russian:\n`) → `TranslationMachine.GetOrchestratorAsync` → `TranslationRoutingFlow` → `ResearchCheckpointEnRuAdapter` → a read-only verified full checkpoint → the existing `TextGenerator`. At the evaluation the known prefix is first extracted, then the normal route builds it anew and checks the exact framed-input SHA. A cold ordinary request accepts a separate UTF-8 file of **raw English**, without the prefix:

```powershell
dotnet $cli translate-enru $k <raw-english.txt> <new-cold-consumer-run-id> <saved-step100.bin> <observed-step100-sha> 128
```

This standalone cold command is prepared separately and is not launched automatically in the frozen exam. The first calls of `evaluate-enru` in new processes already use the same cold typed path; for the sake of proving the route no generation has to be added above the fixed eight.

The `ordinary-translation.json`/generation receipts save the raw answer, the actual checkpoint path/hash/step, raw/framed input hashes, the tokenizer/settings identity and the typed flow result. The adapter returns confidence `0`, `UNKNOWN_NOT_GRADED`; the flow keeps the raw text and `TRANSLATION_LOW_CONFIDENCE`. A mechanical generation does not prove a right translation, an improvement of the skill or adoption. The names and data of the C# consumer are not renamed to translation; the dependency stays `27→14`, there is no reverse `14→27`.

The times of whole/load/materialize/step/save/reopen are kept. The internal reference/policy forward, backward and optimizer-only stay `null / NOT_INSTRUMENTED`: the acting observer does not provide these boundaries. The nested savings are not added to the full step. The kernel benchmark below does not prove a speedup of the whole training. The independence of the 500 semantic examples is not established; the result of the current limited EN→RU exam is given above.

Below are described the saved commands of the original C# experiment; they are not an instruction to repeat an already finished training.

The command connects exact C# pairs with the single mark `provenance: "simulation"` to the existing DPO. For example, for the code `System.Console.Write(2*3);` the answer about the product 6 is preferred, while the answer about the sum 5 is rejected. Only `prompt`, `chosen`, `rejected` go into the Student; the identifiers, the description of the law and other metadata serve the accounting of data.

The executor checks the SHA256 of the whole file, the number of records, the uniqueness of identifiers, questions and triples of texts. Then the acting checks of licensing, quarantine and evidence accept the current authorization of the user for program simulation data. The existing server admission boundary creates a content-bound lease for `DeterministicGenerator`, with an empty list of external sources and a zero budget of external calls. There are no new source enums, profiles, passports of an external model or exceptions for paid answers here.

The mutating launch and its parameters are available only inside the learning build and the trusted CLI build `Rp01SimulationDpo`. The public inspect/evaluation issue no permission to change weights. The exact checks of the permitted dataset, B0, config and canonical root stay in this CLI.

```mermaid
flowchart LR
    A[Exact simulation pairs] --> B[Hash, uniqueness, the acting admission]
    B --> C[The existing BPE and response-only masks]
    C --> D[One acting DPO trainer]
    E[The immutable saved B0] --> D
    D --> F[A private candidate, optimizer and RNG]
    F --> G[A full reopening and a check of the effect]
```

The base 39 tensors are frozen; the existing 16 q/v LoRA tensors are permitted. An independent copy of B0 stays the reference during the whole launch. One `StepVector` accumulates the gradients of the chosen minibatch and calls the existing optimizer once. 500 pairs do not mean 500 updates. The trainer, the optimizer and the reference are not recreated between minibatches; the production wrapper with a limit of 1–5 steps is not changed.

First the Release is built and **one separate calibration** is performed on a pair excluded from the 500:

```powershell
dotnet build tools/Rp01SimulationDpo/Rp01SimulationDpo.csproj -c Release
dotnet tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll inspect C:/Projects/llm_mvp_core <input.jsonl> <sha256> <count>
dotnet tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll calibrate C:/Projects/llm_mvp_core <calibration-pair.jsonl> c4391d3d75432533e3faa0712119af81016312a5f1bbc85de3e46baf81f085ae <unique-calibration-run-id> 1 1
```

After an actual measurement, an independent code review and the fixing of a separate heldout protocol the parent chooses finite batch/update budgets and, if needed, a positive finite time limit. The main candidate begins from the same immutable B0 and does not continue the calibration or an old negative experiment:

```powershell
dotnet tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll train C:/Projects/llm_mvp_core <train500.jsonl> c78a620a01cd2ab1d35962eb3521a9e87ee51deeedc325dfc809112b0e035935 <unique-main-run-id> <batch-size> <ceiling-of-500-divided-by-batch-size> none
```

This is exactly one epoch: all 500 records must be finished once each. The journal separately records the actual presentations of pairs, the unique finished IDs, the issued/finished calls of `StepVector` and the optimizer step. The last argument `none` means the absence of a time limit of the main launch. Instead of it a positive finite number of seconds can be passed explicitly; then the limit is checked between transactional steps. Zero, negative numbers, NaN and infinity are rejected. The number of epochs and the exact maximum number of updates are limited in both variants. The calibration has no hidden automatic timeout. An explicit cancellation stays available through Ctrl+C.

The results are in `training-artifacts/experiments/code-documentation-simulation/<run-id>`, with a closed local access. Before the first possible update a common marker is created for the exact input hash and arm. A repetition with another run ID is also refused: an interrupted or unknown action must not be replayed automatically. The files are not deleted and not zeroed on an error. The journals and the metrics commit marker have to be compared before any further manual decision.

`stages.jsonl` contains UTC and monotonic measurements of the load/materialization, the full DPO step, the real serialization of the checkpoint, the saving of optimizer/RNG and the reopening. The serialization of the checkpoint is a nested interval of the full step, they must not be added as independent expenses. The internal forward/backward and optimizer-only are not instrumented yet and are recorded as `null / NOT_INSTRUMENTED`. The external Teacher and evaluator are not called; Student generation/scoring in the training command are not performed either. The full runtime and the CPU/RAM of the current process are recorded separately. A numeric gain of time is not claimed before a measurement.

`receipt.json` shows, key by key, the real hashes of parameters before/after, the numeric finite LoRA difference, the immutability of the in-memory reference, the equality of the saved and live weights, the reopening of optimizer/RNG. A check, a saving and a reopening are not an improvement of quality. An update of weights does not prove quality on new tasks either: this needs a separate panel fixed in advance and an independent evaluation of the answers. These commands do not publish and do not accept a candidate into production; the historical results, the original B0 and the closed exams stay with their owners.

A separate parameterized evaluation accepts a new JSONL panel frozen in advance from an independent owner. The obligatory fields of every row: `id`, `prompt`, `chosen`, `rejected`; the other fields stay with the owner and do not go into the Student. The author of the code does not create this panel and does not evaluate the meaning of the answers:

```powershell
dotnet tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll evaluate C:/Projects/llm_mvp_core <new-panel.jsonl> <panel-sha256> <unique-control-run-id> B0 B0 <fixed-max-new-tokens>
dotnet tools/Rp01SimulationDpo/bin/Release/net9.0/Rp01SimulationDpo.dll evaluate C:/Projects/llm_mvp_core <same-panel.jsonl> <same-panel-sha256> <unique-treatment-run-id> <private-candidate.bin> <candidate-sha256> <same-fixed-max-new-tokens>
```

The command uses the existing public Student likelihood with exact response masks. The average log-prob over the tokens of the answer, their chosen-minus-rejected margin and the sums restored from the actual number of shifted targets are saved. The training summed-likelihood objective does not change. Autograd is switched off through temporary inference flags of the parameters, then the flags are restored; the hashes of the actual weights are compared before/after. With a positive token budget the same ordinary code-documentation consumer separately generates and saves real answers. A zero budget means that free generation is not requested. There is no built-in grader or access to the old closed Gold; an independent owner separately compares the new heldout signal, the meaning of the free answers and the retention.

## A local speedup of the MatMul backward — 16 October 2026

In the existing `TensorOps.MatMul` the computation of the gradient of the left operand (`gradA = grad @ Bᵀ`) uses a ready SIMD helper. The rows of B already have the needed layout; there is no additional transposition. The computation of gradB, the summing of broadcast batches, the accumulation of former gradients and the flags `RequiresGrad` are kept. The backward pass keeps the former contract without a cancellation token; the cancellation contract of the forward pass does not change. There is no new trainer or training mode.

A separate finite tensor-only benchmark calls the real `Tensor.Backward`: 2 warm-ups and 5 measurements for every shape, with the same seeds 1701–1703. The measurement includes the traversal of the graph, the allocation and the publication of the gradients; the creation of the inputs, the forward and the scalar check are taken outside the interval. The machine: Intel i7-1165G7, 4 cores / 8 threads, Windows x64, .NET 9.0.18, `Vector<float>.Count = 8`, Release. The medians of one call:

| A × B | Gradients | Before, ms | After, ms | Ratio before/after |
|---|---|---:|---:|---:|
| [150,512] × [512,512] | only A | 125.474 | 19.674 | 6.38 |
| [150,512] × [512,1408] | only A | 317.551 | 41.166 | 7.71 |
| [150,1408] × [1408,512] | only A | 249.112 | 44.956 | 5.54 |
| [150,512] × [512,8] | A and B | 3.442 | 2.855 | 1.21 |
| [150,8] × [8,512] | A and B | 3.721 | 2.726 | 1.37 |

The maximum absolute difference of gradA from the scalar reference is `8.6426735e-7`; gradB matched exactly. This is a local comparison of the backward on five shapes, without a statistical conclusion about the small LoRA differences. The share of MatMul in the full training and the speedup of the whole launch are not measured. Training, the optimizer and generation are not called by this benchmark; the former simulation results are not recomputed.

The source of the measurement: [MatMulBackwardBenchmark/Program.cs](MatMulBackwardBenchmark/Program.cs). The raw intervals, numeric errors and the SHA256 of the source/build: [scalar-before.json](../../.kiro/xiigen-slices/work/results/RP01-matmul-backward-20261016/scalar-before.json), [simd-after.json](../../.kiro/xiigen-slices/work/results/RP01-matmul-backward-20261016/simd-after.json). A repetition on the current code:

```powershell
dotnet build tools/Rp01SimulationDpo/MatMulBackwardBenchmark/MatMulBackwardBenchmark.csproj -c Release
dotnet tools/Rp01SimulationDpo/MatMulBackwardBenchmark/bin/Release/net9.0/MatMulBackwardBenchmark.dll simd-after C:/Projects/llm_mvp_core <new-receipt.json>
```

The scalar result was received before the edit of the real TensorOps on `58d12ecfe7af05e3221f984bf6c4c67d82fe3b96`; a change of the CLI mark by itself does not restore the old implementation.
