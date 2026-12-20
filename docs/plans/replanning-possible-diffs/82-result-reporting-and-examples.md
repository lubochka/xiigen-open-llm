# A check report: usefulness, price and the limits of the conclusion

<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](experimets/31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Without actual training the task is not done.** Before the execution the recipe must contain the exact original file/method, learner→changed state→consumer, TRAIN/EXAM, the assigned before and the final budget of a sufficient training set. For retention/restore require a shown skill before the intervention; for acquisition a cold start with a check of the acquired behaviour is admissible. Updates, loss, hash and a random correct token by themselves do not prove a skill; partial token learning must not be declared a whole answer/rule. Unit/BPE must really train the memory/rules and read the obtained state. Restore/consumer admits a provably trained artifact without retraining for the sake of a counter.

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](experimets/30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
<!-- END mandatory-learning-and-recovery-2026-10-21 -->

> **Update of 20.10:** this document keeps the template and invented examples. For a concrete report use the full output path and the built-in frame of the assigned card from [the index](experimets/cards/00-execution-index.md); do not look for another template and do not carry invented numbers into a result. [The policy](experimets/00-execution-policy-2026-10-20.md) acts: any useful measured improvement is a success on its own metric and subject theme, with the regressions next to it. On a command to switch, do not continue the former task for the sake of a report. Now only document work is executed.

16 October 2026. This is a template of future reporting. **All numeric examples below are invented to explain the format and are not results of XIIGEN.**

A report begins with the human result: what was changed, where it became better, how much was gained and what it cost. Then come the data by which this conclusion can be checked. The main file is ordinary Markdown; detailed raw artifacts can be attached separately at a future allowed execution.

## A ready template

```markdown
# P-ID / D-ID — a short name of the checked property

Date and source of the permission to execute:
Category: R / S / C / L / U. Actual status: NOT_RUN / executed /
interrupted / not applicable. An unknown outcome of an update is indicated separately.

## The result in human language

We checked ___. We changed only ___. In the domain ___ the indicator ___ changed
from ___ to ___, the difference ___. Other measured indicators ___.
Conclusion: a useful improvement on ___ / an improvement at the price of ___ / a preliminary
signal / no improvement found / not enough data.
This conclusion belongs to ___ and does not prove ___.

## What was compared

The source of the hypothesis and the P-ID:
The concrete ordinary consumer:
A: the code, the state, the settings, the material and the output policy.
B: the same data; exactly which property differs.
Versions/hashes/order/seed; links to the unchanged inputs and the initial states.
Which quantities were held equal, and which differed and why.
If there were old suitable results — what was reused.

## Material and independence

TRAIN: the number of rows, unique cases, meaning families, tokens,
presentations and real updates.
DEV/TEST: the sizes and the boundary of the split by source/project/family.
The cases of recognition, composition and new generalization are shown separately.
The origin of artificial examples: simulation.
The correctness criterion and the main metric are fixed before the launch.
Which data are hidden from the author/judge and which roles are combined.

## Measurements

| Metric, unit and direction | A | B | Difference | Number of observations / limitation |
|---|---:|---:|---:|---|
| Main axis | | | | |
| Meaning correctness | | | | |
| Critical errors | | | | |
| Time / memory / material / effort | | | | |

The time of the stages; separately the full time. A cold/warm mode.
Measured / estimated / not measured — for each disputable field.
New calls, reused answers and unknown old effects separately.
Do not mix the peak of one process and the spending of the whole system.

## Which answers changed

| Case / family | Before | After | Assessment rule | Acquired / lost / unchanged |
|---|---|---|---|---|

One concrete improved example; one worsened or not improved one.
If there are no such cases, state their absence, and do not compose an example.
For speed/memory without answers: one winning and one borderline scenario.

## Reliability of the conclusion

How many independent families and paired repeats; identical answers are not
called independent solutions. The spread, if measured; otherwise "not measured".
Whether the effect differs from the noise; what remained uncertain.
Whether the metric, the set, the budget or the criterion were changed after looking.
The negative control and the borderline case: the actual result.

## Decision and the next step

Usefulness: yes / no / unknown so far — on which axis.
The price and the area of application:
Readiness for application: a separate decision, without an automatic publication.
One next discriminating question or "an additional check is not needed".
Links to the raw evidence, states and commands; what was not launched.
```

## Examples of good and bad conclusions

### 1. Faster at the former quality — a useful result

**Good, invented numbers:** "The C# scoring of the same 24 pairs sped up from a median of 10.0 to 7.5 seconds in three alternating measurements. The answers and assessments coincided, the peak RAM changed from 2.1 to 2.2 GiB. Useful for the speed of the scorer: −25% of the time, the price +0.1 GiB. Training and free generation were not checked".

**Bad:** "The program is 25% faster, so the Student learns better". Why it is bad: one component sped up, the acquisition of a skill and the full chain were not measured.

### 2. More right meaning points — even without a full solution

**Good, invented numbers:** "On six independent EN→RU families the average share of right meaning points grew from 0.50 to 0.56. Two negations were fixed; one subject of an action worsened. Two critical errors remained, there are no new types. This is a small useful signal on this set; one launch is not enough to claim stability".

**Bad:** "We won 12%, translation is solved". Why it is bad: a relative difference replaces 6 percentage points; the small set and the worsening are hidden.

### 3. Less memory, but slower — also a measured usefulness

**Good, invented numbers:** "The peak memory of the restoration dropped from 4 to 3 GiB, the latency grew from 2 to 3 seconds; the answers on the same cases coincided. The variant is useful for a machine with limited RAM, but worse on latency. For the interactive route the decision is not made yet".

**Bad:** "The optimization is successful: the spending of resources dropped". Why it is bad: resources are multidimensional, the time grew and this is hidden.

### 4. Less material to the same quality

**Good, invented numbers:** "Variant B reached the 14 right meaning points of 20 chosen in advance after 40 unique training cases; A after 70. For B the preparation of the material took an additional 18 minutes. A gain in the number of cases is shown, a total saving of time is not established yet".

**Bad:** "Half the data is enough", when B saw the same pairs ten times or got the TEST answers during the preparation. Why it is bad: unique cases, presentations, tokens and access to the check are different quantities.

### 5. A successful simulation

**Good, invented numbers:** "In the simulation of the kNN formula at one available neighbour and k=5 a change of the denominator changes the assessment from 0.2 to 1. A counterexample exists. The work of the real kNN and of its threshold is not measured yet; the positive historical experiment on a big set is not refuted by this".

**Bad:** "The accuracy of the product grew fivefold". Why it is bad: a change of a formula on one artificial case is shown, and not the quality of the product.

### 6. The weights changed, but the answers are the same

**Good:** "The state was updated; on the chosen cases the free answers did not change. The margin shifted. A probability signal is obtained, a meaning usefulness is not found". The numbers themselves are taken only from a concrete report, not from this example.

**Bad:** "Training improved, because the loss dropped". Why it is bad: the direction of the loss does not replace an acquired ability.

### 7. A deterministic memory really helped

**Good, invented numbers:** "After adding two examples the memory started to answer three paraphrases correctly, the answers are available in the admissible storage. This is a useful transfer of the search to new wordings. The creation of a formerly unknown answer was not checked".

**Bad:** "This is just retrieval, therefore the success does not count". Why it is bad: the usefulness of a concrete mechanism is measured; it does not need to be renamed into neural generation.

### 8. An inapplicable hypothesis

**Good:** "The error belongs to the stochastic sampler. The researched RP01 uses greedy, therefore its former answers are not explained by this item. A separate scenario is left for another mode".

**Bad:** "The cause of the failure of RP01 is found" by an error in a class that is not called.

## A prompt for an independent assessor

> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.

```text
Assess only the saved answers for [P-ID, D-ID] by the attached rubric fixed before
the experiment. The labels of the variants are hidden; do not guess where the new version is.
Do not rewrite the answers and do not add a missing meaning for the author.
For each meaning point mark done/not done/ambiguous,
give a short quotation and indicate a critical contradiction separately.
Admit different correct wordings. For memory and classification assess
their task, do not impose on them the requirements of a free composition of text.
If the gold is disputable, mark the dispute and postpone this conclusion; do not change the rubric after
the disclosure of the variant. Return the row-by-row assessments, the acquisitions/losses and a short
human conclusion. Do not launch a new generation and do not create TRAIN pairs.
```

## A check of the quality of the report

Another reader must be able to answer: what was compared; why the comparison is honest; which indicator improved; what the price is; which real examples show this; where the conclusion ends. If at least one answer is missing, we supplement the corresponding section. We do not turn an empty cell into a zero. We do not record an unchecked effect as the absence of an effect.
