# A summary of the RP01 research: what is checked and what remains

16 October 2026. A cut at planning `1f42ba7c8928684240a5bd73b963fd84faa4d591`, core `793d7b755b23aac90445da3ac6661b1bff7e6672`.

**Supplemented by a new message of the user:** planning `30f2078122` is received — 31 more paths (30 new, README changed). Below the previous cut of what is checked is kept; the new statements are described separately in section 6 and [register 86](86-helper-30f20781-intake.md). For the next stage [a plan of checks by items and domains](81-validation-program.md) is prepared. This is design, not an execution of experiments.

**The main conclusion:** a real change of LoRA is confirmed by the saved results, but an improvement of the free answers is not found. A single proven cause of this is not found yet. But essential differences between RP01 and the former successful paths are established: what exactly was trained, which data the model saw and who gave the final answer. There are also concrete places where at the transfer the training content or the trainable part of the algorithm disappeared.

This is a simple intermediate report at your request because of the time limitation. The research is not declared completed. The sources, the Git history and the already existing results are used here; there were no new experiments, tests, builds, generation or training.

## 1. What is known about RP01 itself

| Checked fact | Human meaning |
|---|---|
| After C#500 all 16 allowed LoRA tensors changed; 39 base tensors stayed the same. The saved state was reopened. | The training was not only the creation of a file with a new name. |
| C#: the choice of the preferred side — 16/25 → 16/25; the average margin — 0.037333 → 0.038561; the free answers — 0/3 → 0/3, identical in pairs. | The probabilities shifted a little, the own answers did not become better. Margin here is the difference of the assessments of the two sides of a pair. |
| EN→RU: the choice of the preferred side — 12/20 → 12/20; margin — 0.012293 → 0.012403; the free answers — 0/4 → 0/4. | The same boundary: a change of the state and a small probability signal without a shown skill. |
| In the researched ordinary model forward the same LoRA as at training are used. | The simple version "one thing was trained, and the generator does not connect the adapters at all" is not confirmed by the sources. |
| In the checked formulas DPO/backward/RMSNorm/LoRA/attention no obvious local error for the RP01 configuration is found. | A broken gradient cannot honestly be called the found cause. A composite numeric check is still needed at a future stage. |

Evidence: [12 — the state and the path of generation](12-student-update-to-generation-path.md), [41 — the gradient](41-current-dpo-gradient-chain-source-review.md), [47 — attention and cache](47-current-attention-backprop-and-position-contract.md). This is a reading and an analysis of the saved evidence, not a repeated launch of the campaigns.

## 2. The most important differences for a further analysis

### A. The object of training itself changed

The present RP01 starts from a random base and changes only the q/v-LoRA. The embedding and the output transformation into the vocabulary are frozen. In the found old code-trace experiments the output layer `lm_head` differed; there were other vocabularies, model sizes and a training mechanism.

This is a strong candidate for explaining the divergence, but not a proven cause. The old weights cannot be carried over directly: the tokens have another meaning. Also the two old checkpoints cannot be considered a pair before/after of one launch — such a link is not restored.

**Later:** find the cleanest historical donor with an original state, an exact recipient of the gradient and real answers; prepare a separate comparison of the warm start/the area of the trainable parameters. [28](28-code-trace-learning-donor.md), [25](25-historical-neural-learning-donor.md).

### B. The number of DPO rows hides the poverty of the training signal

In C#500 there are 25 parameterized templates, not 500 independent tasks. In all 500 pairs both sides begin with an identical `It writes `. When the conditions of DPO are met, the common part gives no separate direct preference of one beginning over another; the tails may still change it indirectly through the common parameters. This is not a statement that "the gradient is fully zero".

A number of right answers repeat at different inputs. This is admissible for some laws, but checks the ability to get a new answer more weakly. The cause of the failure of all free tasks was not established by this.

**Later:** check that the meaning difference chosen/rejected is really kept in the tokens and masks, and separate the mastering of a familiar answer from a transfer to a new task. [14](14-data-quality-and-evaluation-alignment.md).

### C. An exact disappearance of content at the DPO transformation is found

In WikiTrace in May a concrete trace and the original chosen/rejected were passed. In June correctness markers were added; in July the original texts were replaced by templates by the type of error. Different situations of one type stopped differing at the input of this transformation.

This is **a confirmed change of the code**, but of another route, not a proven cause of RP01. In the old archive additionally 40 of 50 check pairs coincide verbatim with TRAIN without the ID field. The saved 100% of preference therefore do not prove a generalization to 50 new tasks.

