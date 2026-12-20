> **The current methodology of small experiments: [01](2026-10-19-small-learning-probes/01-method-and-report.md).** Below the former reference of metrics is kept. For a new experiment the four states A0/A1/B0/B1, fixed lessons/exam and one intervention matter; the start is usually 2 lessons and 4 tasks. Any measured useful shift with the trade-offs shown is admissible; there is no mandatory quality threshold or full set of launches. The historical large budgets give way to [the active map](2026-10-19-small-learning-probes/06-findings-map.md).

**Mandatory clarification of 21.10: [absence of progress and validity of training](30-failure-recovery-and-learning-validity.md).** The executor finds the available launch/wait/status and reads their schema; a live operation is awaited by a bounded wait of the same handle. Two quick empty snapshots require switching to wait; a normal wait continues while silent/running. With a faulty wait: an independent diagnostics, without relaunch and without the question “whether to continue”. The absence of a log does not prove the absence of a run. 0→0, the absence of training or an incomplete A/B do not close the learning goal: a repair of the setup is needed, and not only a report about the invalidity. Count the actual updates, the execution status and the learning result separately; a late write error does not zero the training. Luba's direct STOP/NEXT are immediate. These rules are mandatory for every card and every prompt and replace contradicting instructions below. [Exact tools/skills and the waiting](31-tool-discovery-and-wait.md).

> **Current rule 20.10.2026:** there is no general blocking of cards and no repeated personal admission of each ID/SHA. The executor executes only the assigned row of the single index and its full recipe. The host, the inputs, source-copy and the commands are assigned by the author of the card in advance; an unfilled recipe has NEEDS_INPUT_FOR_RECIPE, the executor does not look for another experiment and does not design the missing one. [The rule of readiness and execution](00-execution-policy-2026-10-20.md). The old requirements to wait for the approval of an exact version below are cancelled.

**The rule of success of each task (Luba, 19.10.2026):** any actually measured useful improvement is a success in this indicator and subject topic: speed of training/answer, CPU, RAM/VRAM, effort, number of lessons/updates, size of the state, layers of the model, Unit/Flow, accuracy and other useful quantities. A growth of accuracy is not mandatory. The other changes and deteriorations are shown next to it; a success in RAM and a deterioration of accuracy are possible at the same time. A local measured effect is recognized as a local success with limits, without a mandatory series of repeated launches. A comparison needs identical work and a comparable measurer. A correction of a measurer is a success of reliability; a change of a label/units does not equal a physical speed-up. This is not an admission to publication and not a claim about another unmeasured capability. The passport keeps the conditions of the experiment; the permission for an already assigned program acts without a repeated personal approval of each version. Concrete missing inputs are stated separately.

**Participation in training is a mandatory boundary of a task:** each new experimental program contains an assigned real training of the weights or the memory of a Unit and the ordinary reading of the result. The start, the lessons and the exam are comparable, except for the chosen factor. Loading, preparing pairs, restoring and outputting the answer can be the section under study; they need the source file/method and the dependency chain. A reader after a common Train may have zero additional updates, but the whole new program may not. A trained checkpoint is the start of the assigned continuation. Already executed stages of the same attempt are not repeated for the sake of the counter. Keep the historical training-less result and separate it from the new training repeat. The full coverage: [37](37-full-catalogue-learning-coverage.md); arbitrary lessons for the sake of a tick are forbidden.

# How to compare the result before and after

Terms: [the current dictionary of human communication](../../../skills/human-communication-GLOSSARY.md). A domain is the subject topic of the training of a unit; directions, tasks, recipients and mechanisms are described separately.

18 October 2026. A methodology of future measurements; there are no measurements in this task.

Each row of an experiment states the card, the independent subcase, the training topic (domain), the profile of the task/language/direction, the recipient of the change, the mechanism, a snapshot of the initial state, one intervention and the kind of evidence. The control and the intervention start from separate copies of one permitted state. The common tokenizer, pairs, gold, order, reference, optimizer moments and budget are fixed before the comparison, except for the single chosen factor. No experiment now creates these copies or launches them.

