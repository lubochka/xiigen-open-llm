# A plan for checking the differences: usefulness for each domain

<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](experimets/31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Without actual training the task is not done.** Before the execution the recipe must contain the exact original file/method, learner→changed state→consumer, TRAIN/EXAM, the assigned before and the final budget of a sufficient training set. For retention/restore require a shown skill before the intervention; for acquisition a cold start with a check of the acquired behaviour is admissible. Updates, loss, hash and a random correct token by themselves do not prove a skill; partial token learning must not be declared a whole answer/rule. Unit/BPE must really train the memory/rules and read the obtained state. Restore/consumer admits a provably trained artifact without retraining for the sake of a counter.

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](experimets/30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
<!-- END mandatory-learning-and-recovery-2026-10-21 -->

> **Update of 20.10:** below the method of the document phase of 16.10 is kept. The current assignments, order and commands are only in [the index](experimets/cards/00-execution-index.md) and [the policy](experimets/00-execution-policy-2026-10-20.md). The old ban on creating copies belongs to that research phase; it does not cancel the assigned A/B recipe of a separate allowed execution. Now only the allowed documentation folder is edited, experiments are not launched. The recipe is closed by the author of the card; the executor does not choose a new experiment, host, data or model. Its model is the current default one without an override.

16 October 2026. Status: **a plan, the checks by it were not launched**.

The goal is to find out which changes make the training and the use of the system more useful: raise the correctness, reduce the time, the memory, the volume of material, the manual labour or the number of unsuccessful attempts. An improvement of one of these axes counts as a useful result. At the same time we record the other axes: an acceleration at the price of a loss of meaning is also a measured acceleration, but not a universal improvement of the architecture.

It is not required to get +2/12 in advance, to reach a percentage of coverage or to complete all checks. Each experiment answers one question in one domain. A good solution for C# may turn out bad for translation; we keep both results.

## How to use the package

1. In [the catalogue of checks](83-check-catalog-and-prompts.md) choose a concrete item and its prompt. In [the coverage map](84-check-source-coverage.md) it can be found by the original research document.
2. Substitute the fitting [domain protocol](85-domain-protocols.md): which meaning differences are important, what to count as a right answer and how to separate the training material from the check.
3. Choose the cheapest level sufficient for the current question. The levels below are not a mandatory sequence for all items.
4. Fix the A/B, the set, the metrics and the budget **before looking at the result**. The execution is a separate future stage after a direct assignment of the user.
5. Keep the original observations and write [a report by the template](82-result-reporting-and-examples.md). A negative or uncertain result also closes a concrete question; it is not equal to a success of training.

The check card + the domain protocol + the common prompt below form a full assignment. The executor must not invent a scientific criterion during a launch. If the concrete API or path is not known yet, first an addressed reading of the indicated source and a binding to the current calling component are executed, and not an experiment on supposedly similar code.

## Five categories: where one can simulate

| Level | What we do | What can be established | What cannot be established by this |
|---|---|---|---|
| **R — saved results** | We read the existing answers, states, metrics and history; we recompute only a quantity understood in advance. | A coincidence of answers, a leakage between sets, acquired/lost solutions, the composition of costs when times are present. | The causal effect of a change not made yet; the optimizer time absent from the journal. |
| **S — a simulation of the mechanism** | On small given numbers or structures we reproduce a formula, the order of filters, the distribution of candidates, the change of an index. | The possibility of a concrete error, an invariant, a minimal counterexample, the expected direction of an intervention. | The real speed/RAM of the product, an update of the Student, the frequency of an error in the working domain. |
| **C — the real component** | We pass a small controlled input into an existing tokenizer, scorer, kNN, Unit, loader or another exact component. | Whether a defect exists exactly in the code and whether the needed branch is reached; the cost of this component. | An improvement of the whole system if the real consumer is not called; a generalization of training without training. |
| **L — real training** | We train real admissible parameters or memory on fixed A/B; we compute the quality and the full cost. | A change of the state, the speed of acquiring a skill, the usefulness at a fixed budget and the transfer. | The use of the accepted state by an ordinary application after a restart, if it is not checked yet. |
| **U — the ordinary consumer** | We load the chosen state with a new ordinary process and call it through the real user route. | The use of the needed state, the final answer and the full latency; the preservation of the result after a restoration. | A universal usefulness in other domains or a long-term stability from one query. |

Category L has two admissible kinds: **L-neural** — a real change of parameters through training; **L-memory** — a real addition or correction of admitted lessons in a trainable memory with a subsequent check of its decisions. The memory does not have to use a gradient for the acquisition of a useful behaviour to count as training. C checks the mechanics of a component; L-memory additionally compares the behaviour before and after a lesson.

Simulating **the inputs and a separate mechanism** is admissible if this is indicated explicitly. For training on development material a designation of the origin `simulation` is enough; we do not add names of external models. In an L experiment the answers or updates of the Student cannot be replaced by a simulation. In a U experiment the ordinary route cannot be replaced by a specially written demonstration.

There is no need to launch the real model to prove an arithmetic counterexample. But after a successful simulation the conclusion remains "the mechanism is able to behave this way" until it is confirmed by the needed component and, when a usefulness is claimed, by the real consumer.

## How to separate the influence of the code and of training

In the simple case we compare A — the present behaviour and B — one changed property. The rest is held identical: the initial state, the meaning cases, the order of the material, the tokens, the decoding policy, the memory settings and the measurements.

If the code changes and itself improves the answer without training, distinguishable states are needed:

- A0: the original code, the initial state.
- B0: the changed code, the same initial state, without training.
- A1: the original code after the chosen volume of training.
- B1: the changed code after a comparable training.

The difference B0−A0 shows the direct effect of the code. The differences A1−A0 and B1−B0 show the acquisition of an ability inside each variant. The difference of these gains helps to separate a change of trainability from a simple fix of the generator. Four measurements do not always mean four trainings: the initial states are not trained, suitable earlier saved results are reused. For a comparison of two retrieval policies on two already saved states new trainings may not be needed at all.

Such a scheme is needed only where the question requires it. For a UTF-8 error or a loss of a field C is enough; for the latency of the existing retrieval C/U is enough. We do not impose a full factorial experiment on each item.

## What to count as a success

| Result | What to call it in the report |
|---|---|
| One indicator practically improved, the others are measured | "A useful result on speed/quality/memory/effort", with the size and the area. |
| One indicator improved, another worsened | "A useful improvement on X at the price of Y". Hide neither the gain nor the price; the decision about applying it depends on the domain. |
| It became better only in the simulation | "A positive result of the simulation"; the next question is whether this is reached in the real component. |
| The weights, loss or margin changed, but the own answer is not better | "Training acts; a meaning usefulness is not shown yet". We take the probability signal into account separately. |
| The integrity is fixed, but the quality is not measured | "The cause of an incorrect experiment/state is removed"; do not attribute a gain of accuracy. |
| The difference is comparable with the noise or there are few data | "A preliminary signal / not enough data". We keep the direction and the size, and do not zero the observation. |
| It did not improve or became worse | "The hypothesis got no support in this domain and budget". Do not carry this over to all domains. |

Usefulness and readiness for adoption are two different decisions. For example, a violation of data integrity cannot be accepted only because the launch became faster. The report keeps the positive speed figure and separately the reason why such a variant cannot be used yet.

## Metrics with an understandable meaning

The main axis is chosen in advance for a concrete card. The others are observed accompanying indicators; after looking at dozens of random numbers one cannot choose the only one that grew and declare a victory without disclosing this choice. An unexpected improvement of a secondary axis is also useful: we record it as an exploratory finding, disclose the viewed indicators and, if needed, assign one addressed check of stability.

| Axis | What to measure | What to hold or disclose |
|---|---|---|
| Correctness | Right meaning points / applicable points; full solutions / cases; critical contradictions; acquired and lost solutions. | The weight of independent families, an unchanged meaning criterion, the direction of translation, identical limits of the answer. |
| Choice of preference | The share of the right choice, the margin and the distribution by families. | Do not mix with the quality of free generation; an identical length/normalization of the scorer or a separate intervention into it. |
| Speed of training | Seconds to a meaning level chosen in advance; the quality at an identical time; separately the cost of an update. | If the level is not reached: "not reached within the budget", and not infinity or zero. |
| Efficiency of the material | Unique meaning cases, presentations, response tokens and updates to the same level. | 500 rows from 25 templates are not equal to 500 independent situations. |
| Memory | The peak RAM/VRAM of the process and the aggregate of the involved processes, the size of the checkpoint/index, temporary data. | MiB/GiB, a cold/warm launch, the same quality or an explicitly shown price. |
| Cost of use | The full latency of an answer, the share of right answers in the budget, the number of retrieval/model/evaluator calls. | Do not exclude the transfer, the loading, an external assessment or the saving if this is part of the chosen scenario. |
| Effort | Real minutes of labelling/correction, accepted pairs per hour, the number of repeats because of errors, the computational costs of the preparation. | An assessment "by eye" is marked as an assessment, not a measurement; the author and the judge are separated. |
| Continuation of training | Lost old skills, acquired new ones, the suitability of the restored state. | Separate domains and families; an unchanged old exam; data from the future do not get into the past. |

We divide the time into loading, preparation/tokenization, the reference forward, the Student forward, backward, optimizer, saving, generation, assessment. If there is no internal timer, the field remains "not measured". A nested saving cannot be added a second time to the full step. For time-to-quality we take into account the whole cost of the compared procedure, including the warmup and the preparation, if exactly they achieve the gain.

## The minimal construction of an experiment

We build a future check from four parts, using the existing code:

1. **The description of the cases.** Fix the meaning input, the expected difference, a negative control, an edge case, the split and the metrics in the launch card. This is not a new full training campaign.
2. **A thin call of the needed component.** Find the already existing runner/API by the P-ID links. For S reproduce only the chosen formula; for C call the real owner; for L use the existing trainer/owner of the memory; for U the ordinary path. Do not duplicate the algorithm of the product in a test copy and do not count it as native proof.
3. **Observation.** Take the values at the needed boundary: the exact tokens/masks, the IDs of the candidates, the changes of the admissible parameters, the actual output, the duration and the memory. If the components do not disclose the needed signal, the future executor proposes one narrow point of observation in the concrete owner. A full new telemetry system is not required.
4. **Artifacts and the report.** Keep the unchanged inputs, the A/B settings, the raw measurements and the Markdown conclusion. The proposed place of future reports: `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/validation-results/P-ID/D-ID/run-id/REPORT.md`. The place of runtime states is chosen by the acting owner; we do not create new weights or a dataset catalogue here.

If an experiment requires a change of code, name the files, the methods and one changed boundary in advance after an addressed reading. A short diff and the nearest check of the affected property are enough; the common CI and the coverage percentage are not part of the scientific acceptance. This is an instruction for a future allowed implementation, and not a permission to write code at the current stage.

For a deterministic mechanism we start with one discriminating case, one case without an expected effect and one borderline case. This is not a requirement to stop at three, but a cheap way to check the setup. Concrete cases are given in the catalogue and the domain profiles.

For training the starting small set must contain the needed difference and a goal reachable for the given learner. One cannot require from a memory an answer which is neither in the admissible memory nor in its composition mechanism, and then declare the memory useless. We separate the checks of recognition, composition and new generalization.

One launch gives a pilot. If the result depends on randomness, the next budget is paired additional seeds on both branches, above all when the effect is small or unstable. An identical seed by itself does not guarantee an identical order of the chosen examples: we keep their identifiers. We do not pass off several seeds or variants of one template as independent families. We do not impose a common mandatory sample size on all mechanisms.

Cheap repeated measurements of time can alternate A/B, holding the warmup and the background processes. Expensive training repeats are not launched automatically. No common limit of 30 seconds and no requirement to free an arbitrary 8 GiB: the budget is set by a concrete experiment by preliminary measurements. An exceeding of the budget is recorded, and not hidden by a repeated launch.

One variable is the rule of the first causal experiment. After separate effects an interaction can be checked, for example the trained state × the domain policy. A reduction of memory, another tokenizer, a new LoRA and another scorer at the same time give the result of the whole bundle; they do not explain the contribution of each change.

## The common prompt for a future executor

> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.

```text
Task: execute only the check [P-ID] allowed by the user in the domain
[D-ID] from the attached card 83 and profile 85. If the current command asks
only for a plan, prepare the description and do NOT launch code or training.

Read the indicated evidence and the current called component. Name:
the initial state, the changed property, the ordinary recipient of the result,
the chosen category R/S/C/L/U, the A/B inputs and the metrics from the card.
Check that these inputs distinguish the hypotheses; adding new goals on the go is forbidden.

Execute one minimal allowed experiment. Keep the exact inputs, the versions,
the order of the examples, the seed, the initial/final state, the raw answers and the measurements.
Use the existing component; do not create a second trainer.
Mark a simulation as simulation. Do not simulate the Student in L or the ordinary path in U.
Do not change old datasets, assessed texts, the exam or published weights.
Do not repeat an update after an unknown outcome: first establish the state.

Compare the practical usefulness on the chosen axis and show the price on the other axes.
Do not call loss accuracy, a proxy a product, a checksum an acquired skill.
Write a report by 82 with one good and one bad real answer, if they
exist. If there is no example, write so. Do not invent a missing result.
Finish exactly this check: no automatic full CI, all domains,
500 pairs or publication of the model. The next decision comes from the actual result.
```

## The order that allows getting usefulness quickly

The researcher designs and checks the setup. A future limited launch and the implementation are assigned to a cheaper executor after a direct command to execute; the expensive researcher does not become a runtime executor. In the current research no more than one sub-agent works at a time. A catalogue of many cards does not mean a simultaneous launch of many agents or training on each row.

First choose not "all items by number", but a pair **an important question + a cheap discriminating check**. Candidates: the preservation of the DPO content, the tokens and the masks; the reachability of the needed recipient; the reuse of already saved answers; kNN errors on minimal contrasts. Check the neural trainability with a separate small L after confirming its own inputs, not after all the research of the other domains.

After a positive C/L — the nearest U for the same mechanism. After a negative one — keep the result and choose the next hypothesis. The domain results form a map of choosing the architecture, and not one common rating. SQL and translation are not gates before a useful check of C#.

## The limits of preparing this plan

The support is the saved research [80](80-research-resume-verified-and-pending.md), the thematic documents and the last intake [79](79-helper-1f42ba7c-intake.md). The check design by itself does not confirm a new hypothesis. The skills of architecture, planning, plan and code review, prompt engineering and clear presentation are applied in an addressed way; a full rereading of the rule files of many thousands of lines is not claimed here. The historical requirements of the skills for an immediate launch and publication do not change the direct boundary of the user: now only the plan and Markdown.