**Later:** complete the independent check of the consumer of these weights and match the old/new transformation on the same data. [76](76-wiki-trace-donor-input-loss-and-checkpoint-identity.md).

### D. Sometimes a fixed rule was carried into the product instead of a trainable memory

For E40V2 the historical kNN over labelled vectors was replaced in the product by a fixed weighted sum. This is an established history of the transfer. The positive results of E40V2 — 63.6% → 81.8% and 66.7% → 100% — are kept; all three classes are present in these panels. They cannot be written off to the risk of a missing class in the check sample found in another mode.

**Later:** establish the needed domain consumer and check where the training of the memory brought a benefit which the fixed formula does not reproduce. [10](10-historical-function-transfer-and-learning.md), [73](73-rare-class-evidence-and-structural-feature-scope.md).

### E. A successful memory, preference and a free answer are different abilities

Positive results of E22 are found: macro-F1 0.4709→0.5646, as well as a useful replay. The old common label FAIL for all such mechanisms is wrong.

A saved continuation of the Translation memory is found: after loading a new lesson was added, the old records were kept, kNN answered a different wording of an old query. But the probe did not check the new lesson, and the English source was labelled RU→EN. This is a proof of the memory and of the route, and not of an improvement of the translation.

**Later:** link the positive results with the exact inputs, the trained state and the ordinary recipient. The concrete transfer you mentioned, "an unsuccessful matrix → a successful kNN function", is still not found unambiguously. [65](65-e22-positive-late-run-and-label-transfer.md), [66](66-e22-corpus-lineage-and-positive-run-boundary.md), [68](68-e43-replay-boundaries-and-reachable-quality-question.md), [78](78-translation-restored-memory-positive-receipt.md).

## 3. Other checked gaps — with the boundary of the domain

| Direction | What is established | What is unknown so far |
|---|---|---|
| Translation and negation | At a certain incomplete memory `never` is skipped, an empty verifier raises the confidence from 0.50 to 0.99, the Flow accepts the translation. | The frequency of the error on real checkpoints. The RP01 neural adapter uses another route. [72](72-negation-confidence-and-e46-feedback-consumers.md). |
| Feedback | Tatoeba uses the assessment of the answer for the stop and the future thresholds, but builds the rejected side from the corpus. `PromotedToTraining` may stand before the actual training. | The raw receipt of exactly this feedback path; the historical CLI is removed, the current external product caller is not established. [75](75-translation-feedback-learning-consumer.md). |
| Identity of the state | In separate paths alias/signature, repeated records, top-k limitations and encoder/index versions are found. | Which of them are really called in a concrete domain and change the correctness of the answer. [51](51-vector-index-admission-and-partial-state.md), [60](60-knn-signature-alias-and-candidate-budget.md), [63](63-hnsw-random-state-and-continuation-consumers.md). |
| Pooling and the DPO stop | Pool/Normalize break the gradient through the sentence vector; the generated capability may stop by a small difference of the loss. | An actual contrastive caller and a saved run with such a stop. The direct RP01 batch loop does not use this monitor. [70](70-embedding-pool-and-dpo-stop-consumers.md). |
| Decoding | In 14 saved answers there are UTF-8 corruptions inside the text. | They cannot be explained only by a cut of the last byte; the numeric coincidence of the full computation and the computation with the cache was not checked. [62](62-utf8-tail-hypothesis-and-retained-student-answers.md). |
| Pretraining/GraphRAG | Overlap/EOD/shard properties and a limited prefix/fallback/seedless retrieval are found. | Their link with the present RP01 is not proven; these are separate consumers. [69](69-pretraining-data-boundaries-and-consumer-scope.md), [71](71-graphrag-prefix-fallback-and-seed-boundaries.md). |

## 4. What remained in the possibleDifs intake before 1f42ba7c

The previous intake before `7591dc0b`: **32 paths considered** — 30 new files by content, 2 changed by the full delta; [the file-by-file register 67](67-helper-7591dc0b-intake.md).

The new intake `7591 → 1f42`: **41 paths, 38 new and 3 changed**; [register 79](79-helper-1f42ba7c-intake.md). From it the bodies of four cards are read: `37-NEW-FLOAT32-SAMPLER-MASK-ESCAPE`, `37-NEW-KNN-UNIT-MUTABLE-OUTPUT-ALIAS`, `37-NEW-E22-ONE-PAIR-KNN-VOTE-CLIFF-AND-ONLINE-REPLACE`, `37-MICRO-E22-ONE-LESSON-KNN-CAUSAL-PILOT`. **Their fresh independent check of the primary sources is not completed yet.** The other 37 paths are accounted for so far, but not considered by content in this intake. The statuses of the previous reports are not automatically carried over to the new files.