## Four mandatory groups of observations

| Group | Record before/after and units | How to interpret |
|---|---|---|
| Training speed | seconds/really executed update; useful unmasked tokens/s; the full time to a subject quality set in advance; the number of accepted examples and updates | Divide by the really executed work. Loading, preparation, forward, backward, saving and the full cost are shown separately. For an experiment without training: "updates 0, training speed not applicable", plus the time of the component operation. |
| Accuracy | correct subject items/applicable items; full solutions/all cases; critical errors/all cases; gains and losses by case ID | Preference, loss, confidence, recall and the accuracy of the final answer are different numbers. For memory, exact recall, a new composition and a new source family separately. |
| Memory | peak and steady RAM/MiB of the whole group of processes related to the experiment; VRAM/MiB per device; bytes checkpoint/index; total/trainable parameters | One process does not replace the whole group. If there is no GPU, VRAM = not applicable with a reason. Someone else's proxy does not measure native RAM/VRAM. |
| Layers and levels | model: total layers, trainable layers, the counting rule and the names; Unit/Flow: the number of nesting levels, the number of instances of each level and the actually traversed depth | Count the architectural and the really traversed depth separately. Do not equate an adapter with a new Transformer layer without a counting rule. For an unchanged architecture write "before = after"; for a non-neural path the model layers are not applicable. |

Relative change of time/memory: `(after − before) / before × 100%`, if `before > 0`. For accuracy in fractions, percentage points are shown: `100 × (after − before)`; a relative percentage can be added separately. With a zero denominator: "undefined", the original numbers are kept. The comparison is done both A/B on the final exam and against its own state before training: this separates the treatment from the general effect of training.

Before the experiment, describe which structural change counts as useful: for example, the same checked function with a smaller depth and a smaller price. If a level is added for the sake of quality, this is a possible useful trade, not an automatic failure. If the structure does not change, its count is recorded anyway.

## Other positive results

For each mechanism add natural additional observations: old-skill retention, the share of restored lessons, the repeatability of the choice, a correct refusal before the mutation, source traceability, sample efficiency, the number of outer calls, energy when a measurer is present, disk bytes, minutes of manual preparation. This list is open. An unexpected useful effect is kept as a research observation; it must not be presented as a main metric chosen in advance.

Any really observed improvement is a positive result on its own axis in its own domain. There is no universal threshold "+2 of 12", no mandatory number of wins and no requirement to improve all axes. The effect size, the spread, the size of the panel and the limitations are shown anyway. A pilot signal does not become a universal law; the absence of a noticeable signal does not prove the absence of an effect.

Damage of the material, a leak of gold, a measurement of different work or skipped erroneous cases make a causal conclusion invalid. A broken training that stopped quickly does not count as a speed-up of acquiring the same capability.

## Numerical checks of the derivative

First the dtype, the scale of the parameter, the loss formula and the admissible engineering range are fixed, then the finite difference. For float32 the design initial sweep is `h = max(1, abs(theta)) × {1e−2, 3e−3, 1e−3}`; for float64, `{1e−4, 3e−5, 1e−5}`. This is a diagnostic grid chosen in advance, not a promise of universal precision. Print the central difference, the analytical derivative, the absolute error and the relative error `abs(a−n)/max(abs(a),abs(n),tiny)`. `tiny` is fixed before the experiment by dtype. Near-zero is also compared by the absolute error. If the grid does not give a stable value, the conclusion is "the numerical estimate is unstable", not the selection of a convenient epsilon after the fact. Check the sign and reachability separately; the match of several coordinates does not prove the correctness of the whole network.

## Report for one check profile

