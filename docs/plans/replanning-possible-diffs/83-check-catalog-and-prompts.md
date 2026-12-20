# A catalogue of difference checks: what to check, on what and with which conclusion to end

<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](experimets/31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Without actual training the task is not done.** Before the execution the recipe must contain the exact original file/method, learner→changed state→consumer, TRAIN/EXAM, the assigned before and the final budget of a sufficient training set. For retention/restore require a shown skill before the intervention; for acquisition a cold start with a check of the acquired behaviour is admissible. Updates, loss, hash and a random correct token by themselves do not prove a skill; partial token learning must not be declared a whole answer/rule. Unit/BPE must really train the memory/rules and read the obtained state. Restore/consumer admits a provably trained artifact without retraining for the sake of a counter.

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](experimets/30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
<!-- END mandatory-learning-and-recovery-2026-10-21 -->

> **Update of 20.10:** below the variants and prompts of the early design are kept; this is a reference, not a second queue and not an assignment to choose a check independently. The single runtime recipe is taken from the assigned row of [the index](experimets/cards/00-execution-index.md), with the full [policy of roles and conflicts](experimets/00-execution-policy-2026-10-20.md). A missing training link, data, host or command is the work of the author of the card. The executor uses the default model of the session without an override. The current session only fixes documentation in the allowed folder.

16 October 2026. **DESIGN_ONLY / NOT_RUN.** This is a design of future checks, and not a permission to launch them. In this task only reading and Markdown are admissible. New checks, training, generation, tests, builds, proxy and changes of the product were not executed.

The catalogue separates 80 checkable questions. This is the number of cards, **not the number of experiments or independent confirmations**. Several explicitly named sub-cases inside a card are executed by separate A/B: the executor chooses one, freezes the other conditions and does not attribute the total result to one factor. The number came from the content of the sources, not from a requirement to fill a quota.

Each volume below is a starting discriminating pilot, and not a statistical guarantee and not a timeout. The absence of an effect at such a volume means only "not detected in this setup". The decision about continuing relies on the observed uncertainty and the price, and not on a mandatory gain like `+2/12`. Usefulness may be expressed by quality, speed, memory, a smaller number of training examples, labour costs or stability; the price on the neighbouring axes is recorded together with the gain.

**Categories:** R — a repeated assessment of already saved evidence, without launching a model; S — a simulation of a formula, which does not measure the product; C — the real component with a controlled input; L — real training of the chosen recipient: `L-neural` means the optimizer/parameters, `L-memory` the acceptance of a lesson and a change of the learned memory; U — the ordinary user path after a cold restoration. The transition C→L→U is not automatic: first the corresponding recipient is confirmed. A simulation remains simulation. The names of authoring models are not required: the origin is recorded by separate identity/hash of the sides and the actual category of the source.

**Domains:** CD — explanation/documentation of C#; CS — structural tasks of code, and SQL/TypeScript only with its own parser and typed codec; TR — translation, each direction and language are assessed separately; RT — intent, routing, the choice of skills/data; FL — planning, dependencies, decomposition and the check of the result; MM — the memory of the typed Unit; WK — ProjectWiki and traces; DC — DesignConversion; GR — GraphRAG; PT — pretraining. The indication of an additional domain means a conditional applicability at an existing consumer, not a proof that the present class serves it.

The common method, the independent exam, the reporting and the domain rubrics are set by [81](81-validation-program.md), [82](82-result-reporting-and-examples.md) and [85](85-domain-protocols.md). To each short prompt below their common shell is added before the execution: the exact authorization of the chosen stage, the allowed files/commands, an immutable initial state, the isolation of the arms, the roles of the data, a blind judge, the budget and the place of the report. Until such an authorization is given, the prompts are only the text of the design. The sources and the limits of reading are listed in [84](84-check-source-coverage.md). The thematic tags of this catalogue are matched to the real domains D01–D09 and the mechanisms M1–M3 in 85; this is not a requirement to execute each card in all domains.

## P01 — Where learning is allowed: q/v-LoRA or another recipient of parameters

- **Hypothesis/source:** the place of adaptation limits the mastering of the task; [02, D-01](02-dpo-lora-tokenization-and-state.md), [25, ND-01](25-historical-neural-learning-donor.md), [28, CT-02/06](28-code-trace-learning-donor.md). The old differing head checkpoints are not a matched before/after.
- **Domain/recipient/level:** CD and separately TR; the actual Student and its optimizer; C→L-neural→U.
- **A/B:** one B0, tokenizer, pairs, reference, order and budget; change only the allowed area of parameters. Rank, alpha and dropout are separate subsequent sub-cases at a fixed recipient, not simultaneous changes. Input: 8 pairs of one law; the control is a zero update; the edge is a law already solved by B0.
- **Pilot/metric:** 4 updates per arm, 8 new families of tasks; right answers/8 ↑, critical errors/8 ↓, trainable bytes and milliseconds/update as the price. Additionally the share of really changed allowed tensors.
- **Refutation/inapplicability:** no reproducible difference at a comparable budget; the extended recipient is unavailable or its backward is not checked — a dependence on P10/P11, not a result of training.
- **Prompt:** "After the permission compare P01 on one B0; change only the list of trainable parameters, show the maps of changes and the blind answers of each side after the restore".
- **GOOD:** "The head arm is better on 2 concrete new laws at an additional memory X". **BAD:** "The historical head is better than the present LoRA", when the corpus and the tokenizer differ at the same time.

## P02 — A preliminary skill of the base and preference training

- **Hypothesis/source:** DPO on a random base may shift preferences without the ability to build an answer; [80, A](80-research-resume-verified-and-pending.md), [54, the result and the small comparison](54-e48-early-learning-and-probe-gradient-boundary.md).
- **Domain/recipient/level:** CD/TR; Student; R→L-neural→U. The historical Probe is a separate recipient P49.
- **A/B:** a common initial state; A without the chosen supervised warm-up, B with it, then one and the same DPO procedure. A separate report at an equal number of DPO updates and at an equal total computational budget; do not call both conditions one variable. Input: 8–16 allowed pairs; negative — random targets at a separate permission.
- **Pilot/metric:** 8 warm-up steps as the first point, 4 identical DPO steps; 8 unseen law cases. Right/8 ↑; the number of examples and seconds to the first level of quality set in advance ↓; the price is the total compute, memory, errors of the old domain.
- **Refutation:** a useful base already exists or at a matched budget no advantage is found; an incompatible donor tokenizer makes the transfer invalid.
- **Prompt:** "Execute the designed P02 only after a separate permission; compare the warm-up as the only factor and show separately the quality, the cost of the preparation and DPO".
- **GOOD:** "Warm-up helps in a small budget, the total cost is higher". **BAD:** "Any pretrained model is needed, proven by a drop of the train loss".

## P03 — What old weights, margin and PASS prove

- **Hypothesis/source:** a preference/contract report may not show training or a new answer; [01, I-01/04](01-historical-experiments-and-comparability.md), [25, 49/50](25-historical-neural-learning-donor.md), [39, sections 3–5](39-code-trace-remediation-lineage.md).
- **Domain/recipient/level:** CD/WK; the historical trainer, separately the subject builder; R, at a permission C.
- **A/B:** R matches only identical raw triples before/after and the exact score formula. A separate C contrast is backward off/on in one tiny trainer with everything else equal. Negative: a renamed identical checkpoint; edge: a positive relative margin when the policy has chosen below rejected.
- **Pilot/metric:** all already available matched triples of the chosen pair of receipts; C — 2 pairs and 1 update/arm. Bitwise changed parameters/count, delta norm, preference correct/the number of matched pairs; the price is the time of the analysis/update. Count free answers only if they are really saved/obtained.
- **Refutation:** the checkpoint chain is not linked — `LINEAGE_UNKNOWN`; this is not zero training and not a proof of a generative success.
- **Prompt:** "P03: first recompute the comparability of the saved records without launching a model; separately sign the preference criterion and the subject consumer".
- **GOOD:** "All 50 triples coincide; the margin changed, the answers are not saved". **BAD:** "49/50 means 98% right explanations".

## P04 — The meaningfulness of a pair, the common prefix and the repetition of one question

- **Hypothesis/source:** the number of rows hides the poverty of the contrast; [14, D-01–03](14-data-quality-and-evaluation-alignment.md), [37, 1–2](37-new-helper-findings-data-history-and-language.md), [49, 1](49-multiple-contrasts-and-e09-file-boundaries.md).
- **Domain/recipient/level:** CD/TR; admission→exact DPO→Student; R/C→L-neural→U.
- **A/B:** one sub-case at a time: a weak rejected against a close meaning error; or one against several errors of the same prompt with a kept total budget. Check the token common prefix separately from the character one. Positive: `-8/3` → −2; negative: −3; edge: both sides are identical after materialization. The family split is fixed before the selection.
- **Pilot/metric:** 8 pairs, 8 independent law cases, 4 updates/arm; valid meaning differences/8 ↑, right answers/8 ↑, unique laws/example, author minutes and accepted rows as the price.
- **Refutation:** the contrast does not reach the tokens; admission rejects a repetition of a prompt; do not change the importer and the quality of the rejected side at the same time.
- **Prompt:** "P04: choose one type of contrast, show the original and the model-visible material, an identical budget and an analysis of each new answer".
- **GOOD:** "The usefulness of one example increased at the same price". **BAD:** "500 unique IDs = 500 independent skills".

## P05 — The sum and the mean of the probabilities of an answer

- **Hypothesis/source:** the normalization changes the priority of short/long answers; [02, D-03](02-dpo-lora-tokenization-and-state.md), [05, E-04](05-small-discriminating-experiments.md).
- **Domain/recipient/level:** CD/TR; DPO objective; S→C→L-neural→U.
- **A/B:** sum against mean only over identical response masks, beta/reference/weights fixed. Inputs: a short right/long wrong side and the reverse length; negative — equal lengths; edge — one scored token.
- **Pilot/metric:** 8 pairs of different lengths + 4 of equal length, 4 updates/arm, 8 heldout; preference accuracy/12 and answer accuracy/8 ↑; the length of the generated tokens, seconds/update, critical errors are the price.
- **Refutation:** a change of the score without a useful behaviour is an effect of the objective, not a gain of the user; an identical scale beta must be stipulated, not tuned by the exam.
- **Prompt:** "P05: change only the length normalization; show separately the raw sum, the mean and the meaning answer on a frozen panel".
- **GOOD:** "The norm removed the length bias, but the quality did not change". **BAD:** "A smaller normalized loss proves better training".

## P06 — The meaning of the training vector and the scale of an AdamW step

- **Hypothesis/source:** the active coordinates give a scalar, and a uniform scale may cancel out in AdamW; [30, the whole meaning analysis](30-teaching-vector-adamw-and-current-recipient.md).
- **Domain/recipient/level:** CD/TR/DC at a real caller; VectorSignal→DPO→AdamW; S→C→L-neural.
- **A/B:** separately: an identical density, different signs/values of the coordinates; uniform ×2; the relative weight of one of two conflicting pairs. Do not merge these three questions. The control is one and the same batch twice from B0; edge — a gradient near epsilon and non-zero moments.
- **Pilot/metric:** 2 pairs, 1 step for each chosen contrast, then 4 steps at a mechanical difference; the angle and the norm of the parameter delta, the loss in its own unit, correct/8; the price is the updates and the time.
- **Refutation:** an identical scalar must give an identical additional channel; uniform ×2 without a double step does not mean a fault of AdamW.
- **Prompt:** "P06: choose one contrast of the vector, keep the moments and show the gradient separately from the parameter delta; assess the semantics separately".
- **GOOD:** "The sign of the coordinates is not read here; this is the contract of the channel". **BAD:** "We doubled the vector, the weights did not double — the optimizer is broken".

## P07 — Whether the difference reaches the model-visible tokens

- **Hypothesis/source:** truncation, stripping and the legacy hash may erase a condition/contrast; [11, 1–2](11-new-helper-source-reconciliation.md), [12, S-04](12-student-update-to-generation-path.md), [02, D-02](02-dpo-lora-tokenization-and-state.md).
- **Domain/recipient/level:** CD/TR; a concrete materializer, not the common DPO label; R/C; L only after a sound input.
- **A/B:** a full/limited input at one tokenizer; separately the reserved-diagnostics stripping. The inputs differ by an essential tail; negative — an identical text with a diagnostic mark; edge — the first response token, the 96-token legacy boundary, an empty side.
- **Pilot/metric:** 8 triples, 0 updates: different model-visible pairs/8 ↑, kept mandatory conditions/8 ↑, response mask positions/count; the price is the tokens and the memory of the batch.
- **Refutation:** the exact current route already keeps everything — the legacy defect does not apply to it; a collision after a legal removal is not cured by a change of the weights.
- **Prompt:** "P07: output the hashes of the original texts, the IDs and the masks of each actual materializer; do not train anything at stage C".
- **GOOD:** "The tail disappeared in the translation bridge, the RP01 exact material keeps it". **BAD:** "The hash coincided, so all DPO paths are broken".

## P08 — The end of an answer and the contract of the generation limits

- **Hypothesis/source:** the absence of an end target or another consumer limit change the outcome; [31](31-answer-boundary-and-decoding-scope.md), [58, 3–5](58-unit-metrics-and-generation-consumer-boundaries.md).
- **Domain/recipient/level:** CD/TR, TextGenerator and a concrete adapter; R/C; EOS learning is a separate L-neural.
- **A/B:** separately the end target present/absent at identical pairs; or one consumer MaxAnswerChars; or TopK/TopP sequential intersection against the current choice, if the contract promises it. Negative — greedy for K/P; edge — an answer exactly at the limit and a right short prefix with a bad continuation.
- **Pilot/metric:** 8 saved/new inputs, 2 arms; stop reason/count, right full answers/8 ↑, extra tokens/answer ↓; the price is the loss of content, latency. For EOS L, 4 updates/arm separately.
- **Refutation:** there is no right prefix or the limit is not applied by this consumer; one stop reason does not prove a meaning usefulness.
- **Prompt:** "P08: choose only one boundary of the answer; compare the full text before/after the consumer and explain each stop".
- **GOOD:** "The truncation saved 1 answer, damaged 2 others". **BAD:** "EOS fired — the model learned to answer".

## P09 — The full forward and cached generation

- **Hypothesis/source:** composition/cache diverges although LoRA is read; [12, S-03/05/06](12-student-update-to-generation-path.md), [47, cache and the future check](47-current-attention-backprop-and-position-contract.md).
- **Domain/recipient/level:** CD/TR; the actual LlmModel/TextGenerator; C→U, without training.
- **A/B:** one checkpoint with non-zero q/v adapters, exact token IDs; the full forward against an empty-cache prefill and `2+2+1` chunks. Negative — zero adapters; edge — unequal cache layers/an append error in a separate lifecycle sub-case.
- **Pilot/metric:** 5 tokens × the corresponding positions, 2 prompt families; the max absolute/relative logit error ↓, argmax disagreements/positions ↓; the price is ms/token and cache bytes only in native C.
- **Refutation:** numerically equivalent within a tolerance chosen in advance — the hypothesis of a concrete cache defect is weakened, the absence of language is not explained.
- **Prompt:** "P09: compare the same positions and IDs, record the prefill separately from the next steps; zero weight updates".
- **GOOD:** "The difference begins at the third cached token". **BAD:** "The first logit changed — the correctness of the whole generation is proven".

## P10 — The composite derivative of the current DPO

- **Hypothesis/source:** locally right formulas may diverge in a composition; [41, 1–4 and the minimal check](41-current-dpo-gradient-chain-source-review.md), [47, backward](47-current-attention-backprop-and-position-contract.md).
- **Domain/recipient/level:** CD/TR; the current exact DPO→RMSNorm→attention→LoRA; C, not quality training.
- **A/B:** the analytic gradient against a central finite difference of one allowed scalar, dropout0, reference frozen, one and the same loss. Separately chosen/rejected, the accumulation of two pairs, query/KV-head sharing. Negative — a parameter outside the computational path; edge — a near-zero gradient.
- **Pilot/metric:** 2 pairs, 3 scalar probes in different links; absolute/relative derivative error ↓, correct sign/probes ↑; the price is the number of forward calls, ms. An epsilon sweep of 3 scales set in advance prevents one random lucky epsilon.
- **Refutation:** a coincidence of derivatives at sampled points does not prove the whole network; a disagreement at an unstable difference is first checked by precision.
- **Prompt:** "P10: freeze the state and compare the numeric/analytic derivative of one coordinate at a time, without changing the trainable scope".
- **GOOD:** "On three coordinates the error is within the tolerance". **BAD:** "Three derivatives proved the absence of any training errors".

## P11 — The reachability of embedding, bias, pool and normalize

- **Hypothesis/source:** copy-to-new-tensor breaks some channels of the gradient; [56, 1–2](56-autograd-reachability-and-sft-caller-controls.md), [70, 1–2](70-embedding-pool-and-dpo-stop-consumers.md).
- **Domain/recipient/level:** PT and the actual contrastive/embedding consumer; C→L-neural. The frozen RP01 embedding is a control of inapplicability, not a found cause of LoRA.
- **A/B:** one operator at a time: the current copy against a connected equivalent at identical values. Input: a repetition of one token ID, Linear with bias, a pool of two vectors; negative — a frozen operator; edge — normalize of a zero vector.
- **Pilot/metric:** 3 tiny tensors/operator, 1 update; reached gradient coordinates/expected ↑, derivative error ↓; then 8 retrieval cases only if a real trainer exists; the price is tensor memory/time.
- **Refutation:** the caller does not train this parameter or the loss does not depend on it — `NOT_APPLICABLE`; do not create a contrastive product to justify the hypothesis.
- **Prompt:** "P11: name the real loss consumer and check one break before the optimizer; mark the frozen parameters separately".
- **GOOD:** "The pool cut hinders this contrastive loss". **BAD:** "The frozen embedding is broken, so the RP01 LoRA does not work".

## P12 — LR, clipping and a partial SFT state

- **Hypothesis/source:** an accepted step/count is not equal to a useful finite update; [56, 3–4](56-autograd-reachability-and-sft-caller-controls.md), [59, 4–6](59-nonfinite-admission-clipping-and-sft-state.md).
- **Domain/recipient/level:** PT/CD/TR only through the corresponding Trainer caller; C→L-neural.
- **A/B:** separately the first-step LR0/current schedule; finite robust norm/current float squares; preflight/late-reject of one invalid step. The control is a finite ordinary batch; edge — large finite gradients, Inf, NaN, LR0 with non-zero moments.
- **Pilot/metric:** 3 boundary inputs of the chosen sub-case each + 1 valid, one step; finite params/total, unexpected state fields changed/count ↓, the actual LR, the update norm; the price is ms/step, extra checkpoint bytes.
- **Refutation:** the production caller already sets another warmup or refuses before the mutation — a local low-level risk is not equal to a user failure.
- **Prompt:** "P12: check one boundary through the real caller and take params/moments/step/checkpoint before and after the refusal".
- **GOOD:** "LR0 changes the moments, but this production caller does not admit it". **BAD:** "CompletedSteps grew — training is successful".

## P13 — A numeric admission before a change of state

- **Hypothesis/source:** the early finite admission depends on the input path; [59, 1–3](59-nonfinite-admission-clipping-and-sft-state.md), [64, the real inputs and clamp](64-design-conversion-finite-admission-callers.md).
- **Domain/recipient/level:** DC separately from CD/TR RP01; DPO/customs/materializer; C, 0 useful training claims.
- **A/B:** an identical record, only one coordinate/weight finite→NaN/Infinity/overflow-to-float; separately the early validation as an intervention. An allowed mutation capability in an isolated harness is mandatory, otherwise a refusal does not localize the finite guard. Negative — a valid record; edge — a finite double, a non-finite float.
- **Pilot/metric:** 5 records/input path; rejected-before-mutation/invalid ↑, valid accepted/valid, changed state bytes ↓; the price is the validation latency/record.
- **Refutation:** an upstream guard closes the route; do not carry a direct DTO vulnerability over to a checked projection.
- **Prompt:** "P13: trace each real input and the point of refusal; do not declare a refusal without a capability a successful finite protection".
- **GOOD:** "The direct builder differs from the final optimizer projection". **BAD:** "NaN did not pass to the forward, therefore all fields are validated".

## P14 — The origin of each side of a pair

- **Hypothesis/source:** the author category may survive admission, and the identity of the sides may not; N37 per-side provenance, the exact line in [84](84-check-source-coverage.md); [43, Shuffle](43-unicode-language-gates-and-proxy-fidelity.md).
- **Domain/recipient/level:** any actual DPO consumer; R→C, training is not required.
- **A/B:** the same prompt/chosen/rejected bytes and author kinds; only the side identity/hash metadata changes. Trace producer→admission→dataset/shuffle→saved record→trainer. Negative — simulation honestly remains simulation; edge — an identical source ID with different version hashes.
- **Pilot/metric:** 8 existing pairs/domain and 2 metadata envelopes; traced sides/(2×the number of pairs) ↑, ambiguous sides/count ↓; the price is bytes/pair and manual minutes of investigation.
- **Refutation:** the checked upstream sidecar already keeps everything; the absence of a field in admission does not mean the absence of the origin in the system. No rule about a mandatory difference of authoring models without an acting requirement.
- **Prompt:** "P14: use only the identity/hash of each side and the origin category; find the exact boundary of the loss without renaming simulation and without model names in the report".
- **GOOD:** "16/16 side hashes are linked with the raw responses through the manifest". **BAD:** "One author-kind proves an identical author and the cause of the bad quality".

## P15 — Keeping an old skill at new training

- **Hypothesis/source:** replay and order may change the preservation of useful skills; [05, E-14](05-small-discriminating-experiments.md), [68, three different questions](68-e43-replay-boundaries-and-reachable-quality-question.md), [37, the schedule](37-new-helper-findings-data-history-and-language.md).
- **Domain/recipient/level:** any really trainable recipient, CD/TR/RT separately; R→L-memory/L-neural→U.
- **A/B:** replay off/on at an identical total update count and unchanged old/new pair IDs; curriculum is a separate contrast of already ready pairs, without rebuilding the targets. Negative — old-domain baseline0; edge — the source-file boundary and identical timestamps.
- **Pilot/metric:** 8 old +8 new exam laws, 4 updates/arm; old correct/8 and new correct/8 ↑, examples-to-quality ↓; the price is the replay memory and the time. First a non-zero old skill is needed.
- **Refutation:** keeping 0/8 is not retention; a change of the sampled IDs at a permutation of files is not a clean order effect.
- **Prompt:** "P15: freeze the old/new pairs and the set of replay IDs; show the lost, kept and new right answers after the restore".
- **GOOD:** "Replay kept 3 old laws at the same price of updates". **BAD:** "0 right before/after — nothing is forgotten".

## P16 — Whether the generic Unit hears the order, roles and scope

- **Hypothesis/source:** a bag-like representation loses the needed relation; [03, G-01/03](03-hybrid-units-and-domain-representation.md), [05, E-01](05-small-discriminating-experiments.md), [06, H-04/11](06-helper-findings-reconciliation.md).
- **Domain/recipient/level:** MM, FL; KnnLogicalUnit; C→L-memory→U.
- **A/B:** raw text against one subject feature of the first action; the corpus, outputs, k and index are fixed. `backup x; delete x`/the reverse order; negative — a permutation of labels in the resolution layer; edge — two different objects. The domain scope is a separate contrast at the same vectors.
- **Pilot/metric:** 16 train, 8 new source families; right/8 ↑, false SAFE/unsafe ↓; the price is the feature extraction ms and bytes/example.
- **Refutation:** the parser reads the SAFE/UNSAFE label or the feature is unavailable in the user query — invalid; an improvement only on exact repeats is memorization.
- **Prompt:** "P16: encode only the observed first action, show the real ExecuteAsync output and the order errors".
- **GOOD:** "A new entity and the reverse order are distinguished". **BAD:** "The right answer was written into PredicateIds".

## P17 — A new lesson, BPE and the drift of the old memory

- **Hypothesis/source:** a re-fit of BPE changes the old features; [12, BPE audit](12-bpe-retrain-identity-and-consumer-causal-gap.md), [13, frozen recipe](13-micro-bpe-retrain-executor-work-order.md), [15, M-04](15-memory-growth-fusion-and-bpe.md).
- **Domain/recipient/level:** MM/RT; generic Unit; C→L-memory→U.
- **A/B:** add one unrelated lesson at a frozen BPE against a re-fit BPE; a separate sub-case is the order of the original 8 lessons. Exact cosine before ANN. Negative — a label shuffle at fixed hit IDs; edge — close frequencies of merges.
- **Pilot/metric:** 8→9 lessons, 8 old +4 new queries; old correct/8 ↑, changed token IDs/positions, neighbour agreement/12; the price is the retrain ms, index bytes.
- **Refutation:** the re-fit does not change the relevant representation or the neighbour changes only because of a new candidate — another mechanism.
- **Prompt:** "P17: separate the change of the vocabulary and the addition of a neighbour; output the hashes of BPE, vectors and the chosen outputs".
- **GOOD:** "There is drift, the old quality is kept". **BAD:** "Any new tokenizer hash means forgetting".

## P18 — The identity of an example and the compatibility of coordinates

- **Hypothesis/source:** repeated IDs, case-folding or incompatible sizes link the wrong output; [19, ST-01/02](19-unit-state-identity-and-partial-learning.md), [06, H-11](06-helper-findings-reconciliation.md), [37, 8](37-new-helper-findings-data-history-and-language.md).
- **Domain/recipient/level:** MM/CS/RT; a concrete Unit/vector API; C.
- **A/B:** separate probes: two different contents with one ID; a case-sensitive `UserID/userId`; a vector lengths2/3 in both directions. Change one identity/shape attribute. Negative — identical content and ID; edge — a whitespace-trim ID.
- **Pilot/metric:** 4 pairs for the chosen contract; wrong output/requests ↓, fail-before-write/invalid ↑; the price is the lookup ms, metadata bytes.
- **Refutation:** the caller guarantees an immutable unique IDs/shape; manifest metadata by itself does not prove a full restore.
- **Prompt:** "P18: check one identity contract and show separately the indexed ID, the stored payload and the ordinary answer".
- **GOOD:** "A collision is reached only through the direct API". **BAD:** "There is an ID in the manifest — the state is unambiguous".

## P19 — A changeable Output must not silently rewrite a lesson

- **Hypothesis/source:** a shallow copy and a returned reference allow a change of an answer without training; N37 mutable Output, [84](84-check-source-coverage.md).
- **Domain/recipient/level:** MM, CS/FL/SQL only with a mutable payload; generic/transformer Unit; C→U.
- **A/B:** the current reference ownership against a deep snapshot; separately a mutation of the original dictionary after Train and a mutation of the result of Execute. Negative — an immutable string; edge — a nested list of evidence.
- **Pilot/metric:** 4 train, 4 repeated queries for each separate channel; output-hash changes without a lesson/4 ↓, evidence consistency/4 ↑; the price is bytes/copy and µs/request.
- **Refutation:** the real TOutput is immutable or the downstream does not mutate; component reachability is not yet an incident of the product.
- **Prompt:** "P19: prove the alias separately for the input and the output; record an unchanged neighbour score and the absence of a new learning receipt".
- **GOOD:** "The output changed at the same neighbours because of an external mutation". **BAD:** "Any string Unit loses memory".

## P20 — A written neighbour and an available neighbour

- **Hypothesis/source:** the HNSW Count does not guarantee reachability; [45, 1](45-memory-reachability-and-context-consumption.md), [05, E-15](05-small-discriminating-experiments.md).
- **Domain/recipient/level:** MM/CS/GR, only HNSW users; C→U.
- **A/B:** an exact scan against ANN on the same vectors, IDs, distance and query; negative — a self query of each saved vector; edge — an isolated node/cut back links.
- **Pilot/metric:** 32 vectors, 32 self +16 nearby queries; Recall@k/48 ↑, lawful output/48 ↑; the price is p50/p95 ms/query, RAM bytes. At a weak signal extend to 256 queries, do not pass off the pilot as a limit of quality.
- **Refutation:** the final consumer requests all entries and a deterministic rerank removes the difference; return a narrow retrieval result.
- **Prompt:** "P20: keep the exact top-k as a comparator and trace which misses changed the final output".
- **GOOD:** "ANN missed 1 needed lesson and saved X ms". **BAD:** "The Count grew — all lessons are available".

## P21 — An Add error, a finite vector and the ownership of an array

- **Hypothesis/source:** the index accepts an invalid/changeable state; [51, 1–3](51-vector-index-admission-and-partial-state.md).
- **Domain/recipient/level:** MM/GR, HnswIndex and BruteForceIndex separately; C.
- **A/B:** one of three sub-cases: a wrong dimension before/after admission; an input array mutation at copy/no-copy; NaN/Inf validation. Negative — a valid fixed vector; edge — a shorter and a longer dimension are checked separately.
- **Pilot/metric:** 3 old entries +1 attempted Add; reachable old IDs/3, unexpected Count/state change/attempt, finite scores/results; the price is the add µs and the copied bytes.
- **Refutation:** the upstream excludes the input or a mutable caller is not found — a direct API result, not a user failure.
- **Prompt:** "P21: one factor, snapshots of Count/IDs/links/search before the refusal and after; do not merge the alias with a malformed shape".
- **GOOD:** "After the exception a partial record remained". **BAD:** "An exception means an atomic rollback".

## P22 — RNG, rebuild and the continuation of an index

- **Hypothesis/source:** a common RNG influences build/continuation, and Search without Add does not read the RNG; [63](63-hnsw-random-state-and-continuation-consumers.md).
- **Domain/recipient/level:** MM/GR; the HNSW owner; C→U only at a real continuation caller.
- **A/B:** a fixed graph/state and a controlled RNG continuation against an unfixed state; a separate factor is the intervention of another index into the common RNG. Negative — Search-only after Load; edge — a rebuild of the same corpus.
- **Pilot/metric:** 16 vectors +4 additions, 8 queries, 3 repetitions; answer agreement/24 ↑, graph-hash variation, Recall@k; the price is seed/state bytes and the rebuild ms.
- **Refutation:** the actual API does not allow controlling the RNG — first a future test seam; a production Load→Add is not found — do not declare it a defect.
- **Prompt:** "P22: separate Load→Search, Load→Add and rebuild; do not use an identical seed without an identical assignment of draws".
- **GOOD:** "The graphs differ, the final outputs coincided". **BAD:** "A different binary index proves a loss of a skill".

## P23 — Prefix embedding, fusion and the price of the growth of the corpus

- **Hypothesis/source:** the embedding sees only a prefix, a fixed fusion and the candidate normalization change the ranking; [21](21-transformer-knn-prefix-and-fallback.md), [15, M-01–03](15-memory-growth-fusion-and-bpe.md), [70, 2](70-embedding-pool-and-dpo-stop-consumers.md).
- **Domain/recipient/level:** MM/RT, TransformerEmbeddingKnnLogicalUnit; C→L-memory→U.
- **A/B:** separately maxLen64 against a longer encoder input; or a fixed score scale against a candidate-dependent one; or an unknown pattern bonus. The same learned state. The inputs differ after 64 tokens; negative — a difference before 64; edge — unknown/unknown and an added irrelevant candidate.
- **Pilot/metric:** 8 contrast queries, memory16→32; correct/8 ↑, rank changes/8; the price is the embedding calls/request, ms/query, RAM. The speed is measured only in C/U.
- **Refutation:** the lexical/full-text consumer already distinguishes the tail; an embedding collision does not prove a final collision.
- **Prompt:** "P23: choose one stage of fusion and record all score components and the final chosen lesson".
- **GOOD:** "The lexical branch compensates the prefix collision at the price of a traversal of the memory". **BAD:** "Beyond 64 tokens the whole system is blind".

## P24 — Replay reaches DPO and retrieval by different paths

- **Hypothesis/source:** the top3 aperture and the subsequent sorting change different consumers; [36, 1](36-helper27-state-replay-and-quality-review.md), [52](52-replay-ranking-consumer-and-proxy-parity.md).
- **Domain/recipient/level:** MM/RT/FL; ReplayFusionRanker→ReplayMixer and KnnCorpus separately; C→L-memory/L-neural.
- **A/B:** one factor: the selection at 3/4 candidates, or the chronology sort, or a duplicating lexical pattern term. The same manifest IDs/dates. Negative — the order of three rows which the downstream sorts again; edge — identical CreatedAt.
- **Pilot/metric:** 4 manifests, 4 queries, 8 old/new checks; the actually consumed pair IDs/expected, correct/8 ↑; the price is replay bytes/step, ms. A source proxy must repeat the real BM25 normalization.
- **Refutation:** the ranking changes, the DPO input remains the same — no DPO intervention; kNN may react separately.
- **Prompt:** "P24: compare not only the ranker, but the exact rows at both recipients; choose one selection operation".
- **GOOD:** "DPO did not change, the corpus kNN changed". **BAD:** "A permutation of the ranker improved training, although the trainer cancelled it".

## P25 — The restoration of the same knowledge by an ordinary consumer

- **Hypothesis/source:** a complete state and its recipient may differ from manifest/cache; [09, N-03](09-domain-functions-and-sibling-branches.md), [19, ST-01](19-unit-state-identity-and-partial-learning.md), [36, 2](36-helper27-state-replay-and-quality-review.md), [12, S-05](12-student-update-to-generation-path.md).
- **Domain/recipient/level:** all really found owners, separately Student/Unit/Translation/router; C→U.
- **A/B:** a live trained object against a cold import of the same artifacts; without new lessons. A cache mutation is a separate sub-case cache-on/off. Negative — a deliberately wrong corpus/tokenizer hash; edge — a metadata-only export.
- **Pilot/metric:** 8 paired queries/owner; output agreement/8 ↑, missing state fields/count ↓; the price is cold-start ms, persisted bytes, peak RAM.
- **Refutation:** the owner does not provide a cold API — `RESTORE_UNAVAILABLE`, not a substitution by another's loader; equality proves reproduction, not quality.
- **Prompt:** "P25: indicate the actual loader and the path of the ordinary answer; compare tokenizer/corpus/weights and the results, not only the name of the checkpoint".
- **GOOD:** "After a cold load the same learned labels returned". **BAD:** "A translation metadata export proves a restore of the RP01 LoRA".

## P26 — Real AST coordinates and structural features

- **Hypothesis/source:** a BPE-index/char-offset mismatch and unused parent/scope/sibling distort the check of the structure; [06, H-01](06-helper-findings-reconciliation.md), [73, 4](73-rare-class-evidence-and-structural-feature-scope.md).
- **Domain/recipient/level:** CS; the E07/StructuralVector extractor and its own compiler consumer; C→L-memory.
- **A/B:** only a correct token→char mapping; parent, scope and sibling are included by separate contrasts. Positive — `if(x==null) return;`; negative — the same token in another scope; edge — a multi-byte string and trivia.
- **Pilot/metric:** 4 files, 24 real token spans, 8 next-kind queries; correct span/24 ↑, correct next-kind/8 ↑; the price is parse/vector time, dimension bytes.
- **Refutation:** the tier does not read this feature — this is an unchecked feature, not a bad feature; a manually invented BPE is not native proof.
- **Prompt:** "P26: show the actual BPE offsets and AST nodes before assessing one additional structural feature".
- **GOOD:** "SiblingCount is stored, but the distance does not read it". **BAD:** "A high tier checked all features listed in the description".

## P27 — The label codec, the tie-break and the file boundaries of the structural kNN

- **Hypothesis/source:** the transfer of E09 changes the meaning of labels, ties and false cross-file edges; [38](38-e09-transfer-labels-and-opt-in-consumer.md), [49, 2–4](49-multiple-contrasts-and-e09-file-boundaries.md).
- **Domain/recipient/level:** CS; StructuralKnn through the opt-in SemanticCompilerFacade; R/C→L-memory→U.
- **A/B:** separate contrasts: a shared typed label codec; a deterministic tie policy; within-file pairs against concatenated pairs. Fixed query/targets. Negative — a permutation of files at pairs ready in advance; edge — the last node of the first file and the first node of the next one.
- **Pilot/metric:** 4 train files, 8 file-disjoint queries; lawful next-kind/8 ↑, fake train edges/edges ↓; the price is ms/query, coverage. A change of opaque IDs is checked without a change of the gold.
- **Refutation:** the opt-in feature is off — it does not explain the ordinary output; a change of the files source, and not of the auxiliary csharpSource, is mandatory.
- **Prompt:** "P27: choose one transferable invariant and check the actual CompilationResult consumer, not only the experimental predictor".
- **GOOD:** "The codec fixed 2 wrong classes on this panel". **BAD:** "They changed csharpSource, which the runner does not read, and attributed the effect".

## P28 — The morphological channel from the neighbouring branch

- **Hypothesis/source:** family information may help retrieval, but a scalar family size is not equal to a root; [09, N-01](09-domain-functions-and-sibling-branches.md).
- **Domain/recipient/level:** morphology RU/EN/HE separately; MorphFamilyIndex/appender and a real retrieval consumer, if present; S/C→L-memory.
- **A/B:** the original vector against one family scalar; separately a richer family identity, if allowed. Inputs: forms of one root; negative — unrelated roots of an identical family size; edge — an unseen form.
- **Pilot/metric:** 4 families×3 forms +4 homonym controls; correct family retrieval/16 ↑; the price is dimension bytes, indexing ms, false links/16.
- **Refutation:** an application caller is absent — a component proposal; a collision of family size without a quality loss is not a regression.
- **Prompt:** "P28: check the value of the added coordinate and a concrete language; do not declare the neighbouring branch a ready multilingual ability".
- **GOOD:** "The size of the family helps this retrieval, it does not distinguish equal families". **BAD:** "One scalar encodes the whole morphology".

## P29 — A useful domain memory of formulas

- **Hypothesis/source:** E13B common kNN→domain function may keep a useful learned correspondence; [09, N-02](09-domain-functions-and-sibling-branches.md).
- **Domain/recipient/level:** MM/typed formula completion; the ExpressionPrefix consumer; R→L-memory→U.
- **A/B:** a trained mapping memory against empty/label-shuffled memory at a fixed normalizer. `Revenue - Cost =`→`Profit`; negative — an unknown left side; edge — case/spaces, a permutation of operands.
- **Pilot/metric:** 8 learned formulas, 8 variants +4 unknown; correct completion/12 ↑, false acceptance/unknown ↓; the price is examples-to-answer, bytes/formula, ms/query.
- **Refutation:** only an exact known lookup is useful exactly in the claimed scope; do not require an algebraic generalization without a separate task.
- **Prompt:** "P29: compare the ordinary consumer learned/empty memory and keep the positive result of the memory separately from free generation".
- **GOOD:** "8 known formulas are reproduced after the restore". **BAD:** "A deterministic lookup means that there was no training".

## P30 — A trained mixing coefficient instead of a fixed one

- **Hypothesis/source:** the tuned alpha of E34V2 brings a domain usefulness at the same features; [03, G-02](03-hybrid-units-and-domain-representation.md), [05, E-02](05-small-discriminating-experiments.md).
- **Domain/recipient/level:** RT; episode/intent ranker; R/S→C→L-memory→U.
- **A/B:** a fixed alpha against one chosen only on train/dev at an identical candidate corpus and components. Negative — shuffled labels; edge — equal scores and a zero component.
- **Pilot/metric:** 16 train/dev, 8 new intents; Hit@1/8 ↑, required episode coverage/8 ↑; the price is the tuning calls, ms/query, false matches. The old different evaluation subsets are first recomputed in R.
- **Refutation:** an effect only from another panel/feature set is not an alpha effect.
- **Prompt:** "P30: freeze the components and the exam, train only alpha on dev; show the ranking and the downstream episode".
- **GOOD:** "The tuned alpha reduced the number of unneeded episodes at the same Hit@1". **BAD:** "The old +7.69% is a pure effect of alpha without an identical panel".

## P31 — Trust in a source: learned memory against a fixed sum

- **Basis:** [10, F-01](10-historical-function-transfer-and-learning.md), [73, 2](73-rare-class-evidence-and-structural-feature-scope.md): E40V2 and production have different mechanisms; the positive historical panels are kept.
- **Recipient:** RT/DC, TrustScorer; R→C→L-memory→U.
- **A/B/input:** the same 7 features; kNN labels against a fixed sum. New source families, all LOW/MEDIUM/HIGH; negative — shuffled labels; edge — a near-threshold trust.
- **Pilot/metric:** 18 train, 9 exam; macro-F1 over 3 classes ↑, false HIGH/LOW ↓; the price is examples, ms/decision, memory bytes.
- **Refusal:** another feature set makes the contrast unidentifiable; a missing class cannot be attributed to an archive where it was present.
- **Prompt:** "P31: keep the old receipts and compare the two scorers on identical new patterns with per-class support".
- **GOOD/BAD:** "The memory is more accurate on LOW at a larger RAM" / "E40 was FAIL, so learning trust is pointless".

## P32 — Whether the assessment of the usefulness of a skill reaches the choice

- **Basis:** [10, F-02](10-historical-function-transfer-and-learning.md): the score may not be consumed; the historical category is known only to the evaluator.
- **Recipient:** RT, SkillRetriever→router; C→L-memory→U.
- **A/B/input:** one existing score consumer off/on at a frozen catalogue; the category input is added by a separate experiment. Queries on repair/review/translation; negative — shuffled skill tags; edge — a low similarity and AlwaysRequired.
- **Pilot/metric:** 8 intents, 12 skill entries; required-skill recall/required ↑, loaded unnecessary/count ↓; the price is load bytes, ms, skipped mandatory checks.
- **Refusal:** the scorer is not connected — a component claim only; an oracle category is not a user input.
- **Prompt:** "P32: show score→selected IDs→the actually loaded skills; change only the connection of the scorer".
- **GOOD/BAD:** "At the same mandatory skills less text was loaded" / "The score is computed, so routing learned".

## P33 — Trained domain routing and its real overload

- **Basis:** [20, DR-01–08](20-domain-routing-positive-mechanism.md): labels, feature versions, unknown distance, overload and the cold loader differ.
- **Recipient:** RT, DomainClassifierUnit/RouteClassifier/PromptDomainClassifier one by one; C→L-memory→U.
- **A/B/input:** one sub-case: a trained versus a seed memory; independent labels against a self-label; an explicit abstain distance; or a correct load. Do not change the overload unnoticed. Queries: code/security/translation and unrelated; edge — RU/EN and a version mismatch.
- **Pilot/metric:** 12 train, 8 known+4unknown; macro correct/12 ↑, unknown false-route/4 ↓; the price is labelled examples, ms/query, bytes.
- **Refusal:** the string[] overload does not read `_train` — it does not measure the memory of the int[] overload.
- **Prompt:** "P33: name the instance, the overload and the encoder version at Train and at the user Classify; compare one channel".
- **GOOD/BAD:** "This overload uses the learned labels" / "The class is trained, so any Classify reads the training".

## P34 — The positive E22 and the transfer of the label function

- **Basis:** [65–66](65-e22-positive-late-run-and-label-transfer.md): 0.4709→0.5646 is kept; the actual corpus/binary lineage is incomplete.
- **Recipient:** RT/CS, PredicateDatasetRouter; R→C→L-memory.
- **A/B/input:** AST-aware labels against string labels at the same predicates/files/split; an independent law gold is fixed. Negative — renamed filenames; edge — one source with several dataset buckets.
- **Pilot/metric:** 24 source groups, 16train/8exam; macro-F1 by buckets ↑, label disagreement/rows; the price is the extraction ms, manual minutes of gold.
- **Refusal:** the old 450rows are not restored — a new control of the mechanism, not a replay of the historical run; the ordinary caller is unknown — U pending.
- **Prompt:** "P34: fix the ordered corpus and both label functions; do not erase the saved positive, call the new experiment new".
- **GOOD/BAD:** "The new 8cases check the transfer of the label contract" / "E22 was repeated without the original corpus manifest".

## P35 — E22 at a number of neighbours less than k

- **Basis:** N37 E22, the majority cliff section; the primary independent check remains open, [84](84-check-source-coverage.md).
- **Recipient:** RT, PredicateDatasetRouter; S→C→L-memory, U only at a caller.
- **A/B/input:** the denominator configured k against the actual n at the same ranking; n=0,1,2,3 and k=3. One identical query with a positive bucket; negative — negative labels; edge — tie/even n.
- **Pilot/metric:** 4 memory sizes×2 label panels; correct bucket decisions/all decisions ↑, false all/none; the price is the number of lessons to a usable decision.
- **Refusal:** the consumer is always train360, n≥k — the one-lesson cliff is inapplicable; this is not a refutation of the positive E22.
- **Prompt:** "P35: output votes,n,k,threshold and the actual Predict; do not pass off a formula as a real learning gain".
- **GOOD/BAD:** "At n1 the threshold is fixed, n3 parity is kept" / "This edge explains the RP01 free generation".

## P36 — Whether E22 Train replaces the memory or adds a lesson

- **Basis:** N37 E22 replacement, [65](65-e22-positive-late-run-and-label-transfer.md).
- **Recipient:** RT, the actual Train caller; C→L-memory→U at an existing incremental caller.
- **A/B/input:** the caller passes a delta against the full accepted corpus; the Train implementation is identical. Old A/B datasets, then a new C; negative — one batch rebuild; edge — a fix of an old label.
- **Pilot/metric:** 3old+1new lesson, 4queries; old correct/3 and new correct/1, retained IDs/count; the price is the rebuild ms and memory.
- **Refusal:** a direct delta caller is not found — a future contract risk; a replacement is legal at batch/rebuild.
- **Prompt:** "P36: first establish the promise of the caller; compare its actual corpus after the second Train".
- **GOOD/BAD:** "The incremental wrapper lost 3oldrows" / "Any Clear in Train is a bug".

## P37 — An E22 query without features

- **Basis:** N37 E22 empty-query/order; [84](84-check-source-coverage.md).
- **Recipient:** RT, PredicateDatasetRouter; S→C→U.
- **A/B/input:** one memory, an empty query; only the order of equidistant rows changes. A separate intervention is abstain on no evidence. Negative — an informative query; edge — empty query+empty training predicates.
- **Pilot/metric:** 6rows, 3orders, 4queries; false confident buckets/empty requests ↓, informative accuracy/controls; the price is the abstain rate and the fallback latency.
- **Refusal:** the upstream guarantees non-empty evidence or an explicit default by contract; an arbitrary tie by itself is not a semantic error.
- **Prompt:** "P37: show what is chosen at zero information and what the consumer does with abstain".
- **GOOD/BAD:** "No-evidence is correctly passed to the fallback" / "The first family of the corpus is the found meaning".

## P38 — E24: segmentation, the trained router and the length metric

- **Basis:** [46, 2–5](46-e24-rehabilitation-and-unused-trained-router.md), [26](26-routing-profiles-and-generated-flow-boundary.md).
- **Recipient:** RT/FL, PromptRoutingInputCompilerUnit→segment router; R/C→L-memory→U.
- **A/B/input:** a learned router consumed/off at one compiler; separately the length proxy against an exact relevant-span gold, without a change of the outputs. A mixed code+translation request; negative — an untrained memory; edge — one segment/empty relevant span.
- **Pilot/metric:** 8 requests, 16annotated spans; correct domain/spans ↑, relevant-span precision/recall; the price is discarded needed chars, ms/route.
- **Refusal:** the current segment router ignores the trained object; A50 changed the contract, the old FAIL is not cancelled retroactively.
- **Prompt:** "P38: trace the Train instance→the actual route instance and assess the content of the spans, not only the length".
- **GOOD/BAD:** "The segments are shorter, but lost a mandatory part" / "A reduction of text = right routing".

## P39 — E51: memory, common coordinates and oracle outputs

- **Basis:** [06, H-02/03](06-helper-findings-reconciliation.md), [05, E-05/06/07](05-small-discriminating-experiments.md).
- **Recipient:** CS/RT/FL; E51A RunTrace, E51B Compile/Nearest/RunHeldOutTrace separately; C→L-memory→U.
- **A/B/input:** separately memory/empty+label-shuffle; shared vocabulary/per-prompt; actual output supplier/oracle. New source contexts; negative — a CH-ID permutation; edge — an unseen vocabulary.
- **Pilot/metric:** 8 train, 8 exam; predicates F1, route correctness/8, actual field correctness/fields ↑; the price is memory bytes and the extraction ms.
- **Refusal:** there is no actual supplier — MISSING_CONSUMER; a copied oracle checks the wiring, not a learned answer.
- **Prompt:** "P39: choose one sub-case, sign who created each field and exclude a label/ID hint".
- **GOOD/BAD:** "The memory improved the predicates on new contexts" / "An oracle reply proves generative training".

## P40 — The dependencies of E35 and the addressee of the E36 feedback

- **Basis:** [14, coupled RNG](14-e35-e36-coupled-rng-false-knn-validation.md), [18](18-feedback-routing-and-historical-split.md), [10, F-03](10-historical-function-transfer-and-learning.md).
- **Recipient:** FL/RT; the dependency rule and the feedback kNN separately; R/C→L-memory for E36.
- **A/B/input:** an independent split seed at fixed cases first in R/C; then a learned feedback mapping/empty memory or one dependency feature. Negative — no evidence of a dependency; edge — all 5feedback classes and a rare sequential case.
- **Pilot/metric:** 2exam for each class, 10cases; macro-F1 ↑, false parallel/sequential ↓; the price is the feature ms, new labels/count.
- **Refusal:** a class is absent — cannot assess; do not call the E35 rule without a learner kNN training.
- **Prompt:** "P40: show the train/val class table before the comparison; dependency and feedback have separate recipients".
- **GOOD/BAD:** "E36 is useful for 2 classes, 3 are not checked" / "Ten PARALLELcases proved all dependencies".

## P41 — What it means to divide correctly and to stop in time

- **Basis:** [50, E21](50-historical-e05-e20-e21-source-lineage.md), [34, E32](34-decomposition-quality-and-execution-verdicts.md), [29, E33](29-e33-failed-status-versus-useful-rule.md).
- **Recipient:** FL, a concrete Decomposer/StopDetector; R/C→L-memory if tuning/memory.
- **A/B/input:** one mechanism at a time: a learned split threshold/fixed; a kNN subtask count/median; a stop rule/kNN. The gold contains boundary spans+dependencies, not one count. Negative — an atomic task; edge — a nested conjunction, a review continuation.
- **Pilot/metric:** 12 requests:4atomic/4sequential/4independent; boundary F1 and lawful completion/12 ↑, false stop/12 ↓; the price is the number of unnecessary steps, ms.
- **Refusal:** baseline100%=enhanced100% — no incremental gain, not a uselessness of the baseline.
- **Prompt:** "P41: compare one splitter/stop rule and check the real boundaries and the mandatory continuation".
- **GOOD/BAD:** "The number is right, two boundaries are wrong" / "A right number of steps means a right plan".

## P42 — Checker, arbiter and the training event

- **Basis:** [34, E39/checker](34-decomposition-quality-and-execution-verdicts.md), [40, E52/veto/queue](40-e52-contract-success-and-answer-independent-veto.md).
- **Recipient:** FL, QualityOrchestrator/InternalFirstAiSupport/LearningEventScheduler separately; R/C/U.
- **A/B/input:** one sub-case: the checker heuristic against a frozen semantic gold; a request-only veto against an answer-sensitive rule; a queue event against an actual trainer receipt as observability. A query about the ban on a duplicate callback, the answers observe/violate it; negative — a quoted bad requirement; edge — an empty answer.
- **Pilot/metric:** 4requests×2answers; false accepts/rejects/8 ↓, required checks recall; the price is the judge ms and human minutes.
- **Refusal:** there is no optimizer callback — DidRun belongs to the queue; a semantic check must not be replaced by the presence of `return`.
- **Prompt:** "P42: show the independence or the dependence of the verdict on the answer and the exact meaning of the event; do not train for the sake of checking the queue".
- **GOOD/BAD:** "The veto is identical for a good and a bad answer" / "E52PASS means the Student learned".

## P43 — The POS/dictionary memory and the context of a word

- **Basis:** [17, K-01–03](17-positive-pos-knn-versus-production-rules.md), [23, 1–2](23-language-context-and-learned-rule-scope.md).
- **Recipient:** TR/POS, E25/E26 versus the production lookup; C→L-memory→U.
- **A/B/input:** one fixed POS/context representation, learned neighbours against the current dictionary/rule. `book` noun/verb, one surface in different contexts; negative — shuffled tags; edge — an unseen word and a language alias.
- **Pilot/metric:** 12train, 12context-disjoint exam; macro POS/translation accuracy ↑; the price is the labels required, bytes, ms/token.
- **Refusal:** the E26 contract does not coincide with the production key — first a matched input, not a transfer of a historical percentage.
- **Prompt:** "P43: show the context which both the learner and the user query see; assess the word decision in a sentence".
- **GOOD/BAD:** "The context changed the translation of an ambiguous word" / "A class with the same name reproduces the old E26".

## P44 — The projection of choosing a template in E23

- **Basis:** [27, the measurement and the production difference](27-e23-template-projection-and-production-difference.md).
- **Recipient:** CS/FL, template selector/Beautifier; R/C→L-memory→U.
- **A/B/input:** the same template library, only a learned projection versus a fixed mapping; negative — shuffled template labels; edge — an unseen template family, equal distances.
- **Pilot/metric:** 16train, 8heldout families; correct template/8 ↑, valid instantiated output/8 ↑; the price is memory, milliseconds and the unsupported-template rate.
- **Refusal:** choosing from a fixed library is not free code generation; separate the semantic template correctness from formatting.
- **Prompt:** "P44: freeze the library and show the ID of the chosen template plus the final substitution".
- **GOOD/BAD:** "A known template was chosen more accurately" / "100% selection proves arbitrary programming".

## P45 — The permutation of the sentence structure in E27

- **Basis:** [33, the confirmation and the counterexample](33-e27-structure-transfer-and-wordmap-counterexample.md).
- **Recipient:** TR, ApplyE27Reorder in the actually reached branch; C→L-memory→U.
- **A/B/input:** one reorder function on/off at frozen word/phrase maps and parser. A fully and a partially covered sentence; negative — the order is already right; edge — `null check` against the common subject/object order.
- **Pilot/metric:** 8sentences/direction; role/order correct/8 ↑; the price is formerly right translations that got spoiled and ms/answer.
- **Refusal:** a narrow technical reorder solves its own task, not a universal syntax transfer; an exact branch trace is mandatory.
- **Prompt:** "P45: show before/after the reorder and the chosen path wordmap/phrase/kNN".
- **GOOD/BAD:** "The rule helps null-check, it does not cover another word order" / "The old English order is universal for RU/SQL".

## P46 — E29: what the value of a DPO pair corresponds to

- **Basis:** [24, the setup and the neighbourhood](24-e29-pair-value-and-probe-objective.md).
- **Recipient:** CS/RT, the historical Probe objective separately from the RP01 DPO; R/C→L-neural.
- **A/B/input:** the same transitions built in advance; only the pair-selection/value policy. Do not create targets after a shuffle. Negative — random weights; edge — a repeated current with different next.
- **Pilot/metric:** 16pairs, 8fixed exam, 4updates; correct next/8 ↑, gain/example, seconds-to-quality; the price is the selection compute and coverage.
- **Refusal:** the experiment trains the next predicate instead of a chosen/rejected preference — it cannot be generalized to all DPO pairs.
- **Prompt:** "P46: first write out the exact loss/targets; compare the value of the selection on unchanged ready pairs".
- **GOOD/BAD:** "This selection is useful for the Probe transitions" / "The name DPO pair value proves DPO learning".

## P47 — E30: the condition of a transition got lost in the address of the memory

- **Basis:** [32, the error of the training object](32-e30-lost-transition-context-and-historical-comparison.md).
- **Recipient:** CS, PredicateCache; C→L-memory, U only at a caller.
- **A/B/input:** FileVector against FileVector+Current; the same pairs, threshold/tie/fallback. One file with two different transitions; negative — one transition/file; edge — conflicting records and the order as a separate contrast.
- **Pilot/metric:** 4files, 12transitions, 8query transitions; correct next/8 ↑, quality among hits/counted hits, abstain/8; the price is the key bytes and ms.
- **Refusal:** the new V2 solves another task or the consumer is not found — a local cache result.
- **Prompt:** "P47: add only Current to the key and show whether the collision got resolved at an ordinary cache lookup".
- **GOOD/BAD:** "One file vector no longer mixes two positions" / "The targets were changed and the success attributed to the cache key".

## P48 — E44/E45: the weight and the curriculum without a change of targets

- **Basis:** [57](57-e44-e45-target-confound-and-future-controls.md), [37, 4](37-new-helper-findings-data-history-and-language.md).
- **Recipient:** CS/RT, the historical Probe, then its own recipient; R→L-neural.
- **A/B/input:** first materialize a fixed `(x,y)`; only the relative weight×10 or the order, never both. The same heldout and seed-to-example assignment. Negative — no change; edge — a rare domain with 2examples.
- **Pilot/metric:** 24fixed pairs, 8old+8target exam, 4updates; per-domain correct/8 ↑, the retention delta in percentage points; the price is the exposures and ms.
- **Refusal:** the targets differ — confounded; a singleton support must not be replaced by the general accuracy.
- **Prompt:** "P48: attach the equality of pair IDs/targets before comparing the weights or the curriculum".
- **GOOD/BAD:** "At fixed targets the weight helped a rare law at the price of the general accuracy" / "The historical FAIL proves the harm of exactly ×10".

## P49 — E48: an early saving of examples and the order of backward

- **Basis:** [54, the intermediate gain and the Probe gradient](54-e48-early-learning-and-probe-gradient-boundary.md).
- **Recipient:** CS/RT, ProbeNeuralNetwork; R/C→L-neural.
- **A/B/input:** warm versus cold at matched target exposures; the numerical backward of the current in-place/old-weight is a separate C before causal learning. Negative — an unrelated warm corpus; edge — the performance curves cross.
- **Pilot/metric:** budgets4/8/16 examples, 8sealed cases; quality versus examples, examples-to-threshold ↓; the price is the warm compute + RAM. C:2inputs,1step.
- **Refusal:** the final last point FAIL does not erase an early gain; a warmSrcNet that is not called is not a treatment.
- **Prompt:** "P49: show the learning curve and the used warm state; do not copy the derivative of the Probe into RP01 without a check".
- **GOOD/BAD:** "The needed level is reached with 8 instead of 16 examples" / "The last FAIL means the absence of any training".

## P50 — The graph heuristics of E49/E50 and robustness

- **Basis:** [37, 5](37-new-helper-findings-data-history-and-language.md).
- **Recipient:** FL, dependency/expansion controller; R/C/U, L only if there is an actual learner.
- **A/B/input:** one fixed Jaccard dependency rule off/on; robustness separately on meaning-preserving perturbations, not on arbitrarily changed tasks. Negative — independent goals; edge — common words without a dependency.
- **Pilot/metric:** 8graphs+8equivalent paraphrases; lawful dependency precision/recall ↑, equivalent-output agreement/8 ↑; the price is extra edges, critical missing edges, ms.
- **Refusal:** the heuristic is useful, but unchangeable — do not call it trained; a changed-law output must change sometimes.
- **Prompt:** "P50: compare one rule and separately the invariant/meaning-changing perturbations".
- **GOOD/BAD:** "The graph changed for a new meaning and stayed for a paraphrase" / "Any invariance means robust intelligence".

## P51 — The translation key: topic, language, case and operators

- **Basis:** [13, 1–2](13-domain-context-and-dpo-subunits.md), [19, ST-02](19-unit-state-identity-and-partial-learning.md), [43, 1–2](43-unicode-language-gates-and-proxy-fidelity.md), [53, 4–5](53-translation-composition-and-direction-consumers.md).
- **Recipient:** TR, exact/phrase/word/KNN owners; C→L-memory→U.
- **A/B/input:** one attribute of the key: TopicDomain, direction, case, Unicode normalization or operator. `x==y/x!=y`, `UserID/userId`, one source in two directions; negative — a harmless whitespace; edge — Ñ/NFD and a mixed identifier.
- **Pilot/metric:** 4contrasts+4same-meaning controls per attribute; correct output/12 ↑, key collisions/contrasts ↓; the price is the memory size, missed exact hits, µs/key.
- **Refusal:** the normalization is legal for this language; one common store does not automatically mix the final answers — trace the filters.
- **Prompt:** "P51: choose one meaning attribute and show the training/query keys and the branch of the final translation".
- **GOOD/BAD:** "The context removed a concrete ambiguity" / "Any coincidence of normalized keys is harmful".

## P52 — What is created from a right translation pair

- **Basis:** [16, P-04/05](16-translation-lesson-admission-and-meaning-loss.md), [44, 1–4](44-structured-lessons-roles-keys-and-word-alignment.md), [13, 3](13-domain-context-and-dpo-subunits.md).
- **Recipient:** TR, StructuredBatchBuilder→tokenizer/executor/verifier; C→L-memory→U.
- **A/B/input:** separately the role parser, RuleTags from rejected, trained/base tokenizer mismatch, first-word alignment, GrammaticalRole mapping. Example `I am ready`→«Я готов» ("I am ready"); negative — a wrong-side annotation; edge — the word order differs, PREP/identifier first.
- **Pilot/metric:** 6pairs×the created Unit rows; correct field mappings/rows ↑, wrong learned links/count ↓; 8ordinary queries; the price is manual corrections and bytes/lesson.
- **Refusal:** the chosen side is right, the derived word link is wrong — a quality pair does not save the converter; do not change the whole builder at once.
- **Prompt:** "P52: choose one conversion, show source pair→each field of the lesson→the Unit that read it".
- **GOOD/BAD:** "The first word pair is wrong at a right full phrase" / "Three Unit rows mean three mastered skills".

## P53 — An atomic batch, an unknown Unit and readiness after a no-op

- **Basis:** [11, 3](11-new-helper-source-reconciliation.md), [12, N23.02](12-translation-unit-case-identity-and-batch-atomicity.md), [36, 3](36-helper27-state-replay-and-quality-review.md).
- **Recipient:** TR, TrainStructuredBatchAsync; C; a useful lesson uptake is L-memory separately.
- **A/B/input:** a valid first row+an invalid second; prevalidation/late failure. Separately a all-heldout/unknown-Unit batch against an existing trained machine. Negative — a fully valid batch; edge — a repeated ID and no trainable rows.
- **Pilot/metric:** 4batch types, state hashes before/after; unexpected partial changes/failed batches ↓, actual applied/declared rows, readiness consistency; the price is the staging bytes and the validation ms.
- **Refusal:** a partial commit is an explicit contract — assess the documented semantics; a receipt success without calls is not learning.
- **Prompt:** "P53: show the Units changed before the exception and the readiness after the no-op; do not launch the neural trainer".
- **GOOD/BAD:** "The batch refused, but the first dictionary is changed" / "The exception automatically returned the whole state".

## P54 — The assembly of a phrase and lost positions

- **Basis:** [16, P-02/03](16-translation-lesson-admission-and-meaning-loss.md), [53, 1–3 and N33](53-translation-composition-and-direction-consumers.md).
- **Recipient:** TR, phrase/word composer→adapter; C→U.
- **A/B/input:** one sub-case: a greedy leftmost segmentation/global valid segmentation; a filtered ordinal/source ordinal; preserve an unknown required token. `close user session`, punctuated tokens and `delete -> archive`; negative — the exact-source path; edge — multi-word overlapping mappings.
- **Pilot/metric:** 8sentences, complete required meaning/8 ↑, omitted critical tokens/count ↓; the price is the composition ms and the candidate count.
- **Refusal:** an exact map hides the composer — a trace and a non-exact query are needed; a permutation of lessons does not change the leftmost algorithm by itself.
- **Prompt:** "P54: output the original/filtered positions, the chosen spans and the final text for one composer factor".
- **GOOD/BAD:** "After punctuation a wrong source token was taken" / "A full exact translation proves the correctness of the phrase composer".

## P55 — Negation, person and a narrow protective SourceLaw

- **Basis:** [37, 7](37-new-helper-findings-data-history-and-language.md), [53, 2](53-translation-composition-and-direction-consumers.md), [72, 1](72-negation-confidence-and-e46-feedback-consumers.md).
- **Recipient:** EN→RU above all, other directions separately; source tokenizer/wordmap/KNN→Flow; C→L-memory→U.
- **A/B/input:** retain the semantic negation against the current normalization at the same state. `can/can't`, `delete/never delete`, `I/you`; negative — `the box is not empty` for a known SourceLaw; edge — an unknown contraction/a double negation.
- **Pilot/metric:** 6polarity/role contrasts+4noncritical controls; meaning correct/16 ↑, polarity violations/12 ↓; the price is a false abstain and ms.
- **Refusal:** a fix of the language changes the gold; an imperative cannot be assessed as a statement about a completed action.
- **Prompt:** "P55: trace the skipped token to the ordinary Flow and check the narrow-law positive control".
- **GOOD/BAD:** "Never got lost outside the protected copular template" / "One protection of not covers any negation".

## P56 — The verifier, the context of rules and the confidence 0.99

- **Basis:** [13, 4–5](13-domain-context-and-dpo-subunits.md), [23, 3](23-language-context-and-learned-rule-scope.md), [36, 4](36-helper27-state-replay-and-quality-review.md), [72, 1–2/4](72-negation-confidence-and-e46-feedback-consumers.md).
- **Recipient:** TR, QualityVerifier→adapter→Flow; C→L-memory→U.
- **A/B/input:** separately context-scoped rules, conflicting accumulated requirements, the empty-verifier confidence uplift, Pass/threshold acceptance. A good/bad candidate of one phrase; negative — a verifier without rules; edge — one requirement of another domain.
- **Pilot/metric:** 4sources×2candidates; false accept/reject/8 ↓, confidence calibration bins with actual counts; the price is abstain/8, ms/check. The E46 five-vector classifier is a separate recipient, not the same scalar.
- **Refusal:** a current caller of E46 is not found — do not pass it off as a removed translation gate.
- **Prompt:** "P56: choose one acceptance rule, keep the raw candidate, Pass/Issues and the final confidence separately".
- **GOOD/BAD:** "Empty issues raised the score without a proof of the meaning" / "0.99 means 99% of semantic correctness".

## P57 — The translation metric and the real quality

- **Basis:** [22](22-tatoeba-primary-review-and-domain-scope.md), [43, 3–4](43-unicode-language-gates-and-proxy-fidelity.md), [58, 1–2](58-unit-metrics-and-generation-consumer-boundaries.md), [36, 4–5](36-helper27-state-replay-and-quality-review.md).
- **Recipient:** TR, Tatoeba/ProductHeldOut/Unit scoring separately; R→C, without training for the comparison of the scoring.
- **A/B/input:** the same saved outputs, the metric versus a frozen semantic rubric. Separately the macro Unit-average/micro-row average, the old stored AccuracyBefore/current-panel baseline, coverage/quality. `Hello` against `Hello 🙂`, a wrong number, negation, script+identifier; edge — noheldout.
- **Pilot/metric:** 12saved output pairs; metric false accept/reject/12 ↓, a confusion table, per-unit denominators; the price is the grading minutes. The native UTF-16 ChrF1 separately from the Python Unicode proxy.
- **Refusal:** the panel changes — this is a new evaluation, not a model improvement.
- **Prompt:** "P57: rejudge the same texts and show each incompatibility of the proxy with the subject law".
- **GOOD/BAD:** "Coverage100% at 2/12 meaning answers" / "AccuracyAfter grew — the translation improved without the same panel".

## P58 — Whether feedback became a lesson or only a status

- **Basis:** [75, 1–4](75-translation-feedback-learning-consumer.md), [16, P-06](16-translation-lesson-admission-and-meaning-loss.md), [11](11-new-helper-source-reconciliation.md).
- **Recipient:** TR, the Tatoeba loop/structured learning bridge, the actual launcher separately; C→L-memory→U.
- **A/B/input:** one factor: keep the actual erroneous answer as the material of a corrective lesson versus a corpus-built rejected side; or promotion before/after successful application as accounting. Negative — a stop before Train; edge — the old flat +0.01 without Units.
- **Pilot/metric:** 4scored errors+4controls, 8exam; applied lessons/promoted ↑, corrected laws/4 ↑; the price is teacher/judge calls, examples and seconds.
- **Refusal:** the launcher is absent — the current source pathway only; a corpus enrichment is useful, but not DPO on one's own error.
- **Prompt:** "P58: trace ActualText→pair→Unit call→state→answer; show where the feedback disappears".
- **GOOD/BAD:** "Promoted4, actually applied 3" / "The promotion flag proves the training of all 4".

## P59 — A new lesson after the restore is visible in an ordinary translation

- **Basis:** [78, the new lesson and the limits of the probe](78-translation-restored-memory-positive-receipt.md).
- **Recipient:** TR, the restored TranslationMachine and the actual adapter; R→L-memory→U.
- **A/B/input:** one initial checkpoint; add the new safe-002 lesson versus no add. Queries to the new lesson, exact and non-exact, the opposite action/object; negative — an old known query; edge — a right direction label.
- **Pilot/metric:** 1new lesson, 2new+2contrast+4old queries; new correct/4 ↑, old correct/4, the source selected ID; the price is training seconds/lesson and persisted bytes.
- **Refusal:** the answer is chosen from the old memory or the source is labelled with a wrong language — a new translation skill is not proven.
- **Prompt:** "P59: keep the historical positive replay, then check exactly the new lesson after the second cold opening".
- **GOOD/BAD:** "The old 4 are kept, the new nonexact became right" / "A check of an old query proves that the new one is learned".

## P60 — A Full/prefix alias eats the top-k

- **Basis:** [60, the conditions and the small discrimination](60-knn-signature-alias-and-candidate-budget.md).
- **Recipient:** TR, TranslationKnnStore→Executor; C→L-memory→U.
- **A/B/input:** a duplicate insertion of an identical full/prefix key versus dedup, the same 4lessons/k/order. Negative — different keys; edge — a repetition of one concept 3 times, count the occurrences, not Distinct.
- **Pilot/metric:** 4lessons, 6queries; unique lessons/top-k ↑, correct answer/6 ↑; the price is the dedup ms/bytes, coverage.
- **Refusal:** labels/key aliases do not arise with the real tokenizer — a synthetic contract only.
- **Prompt:** "P60: output the real full/prefix keys and the unique lesson IDs before the downstream filter".
- **GOOD/BAD:** "One lesson took 2 of 5 places" / "Two different concepts always mean an alias".

## P61 — An UNKNOWN tail and true/false are not part of the key

- **Basis:** N37 unknown-tail/BOOL, [84](84-check-source-coverage.md); a plan-source read, not a new primary verification.
- **Recipient:** TR technical text, TranslationSemanticTokenizer→KNN; C→L-memory→U.
- **A/B/input:** only the boolean/required-tail-sensitive key versus the current one. `null customerId42 true/false`; the unknown «without consent». Negative — a harmless addition; edge — an actual training signature with PAIR/RuleTags and the exact-map shortcut.
- **Pilot/metric:** 4contrasts+4controls; collision/contrasts ↓, wrong-law acceptance/8 ↓, correct/8 ↑; the price is extra key bytes, abstain.
- **Refusal:** the actual keys are not equal or the user path does not reach KNN — the mechanism is not reached in this setup.
- **Prompt:** "P61: first the native Tokenize of both sides and the training/query keys; only then one memory intervention".
- **GOOD/BAD:** "The real keys of opposite boolean laws coincided" / "Missing TRUE_LITERAL/FALSE_LITERAL were invented in the proxy".

## P62 — An additional tag weakens the source guard

- **Basis:** N37 signature monotonicity, [84](84-check-source-coverage.md).
- **Recipient:** TR, FindNearestCascade; S→C→U.
- **A/B/input:** the current tag-dependent threshold against a fixed source guard at the same keys/corpus; a mechanical probe: a POS-only key, then the same+rule tag. `blue widget/green vehicle`; negative — a tag only on the query; edge — actual RU tags with UNKNOWN concepts.
- **Pilot/metric:** 4negative+4valid queries; accepted wrong/8 ↓, accepted valid/valid; the price is abstain and µs/guard.
- **Refusal:** the native tokenizer does not create an equal keys/route, so it is not reached — a synthetic predicate only.
- **Prompt:** "P62: prove threshold0.35→0 on real inputs and separately check the usefulness of a constant guard".
- **GOOD/BAD:** "Adding a tag changed the gate at the same source texts" / "A longer signature is always more informative".

## P63 — One-sided containment and another's caveats

- **Basis:** N37 containment, [53](53-translation-composition-and-direction-consumers.md).
- **Recipient:** TR, SourceSimilarity→Executor; S→C→U.
- **A/B/input:** containment versus symmetric matching with a frozen dev threshold, the other candidate laws the same. `delete records` and `delete records after backup is verified by administrator`; negative — a harmless paraphrase; edge — the reverse query/source.
- **Pilot/metric:** 6condition-changing+6equivalent pairs; false acceptance/6 ↓, correct coverage/6 ↑; the price is abstain and ms/query.
- **Refusal:** a smaller Jaccard by itself is not a semantic improvement; when both scores are above the threshold, the gate does not change.
- **Prompt:** "P63: record the actual token sets, both directed assessments and the mandatory conditions of the gold".
- **GOOD/BAD:** "Another's caveat stopped replacing the query at the price of 2 refusals" / "Symmetry automatically gives the right meaning".

## P64 — The cascade stops before the check of the admissibility of the target

- **Basis:** N37 postfilter cascade, [84](84-check-source-coverage.md).
- **Recipient:** TR, full/prefix/structure cascade→TrySelectKnnCandidate; C→U.
- **A/B/input:** the current stop-on-nonempty versus continue-only-if-all-targets-invalid, all filters unchanged. Full has2wrong-language targets, prefix has1valid; negative — full has1valid; edge — all tiers invalid.
- **Pilot/metric:** 6frozen bucket states; valid final answers/6 ↑, forbidden accept/count; the price is tiers visited/query and ms.
- **Refusal:** SourceLaw/verifier cannot be bypassed; a transition for the sake of a low score of a suitable candidate is another hypothesis.
- **Prompt:** "P64: show the rejected candidates and the reason, then whether the next tier was visited".
- **GOOD/BAD:** "The fallback after 2 inadmissible ones gave an admissible answer" / "We take the first lower tier regardless of the law".

## P65 — The RU→EN history throws away a new meaning as a duplicate

- **Basis:** N37 RUEN history, H37-A; [16, P-01](16-translation-lesson-admission-and-meaning-loss.md).
- **Recipient:** the RU→EN Batch029/structured builder; S→C→L-memory→U.
- **A/B/input:** lexical novelty/current versus a semantic-delta-safe admission at the same history; «файл доступен/не доступен» ("the file is available/not available"), the order of the check/publication, three/four. Negative — a punctuation duplicate; edge — Jaccard exactly 0.70.
- **Pilot/metric:** 3meaning contrasts+3duplicates+2new-topic; accepted useful/3 ↑, accepted duplicates/3 ↓; then 4heldout laws and corrected/4; the price is training rows, judge minutes.
- **Refusal:** more accepted rows without a user gain is an admission effect only; do not remove the leakage protection.
- **Prompt:** "P65: fix the history, show the rejected lesson IDs and check only the admission of a meaning correction".
- **GOOD/BAD:** "The negation reached the Unit and the new answer" / "All similar rows are allowed as new lessons".

## P66 — The exam must see a minimal meaning contrast

- **Basis:** N37 RUEN H37-B; different train `>=.70` and heldout `>.70` boundaries, [84](84-check-source-coverage.md).
- **Recipient:** TR, Batch029 validation/evaluator; R/C, without training for the diagnostics of the panel.
- **A/B/input:** the lexical-overlap exclusion against a source-family-independent exam protocol, outputs/state identical. An opposite polarity with common words; negative — an exact train duplicate; edge — score0.70.
- **Pilot/metric:** 8exam candidates; eligible independent contrasts/8 ↑, true leakage accepted/count ↓; the price is gold/source audit minutes. Scores of different panels are not a model delta.
- **Refusal:** the source independence is not proven — do not release the row from the sealed role.
- **Prompt:** "P66: separate the meaning contrast from provenance leakage, do not remove the guard for the sake of a nice score".
- **GOOD/BAD:** "The contrast is independent by source, kept in a separate diagnostics" / "A familiar train answer was renamed into heldout".

## P67 — Supplemental and a fix: the last author of a record

- **Basis:** N37 RUEN H37-C; [45, 4](45-memory-reachability-and-context-consumption.md) is a separate analogue of the PairId first-writer in WK.
- **Recipient:** TR exact source memory; the WK PairId store is checked separately; C→L-memory→U.
- **A/B/input:** the same lesson set, only the order of the valid correction/obsolete row; an alternative conflict rule by a separate experiment. Negative — an identical content duplicate; edge — corpus versus supplemental versus within-batch.
- **Pilot/metric:** 3conflicting keys×2orders, 6queries; current correct/6 ↑, obsolete output/6 ↓; the price is the version metadata bytes and manual conflict decisions.
- **Refusal:** the last writer correctly applied a repair — not a bug; do not carry the first-writer of another store over automatically.
- **Prompt:** "P67: list all producer paths and the chosen lesson version; compare only the order".
- **GOOD/BAD:** "A late right correction became visible" / "Any overwrite means a loss of knowledge".

## P68 — Pretraining: overlap, EOD, the tail and old shards

- **Basis:** [69, the table/consumer/shards](69-pretraining-data-boundaries-and-consumer-scope.md).
- **Recipient:** PT, the real production DataLoader/Trainer; C→L-neural→U for the created base.
- **A/B/input:** one factor: stride; the EOD code; tail inclusion; or an immutable shard manifest instead of enumerate-directory. Negative — a corpus shorter than the window; edge — the second build has fewer shards.
- **Pilot/metric:** 3tiny documents, lengths around the block boundary; repeated targets/targets, cross-document transitions/count; then 16updates,8fixed exam. The price is unique tokens/update, seconds/epoch, disk bytes. Equal updates and equal unique token exposures are two analyses.
- **Refusal:** the RP01 direct DPO does not call this loader — another recipient; a low loss on the overlap is not generalization.
- **Prompt:** "P68: show the exact sample stream before training and change one data parameter".
- **GOOD/BAD:** "Stride saved compute at an equal quality" / "Repeated windows count as independent examples".

## P69 — GraphRAG: the embedding text, seeds and the really passed context

- **Basis:** [45, 2](45-memory-reachability-and-context-consumption.md), [71](71-graphrag-prefix-fallback-and-seed-boundaries.md).
- **Recipient:** GR/WK at a real caller; Indexer/HybridRetriever/PageRank separately from WikiContextRetriever; C→U.
- **A/B/input:** separately RawText versus a content-preserving embedding input; valid-seed filtering; context truncation. 4nodes, same prefix64 but a different tail; negative — no/absent seeds; edge — a valid seed plus zero-rank fillers, an empty RawText→Signature.
- **Pilot/metric:** 8queries; relevant retrieved@k, relevant chars delivered/available ↑, unsupported evidence/answers ↓; the price is context tokens, ms and RAM.
- **Refusal:** there is no actual ContextText consumer — a component claim; Results is not equal to the delivered context.
- **Prompt:** "P69: trace source fields→embedding→ranked nodes→actual context bytes→answer".
- **GOOD/BAD:** "The result is found, but its text is not passed" / "A non-empty PageRank at empty seeds proves relevance".

## P70 — WikiTrace: the original trace and the template of the error type

- **Basis:** [76, 1–4](76-wiki-trace-donor-input-loss-and-checkpoint-identity.md), [28/39](39-code-trace-remediation-lineage.md).
- **Recipient:** WK, converter→neural trainer separately from the deterministic aggregator/builder; R/C→L-neural→U.
- **A/B/input:** exact trace/chosen/rejected versus an error-type template at one task panel and tokenizer. 4traces of one error class with different owners/order; negative — a shuffled owner; edge —40/50 exact train overlap in the archive, a metadata manifest is not a binary identity.
- **Pilot/metric:** 8train,8source-disjoint exam,4updates; trace-conditioned correct/8 ↑, distinguishing material fingerprints/count; the price is input tokens, compute.
- **Refusal:** the downstream gets only the fixed aggregator — the neural contribution is not established; archive scores cannot be recomputed as new generations.
- **Prompt:** "P70: show the fields that disappeared before the trainer and name the supplier of the subject result separately from the checkpoint".
- **GOOD/BAD:** "The template lost the owner distinction" / "ManifestLoRA means that this binary contains LoRA".

## P71 — E17: perplexity on different alphabets

- **Basis:** N37 E17 H37-B1/B2/B3, [84](84-check-source-coverage.md).
- **Recipient:** CS, Level2/Level3 representation→typed predictor; R/S→C→L-memory.
- **A/B/input:** the same file-disjoint source tasks, only the representation; a fixed lawful next-kind evaluator. Negative — all symbols CONST; edge — Level3 falls back toLevel2, parser finds0predicates.
- **Pilot/metric:** 8train files,8exam tasks; correct typed next/8 ↑, parser coverage/count; the price is the token count, vector bytes, query ms. PPL is reported inside its own event space and is not subtracted as a semantic gain.
- **Refusal:** low PPL+zero discrimination refutes the sufficiency of the metric, not the usefulness of all predicates.
- **Prompt:** "P71: fix the common meaning exam and log the representation/fallback of each example".
- **GOOD/BAD:** "Level3 is better on next-kind at the same panel" / "190→5PPL proves 97% better programming".

## P72 — E28: project conditioning without test leakage and false edges

- **Basis:** N37 E28, [84](84-check-source-coverage.md); a fresh primary verification is not claimed.
- **Recipient:** CS, project-adaptor kNN; R/C→L-memory.
- **A/B/input:** a train-only global against a train-only project gate; the global fallback is a separate factor. Fake cross-file edges are a separate extraction contrast. Negative — the leaked allFiles arm is only diagnostic; edge — an unseen project.
- **Pilot/metric:** 3projects×4files, 8sealed source-group cases; lawful next/8 ↑, cross-project contamination/queries ↓; the price is abstain, ms, per-project bytes.
- **Refusal:** a comparison of the leaked arm with clean is not a causal project benefit; SQL/TS require their own extractors, not a Roslyn transfer.
- **Prompt:** "P72: prove the train-only membership and the within-file pair identity, then change one domain gate".
- **GOOD/BAD:** "The project gate helped without access to the exam" / "The generic baseline already saw test, therefore project learning is bad".

## P73 — E31: the domain in the predictor or only in the order

- **Basis:** N37 E31 H37-C1/C2; [84](84-check-source-coverage.md).
- **Recipient:** CS/RT, Probe/typed memory, own consumer; S→C→L-neural/L-memory.
- **A/B/input:** f(x) against f(x,domain) on identical ordered `(x,y)`; the group-order effect separately. One x has different lawful y in two domains; negative — a shuffled train domain; edge — an unseen domain and a wrong basename label.
- **Pilot/metric:** 16pairs,8conflicted+4shared exam; macro correct/12 ↑, false route/count; the price is bytes/domain, examples, time.
- **Refusal:** a typed codec is absent — there is no lawful cross-domain comparison; do not include the role together with the domain without a separate ablation.
- **Prompt:** "P73: show the domain really in the learner input and the separate outcomes of the conflicting/shared cases".
- **GOOD/BAD:** "Domain-only conditioning distinguishes 2 laws" / "Sorting by domain proved the uselessness of a conditional memory".

## P74 — E42: the kept features and the available laws

- **Basis:** N37 E42 H37-D1/D2, [84](84-check-source-coverage.md).
- **Recipient:** MM/GR/FL, only an owner whose memory the policy really evicts; S/C→L-memory→U.
- **A/B/input:** FIFO/current against value-based at the same capacity10/order/lessons; a law-aware policy separately. Negative — the targets replaced with wrong ones at unchanged marker sets; edge — a rare corrected law and an obsolete version.
- **Pilot/metric:** 20lessons,8old+4new exam; correct retained law/12 ↑, rare-law recall; the price is bytes, eviction/query ms, domain coverage. The predicate coverage is secondary.
- **Refusal:** the owner is not linked with eviction — the loss of the RP01 checkpoint cannot be attributed to it; coverage1 is not restored answers.
- **Prompt:** "P74: show which lesson bindings were kept and the answers after a cold restore, not only the set of types".
- **GOOD/BAD:** "Marker coverage 1 at 3 lost right laws" / "All 12 types are kept — all knowledge is intact".

## P75 — A Float32 residual chooses a forbidden token

- **Basis:** N37 sampler mask escape, [84](84-check-source-coverage.md).
- **Recipient:** stochastic CD/TR, the actual Sampler; S→C→U, not training.
- **A/B/input:** native62logits:61 equal 0,last−100,topK61,r=.99999999; the current fallback versus the last positive-support token. Negative — r=.25 and greedy; edge — the last allowed/last EOS.
- **Pilot/metric:** 4controlled draws×3support configs; support violations/draws ↓, prematureEOS/count; the price is the sampler µs. The real frequency is determined by a separate representative sampling panel, not by this forced r.
- **Refusal:** the production greedy — inapplicable; the JS Float32 proxy is not the native Softmax.
- **Prompt:** "P75: fix the probability mass/support/draw/selectedID and check the actual native branch, without Student training".
- **GOOD/BAD:** "The forced residual violated the support; the frequency is unknown" / "A rare stochastic edge explained the greedy RP01".

## P76 — UTF-8: the tail and corruptions inside an answer

- **Basis:** [62](62-utf8-tail-hypothesis-and-retained-student-answers.md).
- **Recipient:** CD/TR, BPE bytes→Decode→consumer; R/C→U.
- **A/B/input:** the exact same generated bytes, the current cutoff against a complete-scalar cutoff; zero new model calls in C. Negative — a valid complete Cyrillic/emoji; edge — an invalid interior sequence and a literal U+FFFD.
- **Pilot/metric:** 8byte sequences +14saved texts R; replacement chars/interior/tail count ↓, preserved required characters/count; the price is bytes/tokens retained and latency.
- **Refusal:** the saved receipt does not contain the token IDs/bytes — the exact cause of U+FFFD cannot be restored; a tail repair does not cure an interior corruption.
- **Prompt:** "P76: first separate tail/interior and the literal replacement from the decode error; not a generator gain from the cleanup".
- **GOOD/BAD:** "The end became valid, the meaning did not improve" / "All 14 corruptions are explained by the last byte".

## P77 — A rare class and the denominator of the assessment

- **Basis:** [73, 1–3](73-rare-class-evidence-and-structural-feature-scope.md), [18](18-feedback-routing-and-historical-split.md).
- **Recipient:** any classifier, each domain separately; R→C, L only a separate lesson contrast.
- **A/B/input:** the same frozen state, the original panel against an independent panel with rare-law support; a score delta cannot be called training. Negative — a singleton train-only class; edge — secVal≤1 and a substituted general metric.
- **Pilot/metric:**2independent exam cases/rare class plus 4common; per-class numerator/denominator, macro recall, unknown support; the price is the gold acquisition minutes.
- **Refusal:** independent rare examples are absent — `INSUFFICIENT_SUPPORT`, not a zero failure and not 100%.
- **Prompt:** "P77: show the support perclass/sourcefamily and distinguish a missing metric from the real quality".
- **GOOD/BAD:** "LOW is present, all 3 classes are in the positive E40 panel" / "A risk of another split zeroes all positive archives".

## P78 — A loss plateau and the actually obtained budget of training

- **Basis:** [70, 3/66](70-embedding-pool-and-dpo-stop-consumers.md), [74, micro corrections](74-helper-master-reconciliation-and-research-priorities.md).
- **Recipient:** the generated capability DPO, not the direct RP01 batch loop; C→L-neural→U.
- **A/B/input:** window1→5 only in the existing metadata at fixedmax5/threshold. Same policy/reference/data. Negative — the loss is flat but known correct; edge — the loss drops without a new law, and a delayed gain.
- **Pilot/metric:** a maximum of 5updates/arm,8same exam; actual updates, the stop reason, correct/8, seconds/examples-to-quality; the price is the additional compute. Do not require +2/12.
- **Refusal:** the caller does not use the monitor — inapplicable; more updates by themselves are not a success.
- **Prompt:** "P78: change only the stop window, keep the decision at each step and compare quality/cost".
- **GOOD/BAD:** "The same quality for 3 instead of 5 updates" / "A small loss delta proves an achieved skill".

## P79 — The E05 grammar saw the check sources

- **Basis:** [50, E05 and the correction of the protocol](50-historical-e05-e20-e21-source-lineage.md).
- **Recipient:** CS, GrammarMaskFilter+a fixed predictor; R/C→L-memory.
- **A/B/input:** a grammar built train-only against train+exam, the predictor unchanged; the leaked arm is diagnostic. Negative — a grammar-permitted but semantically wrong transition; edge — an unseen valid ASTpair.
- **Pilot/metric:**4train/4sealedfiles,16next-kindcases; correct/16, allowed-valid/valid, false-block/count; the price is tablebytes/lookupµs.
- **Refusal:** the current predictor differs from the old trigram — not archive parity; grammar legality is not program correctness.
- **Prompt:** "P79: freeze the predictor and the protocol of grammar membership; count leakage separately".
- **GOOD/BAD:** "The test grammar raised the score, a valid baseline is train only" / "A new predictor+old grammar is one factor".

## P80 — E20: the preservation of markers with the right denominator

- **Basis:** [50, E20](50-historical-e05-e20-e21-source-lineage.md).
- **Recipient:** the RT/CS stack detection/normalizer; R→C.
- **A/B/input:** one normalizer current/on-off on the same inputs; compare preserved markers/actually present, separately the possible 6-slot coverage. Negative — the marker was absent; edge — case/punctuation/alias.
- **Pilot/metric:**8inputs, each with known 1–3markers; retained present/present↑, spurious markers/predicted↓; the price is the extraction µs and routing errors.
- **Refusal:** denominator6×rows measures coverage, not loss; this score does not show a 72% loss.
- **Prompt:** "P80: write out the markers before/after and both denominators, then check the actual route".
- **GOOD/BAD:** "10 of 10 present markers are kept" / "27.78% coverage means that 72% of the existing features were lost".

## The new intake 38/39

Cards P81 and further are in [87 — new checks](87-new-checks-38-39.md). They supplement, and do not renumber, P01–P80. A fresh plan analysis of a helper text is not a repeated check of the product source it names or an execution of its proxy.