The order of the next reading:

1. **E22 and the real calling components:** the denominator of the voting at a number of neighbours less than k, the replacement of the whole memory through Train, an empty query. Match with the positive E22 on 360 examples; do not declare it refuted.
2. **KNN and Unit:** unknown tails, filtering after the choice of candidates, the signature guard and a changeable Output. First find the real types of payload and the consumers.
3. **Historical E17/E28/E31/E42:** the comparability of perplexity, a possible mixing of train/test, the actual condition of choosing the domain, the preservation of the laws available for the search.
4. **RU→EN history admission:** check that meaningful corrections are not thrown away as already known; check the source proxy by the real formula.
5. **Sampler float32 tail:** check in an addressed way the masked last-token fallback and the applicability to the real configuration. The helper itself limits the finding to the stochastic mode; it does not explain the greedy RP01 automatically.
6. **Per-side DPO provenance:** trace the preservation of the origin of each side. Do not rename simulation and do not return the old requirements for an external author.
7. **Summaries, examples and protocols of small experiments:** remove duplicates, reconcile the changes of the old cards with the prefix 35, check the budgets, control groups and metrics. Do not count the result of another's imitation as a result of the real component; do not launch the scripts now.

All concrete names and links of the 41 files are in register 79. For a future execution the already written small discriminating checks remain; now they are only designs.

## 5. What to keep at the continuation

- Continue the research by the sources, the neighbouring branches and the raw receipts, and not repeat all the summaries.
- First find out **which mechanism changed and who used the change**; then compare the quality inside a concrete domain.
- Do not declare a success of the memory fictitious because of determinism and do not pass it off as a free generation.
- Do not launch experiments until a separate direct command of the user. The expensive model remains the researcher; no more than one of its sub-agents at a time.
- The skills of architecture, planning, plan/code review, prompt engineering and clear presentation were applied in an addressed way. A full repeated reload of all skills is not claimed.
- The sub-agent `/root/rp01_code_trace_astra` managed to send preliminary confirmations on WikiTrace in task 77, but ended with a network access error; there is no file 77. **We do not claim a completed independent acceptance of report 76.** Its previous packets 70, 72 and 75 were received and read fully.
- [The research journal](07-study-log-2026-10-16.md) keeps the sources, the conclusions, the limitations and the historical erroneous launch. There were no new runtime actions in this continuation.

**The first action of the next stage:** finish the check of 77 by the already collected sources and analyse register 79 by the indicated groups. The broad research remains open; this document records the stopping place of the current stage at your request.

## 6. Addition 38–39: what else is included in the catalogue

These are new messages of the helpers, read for building the checks. A fresh independent reconciliation of all their sources and real measurements are not executed yet. The previous conclusions about LoRA and the free answers are not replaced by them.

- **The dependence of the answer on the input:** it is proposed to check whether the preference between two opposite C# programs changes, and not only whether the probability of a familiar text grows. This is a more exact question than a check of one common DPO margin.
- **The loss of the C# structure:** expression-bodied methods, different forms of lambda and composite Guard+Async requirements may be lost at different stages of E13. Each case gets a separate intervention. A narrow single-label task by itself may be correct.
- **The setup of the old exams:** the boundary train/test inside the E09 file and the E47 set with exact tags require addressed checks. They do not allow declaring the old positive results invalid in advance or abandoning BM25/kNN.
- **Objective and stopping:** a fractional legacy mask, the mixing of exact/legacy and the dependence of the reported loss on the density of the teaching vector are different questions. The current exact-v2 RP01 is protected from part of these conditions and does not use the discussed stop as the control of its batch loop.
- **Memory and replay:** a duplicate ID in the generic Unit, a substitution of independent fusion components by the same lexical features, the boundary of the 3/4 candidate and a rare hash overflow require a check of a concrete recipient. They do not prove the absence of kNN in the whole system.
- **The fixed T35:** an unchanged packet may be right for a narrow scenario set in advance. It must be checked whether it is used as an answer to a changing context and whether the confidence constant is treated as a measured quality.

The full file-by-file list is [86](86-helper-30f20781-intake.md), the concrete future checks are [87](87-new-checks-38-39.md), the method and the criterion of practical usefulness are [81](81-validation-program.md). No attached proxy was launched in this work.