```text
Experiment and subcase:
Training topic (domain):
Check profile / task / language / direction:
Actual recipient of the change and consumer:
Mechanism:
What was expected to change and why:
What is unchanged; the exactly one thing that is changed:
Data: TRAIN / DEV / TEST, split primitive, source-family IDs, provenance of the gold:
Recipient: neural parameters / trainable memory / component only:
Initial state: hashes of the parameters, tokenizer, optimizer, index and corpus:
Before and after A; before and after B:
  training speed (or not applicable), operation time and full cost;
  subject accuracy, critical errors, concrete gains/losses;
  RAM / VRAM / index / checkpoint / total and trainable parameters;
  model layers total and trainable, Unit/Flow levels and the actual depth;
  additional useful effects and price.
Really executed stage and the files of raw evidence:
What improved on which axis; what got worse; what did not change:
Uncertainty, unavailable dependencies and unchecked claims:
```

A blind judge gets the original task, the system's own answer and a subject rubric defined in advance, without the name of the arm. The judge does not get chosen as the system's answer. For semantic text, equivalent wordings listed in advance are admissible. The automatic evaluation and the human analysis are kept separately when they disagree.

**A good fictional example, not a result:** "EN→RU: the polarity is kept in 7/8 instead of 6/8 cases; one new right answer, no old losses. Time/update 0.8→0.9 s; peak RAM 220→228 MiB; model 4/2→4/2 total/trainable layers, Unit/Flow depth 2→2. The polarity improved, the price is time and memory. The panel is small; native receipts are absent so far". The numbers are illustrative.

**Another good fictional example:** "As many right answers as before; after a repeated opening 8/8 corrections are available instead of 6/8. The reliability of restoration improved; neural training was not applied". This is a positive result even without a gain in the first four groups.

**A bad example:** "The proxy is faster, so the C# trainer is sped up". The JS time reflects different work. **A bad example:** "There are fewer layers, so it is better", if needed functions are lost. **A bad example:** "There is Markdown and SHA, therefore the experiment is passed".

## The full common prompt for the future executor

> Find the real launch/wait/status and read their schemas/references of contract 31. One launch, then a bounded wait of the same handle until exit/deadline; continue a normal wait at silent/running. Replace two fast empty statuses with waiting, a faulty wait with an independent reading of H/R/claim/exit and its own PID. Do not repeat the entry and do not ask "whether to continue". Check the real training/learned state, the suitability of before and the completeness of A/B. At 0→0, absence of training or an incomplete comparison, learning objective=OPEN: keep the raw, correct the setup in the permitted phase, do not close the task with a report. Full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Direct STOP/NEXT are immediate.

"Work within the direct permission of the user for an experiment or a limited program of experiments. An already given permission for several stages is kept; a repeated consent because of a change of stage or of executor is not required. Read the chosen card, subcase and check profile in full. Do not create a missing product consumer and do not extend the permission automatically. Record the initial state, independent arms and an unchangeable exam; change one causal factor. Keep the raw inputs, outputs, measurer parameters, errors and the full accounting of the work. Fill in the four mandatory groups of observations, separately the model layers and levels Unit/Flow, plus all useful effects found. For inapplicable quantities explain the reason. Compare the ordinary consumer's own answers, if this stage is part of the permitted program and available. Keep a positive effect on one axis together with the price on the others. State what is proven by a formula, a component, memory, a neural update and the user path; do not substitute one for another".

## Three kinds of check

1. **Simulation of a mechanism:** a formula or a model of an algorithm. It shows only properties of this model; its time and memory are not costs of the product.
2. **A controlled input into a real component:** artificial examples or answers of an outer service are fed to a real component/Student. The state, the updates and the measured outputs must be real. The result that is being measured must not be simulated.
3. **Real training of memory or neural parameters and a real consumer:** the actual change of the permitted recipient and its own behaviour are measured. Memory and neural generalization are clearly separated.

In the heading of the evidence write "simulation" if it is a simulation. An independent simulation without participation in real training/use of the trained state is not admitted as an execution of this training program; it may remain an analysis of a formula. The name of the model of the author of a source does not replace the name of the kind of check. Permitted future comparisons require contract 30, and the present work is documents only.
