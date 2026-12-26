# FIX-HCL — read the trained row by the history of the target cluster

### R04. How to check the call of the real reader

In HCL01 (`38c05f2e9a0`) the total score of A stays 10/16 when the order of the cluster members is permuted. The correctness changes on all 12 directed rows: on the six 0→1 transitions the score grew from 0/6 to 6/6, on the six reverse ones it fell from 6/6 to 0/6. B gave 16/16. The transfer into E05 is traced up to `Run` in `e87081ebf21`. The check reads 99 transitions, but the condition `Assert.InRange(enhancedCorrect, 0, 99)` lets through both 73 and 86. Attribute the difference 73 → 86 to the saved readings of the two implementations. [The native check](../../../../Tests/ExperimentFixes/HierarchicalLocalHistoryRunWiringTests.cs) · [The comparison of the arms](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/codex-2026-11-15-four-week-experiment-pass.md>).

In E05.Run, out of 500 tokens there are 400 training ones and 99 checked transitions. The test accepts any integer number of right transitions 0…99 for the improved branch. The archived 73/99 and 86/99 satisfy it at the same time. [The analysis of R04](audits/2026-11-15/sixteen-pass-transfer-audit.md#case-r04).

A permutation of the local numbers with the membership in the cluster preserved must preserve the meaning of the transition. An error may move to another request with the same sum of right answers. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-INTEGRATION-02-test-batching.md:25>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-r04>).

**A good example.** Check on one distinguishing transition that E05 passed the last local token of exactly the chosen cluster. **A bad example.** Set a pass threshold of 86/99 or consider a successful call of Run a proof of the right address.


**A good example.** Pin the address from which the last target of the chosen cluster is read. **A bad example.** Call any number inside 0…99 a confirmation of an improvement or turn 86 into a mandatory accuracy of future training. The saved readings and the passed check of the call are enough for the accepted transfer.

### What the accepted transfer confirms · 15 November

**A good example.** In E05 with the corrected local address 86 right continuations out of 99 were obtained, with the old one 73. For a future edit of this path take from the acceptance the case in which the right last target differs from the old one, and read the answer of the regular consumer. The score of the model may be reported as it came out.

**A bad example.** Check that the total number is between 0 and 99. Both 73 and 86 pass such a check. One should also not make exactly 86 a new condition of any training. The known difference refers to the already recorded input and state.

## R04. When the old and the corrected reader both pass the test

In the fixed input of E05 of 500 tokens, 99 transitions remain after the split into training and check. In the saved run with the corrected addressing there are 86 right answers, with the former one 73. In both cases the test of the regular `Run` accepts any integer from 0 to 99. In the run with the deliberate corruption a neighbouring test of the internal mechanism failed. For a regression of the regular path compare the prediction in a distinguishing transition determined in advance with an independently computed target, with the composition of the clusters already known. The original HCL01 panel has the sequence `cross_cluster` for this; in E05 the partition is built by KMeans. Leave the numerator of its 99 predictions as an observation. When the former addressing is brought back, the test of the consumer itself must fail. Save separately the verdict by the name of this method and the record of the issued values. [The check of Run](../../../../Tests/ExperimentFixes/HierarchicalLocalHistoryRunWiringTests.cs) · [Both protocols](../../../../artifacts/fbe/FIX-HCL/attempt-0001/trx) · [The plan](audits/2026-11-14/repair-plan.md#r04).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks STATE/LEARN:** Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For FIX-HCL the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: FIX-HCL. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: FIX-HCL. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Strengthening after R4:** the real `E05HierarchicalPrediction.Run` now has a pinned accuracy0.8693467 and a baseline comparison; do not repeat the old statement "Run is not checked at all". But `0≤accuracy≤1` does not protect the reader, and the helper test does not protect its wiring in Run. The error of source-index instead of target-history must change the literal outputs on the repeating events of different clusters and the real consumer result. The historical panel of 7 events/152 tokens/16 questions remains a separate unclosed contract; the 1000token Run does not silently replace it. Every Run contains real training and is counted in a separate budget; do not add it to an assertion for free. Directed transitions and symmetric proximity are not one and the same. [67](67-transfer-repair-followup-audit-2026-10-27.md), [03§25](03-test-and-execution-contract.md#repair-followup-20261027).

**Clarification of the execution, 27 October 2026.** The code was put into `f5c5049337b` inside module 34, not into the neural RP01. The synthetic local-history tests are useful, but they need the former 7 events/152tokens/16queries and the results of the permutation of local IDs from HCL01. Do not sort the training or the decoded gold to fit the new addressing. Check Run through the common reader, and the ready heartbeat message only upon the real completion; this card does not create a new production selector.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

**Status: a new plan for the transfer of a measured successful factor; this documentary work did not perform code, tests or new runs.** The ground is **HIERARCHICAL-LOCAL-HISTORY-01**, host **HCL01**, `results/attempt-0001`, slice **`38c05f2e9a0fd5ec5da269ea078daf298b637d3b`**. In this experiment the right answers after training became **10/16 → 16/16**, and the answers that keep their meaning when the cluster members are renumbered **4/16 → 16/16**. This is a separate positive result in the quality of reading the trained memory.

**The recipient is the existing experimental module `34.Experiments`, E05.** There is no proven call of this reader from the production prompt→domain router. The plan does not declare a direct prediction of the next event a ready user E2E. The queue and the next ID are taken only from the [registry](01-registry.md), without a separate numbering in this card. The links [02](02-learning-state-and-fixtures.md) and [03](03-test-and-execution-contract.md) define the common lifecycle; the differences of HCL itself are recorded below.

## 1. The measured ground and its limits

Primary materials at one SHA: [report.md](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/report.md), [metrics.json](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/metrics.json), [predictions.jsonl](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/predictions.jsonl), [candidate.md](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/candidate.md), [source-manifest.json](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/source-manifest.json), [Program.cs](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/Program.cs).

The training mechanism is the **native `Experiments.BigramMarkov`**, counters of transitions, not SFT/DPO/LoRA. A bigram between the clusters and separate bigrams on the subsequences of each cluster are trained. A feeds the target model with the local number of the current event from the source cluster; B feeds it with the local number of the last already observed event of the **target** cluster. TRAIN, the selection of the subsequences, the tables, the choice of the next cluster and the resolution of ties are the same in A/B. The historical host used literal copies of the native MarkovChain/ExperimentTypes and a separately extracted local Fit; the future check must call the rebuilt library of project 34.

| Order of the members of the persist cluster / reader | Before: right /16 | After: right /16 | After: inter-cluster /12 | After: heartbeat /4 | After: validation→persist /6 | After: persist→validation /6 |
|---|---:|---:|---:|---:|---:|---:|
| canonical `[3,4,5]`, A | 6 | 10 | 6 | 4 | 0 | 6 |
| canonical `[3,4,5]`, B | 6 | 16 | 12 | 4 | 6 | 6 |
| permuted `[5,3,4]`, A | 6 | 10 | 6 | 4 | 6 | 0 |
| permuted `[5,3,4]`, B | 6 | 16 | 12 | 4 | 6 | 6 |

After training the canonical and the permuted answers of A coincided by global events only in **4/16**, those of B in **16/16**. Before training the coincidence was 16/16 for both readers. The equal sum 10/16 of A hid a change of the wrong direction: a different set of six rows broke each time. Therefore check both the row-by-row answers and each direction, not only the total percentage.

"Before" is trained here: the four heartbeat requests read the native row `[15]`; after training `[31]`, and keep 4/4. Two more right answers of before are due to the fallback to the first member; **all 6/16 must not be called an acquired skill**. The constant answer heartbeat would give 4/16. The main result includes real training of new transitions and the unchanged old trained control; this is not 0→0 and not a comparison of empty classifiers.

Resources: before fit2152B and after fit4552B in each historical arm; after reader39408B; the estimate of the retained tables184B→448B is the same in A/B. The times of the first fit/read18.9707/6.1858ms and of the subsequent ones, about 0.02–0.11/0.07–0.10ms, are mixed with the first JIT/use. **A speed-up, a saving of memory and a zero cost of the new dictionary are not proven**. The history dictionary itself was not isolated separately; the new native raw will show its actual expenses next to the quality.

The historical expense: 8 hierarchy fits, 24native Train, 128cluster Predict+80within Predict=208native Predict, 128examqueries. `no_target_history_count=0`: the absence of the history of the target cluster was not a measured training result. Neither the fullE05 with kMeans/BPE, nor the neural RP01, nor a transfer to natural sentences or production routing was checked by this experiment. There is one topic, **orchestration, a sequence of validation/persist events**, synthetic7events/152aftertokens/16queries; this is not a family holdout.

## 2. The exact native place and the only factor

On the recorded slice [E05:93–123](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/34.Experiments/Experiments/E05HierarchicalPrediction.cs#L93-L123) builds the models, and [E05:125–147](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/34.Experiments/Experiments/E05HierarchicalPrediction.cs#L125-L147) reads `wb.Predict(curLocal)`. [BigramMarkov.Train/Predict](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/34.Experiments/Core/MarkovChain.cs) creates the counters anew at every Train; Predict chooses the first maximal element of the row. This is a real reading of the training result, therefore the correction of the address takes part in the measured quality.

### The common mechanical preparation of A/B

A small native test needs **one internal seam assigned in advance**, the same in A/B. In the common harness commit extract the local Fit and reader of E05 into a new **`34.Experiments/Experiments/E05LocalHierarchy.cs`** with the internal types `E05LocalHierarchy`, `E05HierarchyState`, `E05HierarchyReader`. These are future names, the API does not exist now. Their purpose:

- `Fit(train, tokenToCluster, clusterMembers, k)` carries over the native training 93–123: exactly the same cluster sequence, the filter by cluster, the local numbers, the threshold `localSeq.Count>=2` and BigramMarkov.Train. The composition of the members after kMeans remains the one built by E05, the test passes fixed members. No second learner in Tests.
- The State holds the native cluster/within instances and metadata. The Reader gets the state, has `Observe(int currentToken)`, `PredictNext()` and `Reset()`. A stores the current observed token and reads the former `curLocal`; Observe does not get the gold or the whole future EXAM. The common helper returns the predicted global ID/a failure, and the external E05 counts the right answers as before and keeps the former denominator.
- `E05HierarchicalPrediction.Run` after the former kMeans calls this Fit, creates a reader with an empty history before the validation and in every former step calls Observe of the current token, then PredictNext. This is common A/B wiring, not a new mode of the fullE05. The Train suffix or future validation tokens are not put into the history.
- If friend access is absent, add **only** `[assembly: InternalsVisibleTo("LlmFromScratch.Tests")]` to `34.Experiments/Properties/AssemblyInfo.cs`; if it already exists, do not duplicate it. Do not change the public API of the project, `BigramMarkov` and the visibility of its private fields. Tests already has a ProjectReference to `34.Experiments/Experiments.csproj`, assembly **Experiments**, net9.0 ([project](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/34.Experiments/Experiments.csproj), [Tests references](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/Tests/LlmFromScratch.Tests.csproj)).

The exact internal result reader is `OperationResult<E05HierarchyRead>`; the immutable `E05HierarchyRead` stores the global result, the source/predicted cluster, the actually fed `readerInputLocal` and `WithinPredictCalled`. This is a common A/B diagnostic record in the same file; it does not choose the answer and does not copy the counts. E05 uses only the global result; after the window Tests reads the row of the already immutable table by the recorded input. In this way the raw describes the real native access, not a second version of the algorithm computed in Tests. The counters of Fit/reader are incremented directly at the existing native calls; there are no additional calls for the sake of telemetry.

The common extraction before A keeps the former answers and table hashes; A is compared with the historical raw, not with a copy of the old reader built into the test. If the extraction changes the training/decoding, first correct it without spending a new automatic attempt. Do not include the historical source-copy build in Tests. This is an explicitly assigned exception to the common harness03; an arbitrary architectural rework is not part of it.

### The change only of B after the terminal of A

The product diff A→B admits **only the reader in `34.Experiments/Experiments/E05LocalHierarchy.cs`**:

1. Store `lastObservedLocal` by cluster ID, with the lifetime of one observed sequence. Observe first converts the current token into the former cluster/local IDs and records exactly it. Do not read the next gold.
2. After the former `clusterBigram.Predict(curCluster)` choose the input of the within model through `lastObservedLocal.TryGetValue(predCluster, out targetLocal)`. Feed `targetLocal` into the existing `wb.Predict`, then the former local→global decoding.
3. Reset clears the history and the current token; a new independent sequence always begins with Reset. The history must not be carried over between EXAM sequences, models or requests of users.
4. At `wb==null` keep the former `predLocal=0`. If there is a within model but no target history yet, keep the **former** `wb.Predict(curLocal)` and the former decoding. The correction changes the address only when there is an observed state of the target. In this uncovered case the laboratory HCL reader B left local0 without calling within; the counter 0/128 gives no ground for transferring such new semantics. Here it is deliberately not transferred: the main measured conditions stay the same, and the unchecked branch keeps the native behaviour.

Do not change the cluster predictor, the TRAIN filtering, counts/argmax/ties, labels, kMeans, BPE, vocab guards, the 80/20 share of the full E05, other experiments or the production router. At E05:51 the guard is indeed **seenCount<50**; the old upper comment about 100 is not a permission to remove 50. Do not add a separate mending of unknown token/cluster IDs or of the tie policy: the measured set consists wholly of known IDs and positive unambiguous rows.

## 3. The mathematical ground of the priority

This is an independent conclusion from the native counting model; the measured 6 additional right answers are confirmed by the raw, not derived from the formula. Let `c(x)` be the cluster of a global event, `l_c(x)` its number in the list of members of **this** cluster. After TRAIN is filtered by cluster c, the native counter has the meaning

$$N_c(i,j)=\#\{t:z^{(c)}_t=i,\ z^{(c)}_{t+1}=j\},\qquad f_c(i)=\operatorname{argmax}_jN_c(i,j).$$

The input of the row is the last event of the subsequence of c. The number `l_s(x)` from another cluster s is not a state of c: an equal int does not mean an equal event. The correct access with an already observed target state is `f_c(l_c(x_last,c))`. The counters do not change; only the address by which the learned law of the transition is read changes.

When the target local IDs are renumbered by a permutation π, the table becomes `N'_c(π(i),π(j))=N_c(i,j)`. For a row with a **single maximum** `f'_c(π(i))=π(f_c(i))`; the subsequent inverse decoding gives the same global answer. B carries over both the local address of the history and the decoding consistently. A passes a number from an independent list and does not have this equivariance. The proof refers to an available history and a unique maximum: first-index tie breaking and the fallback to the first member by themselves have no general invariance.

The concrete causal witness is canonical q02 after training: the source `validate_input` has local0, the target cluster is persist. A reads row0 `[0,20,0]` and issues `persist_schema`; B uses the last observed `persist_policy`, local2, reads row2 `[19,0,0]` and issues the right `persist_input`. When the persist members are permuted, the IDs and the placement of the rows change, but the row that B needs remains addressed by the same event. The preservation of heartbeat4/4 shows separately that same-cluster reading is not broken.

The premise is applicable to sequences of states with training on cluster subsequences: orchestration events, potentially separate syntactic streams. It does not prove that the same clusters suit the natural word order, AST or all domains. Such transfers need their own positive experiment and are not included here.

## 4. The fixed fixture and an honest reuse of the state

The future directory **`Tests/Fixtures/ExperimentFixes/v1/HierarchicalLocalHistory01/`**: `train.json`, `exam.json`, `members.json`, `historical-readouts.json`, `manifest.json`. Take the exact saved [train.json](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/train.json) and [exam.json](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/experiments-v2/RP01-MICRO/HCL01/exam.json). Do not run the Program/generator for the sake of creating already existing data.

| Data | Exact assignment |
|---|---|
| Global events0..6 | validate_input, validate_schema, validate_policy, persist_input, persist_schema, persist_policy, heartbeat |
| token→cluster | 0,1,2→0;3,4,5→1;6→2; k=3 |
| Canonical members | 0:`[0,1,2]`;1:`[3,4,5]`;2:`[6]` |
| Permuted members | Only 1:`[5,3,4]`; the others are the former ones |
| TRAIN before | `[6]`×16; real learned heartbeat |
| TRAIN after | `[6]`×16 + `[0,3,1,4,2,5]`×20 + `[6]`×16 =152tokens |
| Cross EXAM | `[2,5,0,3,1,4,2,5,0,3,1,4,2,5]`; first_query_index1, query_count12; the element with index 0 (global ID2) is a causal prefix |
| Heartbeat EXAM | `[6,6,6,6,6]`; first_query_index0, query_count4; an independent sequence |

The whole-file SHA256 of the sources from the manifest: train **`02ed0917a36c20346fbec7df62625eabc685a59ad777f09e207e2b110ac74520`**, exam **`0c4aa79ee1720c071e775d89810d3b784a1944e8993f14b48cfaff13bf8272eb`**. The content hashes from the metrics refer to another canonical encoding: train-before **`67526de56dd834bdf5471b63fe283a2320c9cc10d8eed94c4356e2880586fd8c`**, train-after **`c26d1b8d463e948992e2753da6963ddbfd7c38e4c0d3dcd1832793f1f804f102`**, exam **`ddb65bdec57b5553e97887c1b9ad1c8467085d0c8334ab9e18799367c2b2a237`**. Store both kinds and the exact algorithm of Program in the passport; do not compare a hash of a file with a hash of a sequence. Any drift is a concrete setup defect, without a new set.

**There is no restorable native checkpoint here.** BigramMarkov has no Save/Load; the metrics store hashes, and the predictions store the within rows that were used, without the full cluster table. It is forbidden to pass off these data as a ready restore API, to restore private fields by a reflection write or to make counters by hand. The minimal justified native fit below is part of the budget. This is not a repetition of the historical 24Train for every assert.

On each A/B side create only three trained states:

1. **S0** is one Fit16heartbeat: 2Train, 32 presentations of tokens to native models. The cluster table and the heartbeat table live until all readings of the given arm are completed.
2. **S1-canonical** is one Fit152: 4Train, 304 presentations, within lengths60/60/32.
3. **S1-permuted** is one Fit of the same 152 with a permuted local numbering: 4Train, 304 presentations. This is a needed check of the equivariance of the trained tables, not a new subject set.

S0 is read twice with 16queries each with two metadata views. The permuted view uses the **same** cluster/within instances of S0 and another map of members/local IDs; create it through the internal state constructor without Train. This is allowed only because S0 has no within0/1, and cluster2 and its local numbering do not change; check these conditions before the view. Do not renumber trained nonempty tables by such a substitution of metadata. S1-canonical/S1-permuted are separate needed fits, not metadata views of one trained state.

`Train` builds the whole table anew, therefore S1 is a training on the full recorded after set, **not an incremental continuation of S0**. The word "after" means the state after this training. Before each reader only the transient history is created/reset, the learned states do not change. All quality assertions, the comparison of permutations, the hashes and the reports use the already saved readouts; there are no additional Train/Predict for the sake of each metric.

Save into the arm output `state/{s0,s1-canonical,s1-permuted}.tables.json`, `state/manifest.json` with the really read counts, maps, lengths and identity. These are **evidence snapshots, not a checkpoint for a native Load**. Reading the private `_counts` is allowed only as read-only instrumentation assigned in advance after the pattern of Program: `GetField("_counts", Instance|NonPublic)`, then an independent copy of the rows. The absence of the field/an unexpected type is a compatibility failure; there are no writes of the private state. Future consumers of this transfer read snapshots/readouts and do not retrain the model. A new live process without a native restore would need a separate assignment of a fit and is not run now.

## 5. The native training test, the small contracts and the existing tests

The new file is **`Tests/ExperimentFixes/HierarchicalLocalHistoryLearningTests.cs`**, namespace `LlmFromScratch.Tests.ExperimentFixes`, one Fact **`FixedClusters_ReusesTrainedStatesAndPreservesSemanticPermutation`**. It uses the native helper of project 34, not `HCL01/Native` or a test-defined Bigram. The source stage/Assembly Location/SHA/MVID, the fixture digest and the scope are checked before the first Fit.

The order in one process of an arm: prepare immutable inputs→FitS0→read the before canonical and permuted→FitS1-canonical→read the after canonical→FitS1-permuted→read the after permuted→two bounded contract queries on the saved S1-canonical→write all raw→assert/compare from the raw. For every condition exactly two independent EXAM streams from §4; Reset before each; Observe of all current tokens that have already arrived, Predict only at the 16 assigned positions. The predictor does not get the gold, `first_query_index` is needed by the examiner, all label comparisons come after the answer is received. Save `last_observed_index` for every call, the reader-input cluster/local ID and the chosen row; the gold `seq[i+1]` is not passed before the decision. No teacher-forcing with the next token before its position.

On the main matrix check before6/16 with a separate 4/4learnedheartbeat, the after of both numberings, both directions, the global answers, the renaming comparison, the hashes of the unchanged states and the absence of a main no-history. A must reproduce pinned10/16 and 4/16invariance; B must give 16/16 and 16/16. The native A/B stages distinguish only the provenance and the expected receipts; **the test ARM does not switch the native algorithm**. The new semantic postconditions of B are assessed by the final read-only comparer, which must reject wrong B answers. The common integrity assertions are the same in both arms; the expectations must not be rewritten to fit the actual B. All records are saved before a failure, and the loss of a whole after does not turn into 0correct.

### An absent history and Reset: two bounded contracts

Historically this path is 0/128, therefore the next two queries are a **planned check of a definite reader contract**, not an already measured success. They are performed in the same Fact after main, on the same S1-canonical, without Train and outside the main quality/resource window:

| Contract | Observations before the only PredictNext | Expectation of B | What it protects |
|---|---|---|---|
| NoTargetHistory | Reset; Observe0 | cluster1; no target history; the former within Predict by source local0→row0→global4 | The branch not checked by the experiment keeps the native behaviour |
| ResetBetweenStreams | Reset; Observe5; Reset; Observe0 | the same global4, the history contains only cluster0 | The old persist_policy does not leak into the new stream; otherwise B would read row2→global3 |

A and B in both cases call within row0 and issue global4. This is 2cluster+2within Predict for each arm. There is no historical gold for these two queries: do not add them to the 16exam accuracy or to the measured historical success. Separately read the same table snapshot before/after these readings: the counts do not mutate. Do not add one more fit, process or generation of "missing" negative examples. The absence of history and tie cases do not receive a statement about a general permutation invariance; the proof of §3 refers to an available history and a unique maximum.

### Keep the existing checks and apply them in a targeted way

The source is [Tests/ExperimentsTests.cs:350–393](https://github.com/lubochka/llm_mvp_core/blob/38c05f2e9a0fd5ec5da269ea078daf298b637d3b/Tests/ExperimentsTests.cs#L350-L393). Two exact FQNs with the prefix `LlmFromScratch.Tests.ExperimentsTests.`:

- `E05_Run_TooFewTokens_Fails`: the former input `[0,1,2]`, the former Fail; 0Train/0Predict.
- `E05_Run_SmallVocab_FailsVocabSizeGuard`: the former 300tokens pattern0..4, the former Fail and the text 50. Important: Run first trains the flat baseline on 240tokens and reads 59validationpairs; **for one arm this is 1Train/240 presentations/59Predict**, then the guard stops Run before kMeans.

`E05_Run_WithSufficientTokens_Succeeds`, `E05_Run_BaselineAndEnhancedAccuracy_AreInValidRange`, `E05_Run_NotesContainKValue`, `Dispatcher_RunE05_ReturnsSuccessResult` and the BigramMarkov tests are kept without weakening the assertions, but are not part of the assigned filter. The full E05 tests would add kMeans/full writer fits and therefore are not run for the sake of this narrow transfer. No new exclusion of them from the build and no Skip.

Fresh test failures were **not observed** in this documentary session. At a native A drift correct the common extraction/fixture/assembly binding, do not train another set. At A-pass/B-fail check only the target-history addressing, the order of Observe, Reset, the fallback and the global decode. Do not change the expected result 10→16 to fit an actual error, do not reduce the number of 12 inter-cluster requests, do not remove the guard50. A build conflict means only the same [02§10 prerequisite](02-learning-state-and-fixtures.md#native-build-prerequisite); the other errors get an exact diagnostic without a broad repair of the solution.

## 6. The exact commands, the finite budget and the artifacts

Apply [03§9](03-test-and-execution-contract.md#native-ab-transfer) with **one new FIX-HCL record** in the future `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` and `Compare-NativeAB.ps1`. For now this card does not create/run these helpers, the native extraction, the fixtures and the tests. The canonical root is **`C:/Projects/llm_mvp_core`**, the branch is **`codex/dpo-implementation`**. The common commit contains the tests/fixtures/runner entry, exactly the extraction+friend of §2 and only the needed equal build prerequisite; the product reader A stays the former one.

~~~powershell
Set-Location C:/Projects/llm_mvp_core
$baselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-HCL -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

After the terminal of A make the only reader diff B separately outside the runner, review/commit, then:

~~~powershell
$candidateCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-HCL -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

Per stage one `dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -t:Rebuild`, then one discovery of **exactly 3Facts:2existing+1learning**. The existing filter:

~~~text
FullyQualifiedName=LlmFromScratch.Tests.ExperimentsTests.E05_Run_TooFewTokens_Fails|FullyQualifiedName=LlmFromScratch.Tests.ExperimentsTests.E05_Run_SmallVocab_FailsVocabSizeGuard
~~~

Learning filter:

~~~text
FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.HierarchicalLocalHistoryLearningTests.FixedClusters_ReusesTrainedStatesAndPreservesSemanticPermutation
~~~

Two test processes per stage: existing, then learning; the commands are `dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter <exact> --logger "trx;LogFileName=selected.trx" --results-directory <owned-output>`. The new Fact includes the bounded contracts, there is no separate contract process. Deadline5min/test process,15min/Rebuild; an increase of the waiting time does not permit additional fits. In all A+B: **4test processes,2Rebuild,2discovery**. The evaluation-only assembly identity for `34.Experiments/Experiments.csproj` is read once before the runs; record the runtime `.NET9`, Release, architecture/ISA/config and keep them the same in A/B.

| Part of A+B | Native Train | Presentations of tokens in native Train | Cluster Predict | Within Predict | Flat baseline Predict |
|---|---:|---:|---:|---:|---:|
| S0 once/arm, S1 canonical+permuted/arm;128main queries | 20 | 1280 | 128 | 80 | 0 |
| Two no-history/reset query/arm on the ready S1 | 0 | 0 | 4 | 4 | 0 |
| Two existing guard Facts/arm | 2 | 480 | 0 | 0 | 118 |
| Snapshot/assert/comparer/report | 0 | 0 | 0 | 0 | 0 |
| **Total limit** | **22** | **1760** | **132** | **84** | **118** |

In total **334 native Predict**: 167 on A and 167 on B. Main remains 128examqueries/208Predict; the additional contract panel of 4queries and the flat guard of 118predictions are shown separately. The per-arm local fit counts both the cluster and the filtered sequences: S0=16+16=32; each S1=152+60+60+32=304;32+304+304=640. This is a limit of input token presentations, not the number of unique events and not a neural update budget. SFT/DPO/LoRA updates, BPE Train, kMeans, the generator, external model calls, repeats/warmups, a historical host rerun: **0**.

The output is **`artifacts/fbe/FIX-HCL/attempt-0001/`**: `baseline/A`, `after/B`, `learning/A`, `learning/B`; the bounded contracts are nested in `learning/<arm>/contracts.json`. Before the first substantive call CreateNew `intent.json` with candidateCommit:null; B creates a separate `candidate-binding.json`, checks the ancestry, the same fixture/harness/runtime and an allowlisted diff of the reader only. The A receipts are immutable. The runner does no checkout/reset/stash/worktree, does not copy a compiled learner and does not retrain A after B.

Each learning arm writes `arm.json`, `predictions.jsonl`, `state/*.tables.json`, `state/manifest.json`, `contracts.json`, `costs.json`, `native-provenance.json`, `ownership.json`, `status.json`. The Counts/row hashes are taken outside the measurements; the test diagnostics do not take part in choosing the answer. Fit/read are measured separately by monotonic wall, process CPU, current-thread allocated bytes and GC counts; snapshots/hash/scoring/JSON IO is outside the windows. With first-use/JIT differences do not turn the time into a causal speed claim. Save the input/member hashes, the read-window boundaries, the actual completed/not_reached counters and the source/assembly identity.

In the finally save the available raw before the original exception; mark an absent after as not_reached. The read-only comparer checks the same learned-table hashes for the corresponding states of A/B and heartbeat4/4 in every before/after. For A canonical/permuted the former post-training10/16 and global invariance4/16 are expected; these known errors are recorded in the receipt and do not require 16/16 from A. For B both numberings must give post-training16/16 and global invariance16/16. The two exact contract behaviours are checked separately on both arms. The comparer shows all expenses/regressions and forms `comparison.json`, the Russian `report.md` and `report-for-user.md`. There is no right to repeat Train/Predict because of an absent summary. A completed attempt is read, a live handle is waited for; do not delete an occupied/unknown attempt and do not replace it automatically with attempt-0002.

## 7. Prompt→domain, the decision and the ready prompt for the executor

**The address of the recipient was clarified on 25 October 2026 at `c62acfd85fef97c22ccad1e943b33112f4182433`.** The current chain is `34.Experiments/Infrastructure/ExperimentRunner.cs` → `ExperimentsDispatcher.RunE05` → `E05HierarchicalPrediction.Run`; the direct checks are in `Tests/ExperimentsTests.cs`. A search for the names `E05HierarchicalPrediction`, `E10SvdPmiEmbedding` and for the creation of `BigramMarkov` over the tracked C# of the current tree and of six local neighbouring branches did not find a recipient outside `34.Experiments`/`Tests` (the independent `experiments-v2` are excluded). This is a limited check of the named symbols, not a proof of the absence of any similar algorithm. [The slices of the branches and the conclusion for the transfer](04-evidence-and-novelty.md#transfer-boundaries-2026-10-25).

Therefore the executor corrects exactly the reader of E05 and its existing Run according to §2; does not create a hidden dependency of RP01 on the project of experiments, does not replace `ClassifyDomainAsync` and does not substitute a prediction of an event for the subject route. The improvement 10/16→16/16 is preserved as the ground of this repair. A separate future product receiver still needs an assigned calling path and a measured check of its input/state; the current HCL is not considered a closure of this part of [plan 20](20-prompt-domain-e2e.md). The set, the tests and the budget of §4–6 are not extended.

For the user E2E there remains the separate [FIX-E2E20](20-prompt-domain-e2e.md): its prompt selector, learned routing, FlowRef/receiver and domain output must not be replaced by this Markov test. FIX-HCL adds 0Route/HTTP/Train to it. What is proven here is the sequence **observed event→predicted cluster→the correctly addressed learned row→global event**, inside E05. Binding E05 to a production receiver would need a separate measured experiment and assignment, not an automatic change of the architecture.

The criterion of the user is preserved: **any measured improvement of a useful measure is a success on this axis and this domain; a growth of accuracy is not necessary**. In HCL the accuracy grew and there is an independent semantic permutation control, therefore the priority is high; the mathematical conclusion supports the concrete correction of the address. Next to it, it is mandatory to show the unchanged heartbeat, all errors/regressions, the expenses and the limitations of the absent history/ties/fixed clusters. Fresh native numbers will appear only after a separately assigned execution. Do not correct the old HCL01/its 24Train/raw retroactively and do not delete them.

~~~text
The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/53-hierarchical-local-history.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

Execute only the separately assigned FIX-HCL. For now this is a plan, not a permission
to run all experiments or to introduce a neighbouring candidate.
The model of the executor is the default of the current session without an override; the reports are in Russian:
artifacts/fbe/FIX-HCL/attempt-0001/report.md and report-for-user.md.
Read AGENTS.md/CLAUDE.md,02/03 and this card. The skills from docs/skills:
architect-behavior-classifier-SKILL.md,trainable-architecture-decision-SKILL.md,
intent-to-plan-SKILL.md,phase-planning-SKILL.md,plan-review-SKILL.md,
code-examination-SKILL.md,generated-code-review-SKILL.md,test-integrity-SKILL.md,
prompt-patch-authoring-SKILL.md,human-communication-GLOSSARY.md,
human-readable-architecture-audit-SKILL.md,experiment-design-SKILL.md.
There is no DPO and no external generator here. If a separate new assignment requires
DPO generation, an external open Chinese model is only for the generation; selection
and quality review are for CODEX astra 6 ultracode. Do not change the default executor because of this record.
Do not look for another model, corpus, donor, directory or conflict method: everything is assigned.
The Native34 common extraction is the same in A/B; B changes only the target-history reader.
Do not pass off snapshots as a restore checkpoint. S0 once/arm, S1 in the two needed orders;
after the readout all assertions/reports come from the raw, without a new fit. The fixed budget is 22Train,
1760native token-presentations/334Predict,4test processes. FullE05/kMeans/BPE —0.
Any useful measured gain is a success on its axis/domain; show the other measures
and the deteriorations next to it. An empty 0→0 and a performed build are not training.
At a direct NEXT stop the former ID immediately and go to the assigned ID of the registry.
At STOP stop the actions immediately. It is forbidden to continue the old report, test,
cleanup or commit under the pretext of finishing the former task. Do not delete old experiments.
Wait for the same started process until a confirmed terminal: exec session_id →
write_stdin with empty input; functions cell_id → functions.wait only after
Script running. Every wait≤60sec, stay in the current turn. On another platform
first find the documented task/wait API. Do not replace the waiting with the end
of the round, blind polling of files, a new watcher or a repeated start of the process.
If the process is still alive, do not declare a timeout/kill because of an absent file. Save the handle,
the exit and the completed/not_reached budget. If there is no summary, process the same ready raw.
~~~
