# 112 — The convergence check at the second production consumer: two illnesses, 1 November 2026

### R37. The two assigned calls are checked · the morning of 15 November

In the ingredient trainer with a budget of 5 and an interval of 1, an exit at step 3 by convergence is recorded. In the training of the design conversion with a budget of 5 and an interval of 25, all 5 steps are performed. Both scenarios are repeated in Release. [The result](audits/2026-11-15/evidence/morning-q23-r37.trx).

In the product control of the project conversion the interval 25 with the budget 5 gives zero observations. The number of paid steps matches the arm of the donor, the mechanism of the exit is different. The first point sets the base, then two consecutive small differences are needed. With such settings 3 × the interval is the earliest possible step of the stop. Whether there will be a stop at this step, and whether even one step can be saved, depends on the losses and the budget. [The analysis of R37](audits/2026-11-15/sixteen-pass-transfer-audit.md#case-r37).

Five paid steps do not mean five new pairs or five observations of the monitor. The reason of the exit and the actual saving of steps are counted separately. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-RESEARCH-03-dpo-algorithm-conformance.md:30>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-r37>).

**A good example.** To name the interval, the performed steps, the points where the losses are read and the reason of the exit of the ordinary caller. **A bad example.** To consider any 5/5 a confirmation of convergence, or to prescribe to all new lessons a stop exactly at the third observation.


**A good example.** To link the request of a concrete caller with the number of performed steps and with its reason of the exit. **A bad example.** To declare from five performed steps that the model has converged, or to name one and the same reason of the exit for both. For the separate third caller keep a separate status.

In the weekly analysis R16 the internal evaluator reached 4/4 while the public route was closed. In R37 the same boundary runs between the decision of the detector and the exit from the loop of the concrete trainer. [The archived and the fresh observations](audits/2026-11-15/weekly-transfer-audit.md).

### What the answer of the trained unit is checked for · 15 November

**A good example.** For the claimed consumer read the settings in force, the step that was reached and the reason of the exit from the ordinary training loop. Compare with the first possible convergence check. For example, five steps with an interval of 25 are not enough even for the first observation. With a zero threshold the monitor of the ingredient is switched off. Record the actual exit for the passed configuration. A conclusion about the quality of the answer is possible only where the card presents a request to the trained model and reads the result.

**A bad example.** To feed a ready series of numbers into the detector, to get the needed reason of the stop and to declare that the working trainer stopped or began to answer better. Comparisons of free answers are not needed to check the reachability of the stop.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [R37](01-registry.md#work-rf10). The mechanism already exists. For this order the observation named below on the working path is enough. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<a id="r37-callers"></a>
## R37. The acceptance of the two working callers

The assigned observation is performed in `d6df674d6fe` and clarified in `550a74998b0`. In a fresh Release both named cases passed: the exit by convergence at the third step and the exhaustion of the five-step budget before the first observation. [TRX](audits/2026-11-15/evidence/morning-q23-r37.trx).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks METRIC/LEARN:** Distinguish the scale, the denominator, the trajectory mean, last-pre-update and the final checkpoint; unknown is not 0. The negative witness is an identical outcome at gained/lost or a substitution of the final by the average; the positive one — the same raw give the right row-by-row output. A recount of the kept raw is a separate check of the meter with Train0; it does NOT replace the mandatory updates/training cycle of this card. Do not add new unassigned auxiliary training; a source proof, a scientific launch and a formatter check have different statuses. Keep the assigned lesson/RowId and before→factor→after by the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


This file continues the numbered family of additions to the registry of works. It contains
two parts: the record of the performed eleventh repair work and four rows
of works that are directly ordered **to be recorded but not done**.

The relation to the big registry: the content part of the tenth work (the semantics
of the observation window in the convergence monitor) lies at the tail of the file of necessary
changes (`required-changes.md`). This record is **not added** there, and the reason
is named directly: that file weighs about 594 kilobytes, it cannot be read
as a whole in one go, and an edit of a file that was not read as a whole is forbidden by the rule "read
before touching". Linking this record with the registry is a separate decision
of the coordinator.

---

## Part 1. Performed: two independent signs at the second consumer

**Who the consumer is.** The loop of preference training (Direct Preference
Optimization) in the project of capability training:
`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`. It creates a thin wrapper
of the convergence monitor (`DefaultLogicalCapabilityTrainer.ConvergenceMonitor`,
the declaration is `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:264–288`)
and asks it once per observation interval. This is the second live consumer of the same
mechanism; the first is the policy checkpoint bridge of the domain of the conversion
of mock-ups, cured by the tenth work.

**The first illness: unreachability with a short budget.** The monitor can
answer "it is time to stop" for the first time only at the third observation
(`11.DPO/DpoConvergenceMonitor.cs:49`, `:57`, `:67`). So the check is able
to work at least once only with a budget of not less than three intervals, and to really
shorten the run only with a budget of strictly more than three intervals.

**The second illness: a zero threshold makes the stop impossible.** The comparison
"the change is less than the threshold" (`11.DPO/DpoConvergenceMonitor.cs:57`) with a zero
threshold is false for any pair of observations, including two equal losses, because
zero is never less than zero. This is a separate case and not a particular kind of the first.

**What exactly was changed.**

| Place | Before | After |
|---|---|---|
| `LlmIngredientLogicalUnits.cs:797–803` | nothing | the sign of unreachability, calculated only from the settings |
| `LlmIngredientLogicalUnits.cs:810–812` | nothing | the sign of a zero threshold, a separate one |
| `LlmIngredientLogicalUnits.cs:823–871` | nothing | an output of exactly one trace; with a zero threshold only the sign of zero speaks |
| `LlmIngredientLogicalUnits.cs:1563` | the monitor was always created | with a zero threshold it is not created |
| `LlmIngredientLogicalUnits.cs:1574` | nothing | one call of the output of the trace before the first step |
| `LlmIngredientLogicalUnits.cs:1620` | a double condition | a check of the existence of the monitor is added |

The result by lines: 123 added, 2 changed. There are no lines deleted in substance.

**The three requirements of the work order and how they were met.**

1. *The signs do not depend on each other.* The sign of unreachability is a pure function
   of three numbers of the settings and does not look at whether the monitor object was created. Otherwise, after
   the refusal to create the monitor, it would silently disappear together with it.
2. *With a zero threshold only the sign of zero speaks.* This is ensured twice: the
   sign of unreachability itself rejects a zero threshold by its first condition, and the order
   of the output checks zero first. A mutation that reverses only the order does not
   break anything: this is a measured fact, and it means that the order is
   a second independent barrier and not the only one. A combined mutation (to remove
   the condition and to reverse the order) breaks 148 settings of 150, that is, the second
   barrier stays a load-bearing one.
3. *To say it more strongly than the bridge does.* The step budget of this unit is strictly limited
   by the contract: from 1 to 5 (`LlmIngredientLogicalUnits.cs:697` and `:699`). Therefore
   **with an observation interval of two and above the convergence check is dead with**
   **any admissible budget**: not "may be unreachable", but always dead.
   The text of the sign carries this ceiling directly in the message.

**The present production behaviour and not an edge setting.** There are three production callers, and
only one passes the interval:

| Caller | Interval | Budget | Convergence check |
|---|---|---|---|
| `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:2298` | from the settings key, 1 by default | up to 5 | alive, saves 2 steps |
| `14.ContinuousLearning/Training/DpoTrainingExecution.cs:446` | does not pass it, 25 is taken | up to 5 | **dead forever** |
| `25.ModelServer/DesignConversion/DesignConversionDpoTrainingHandoff.cs:405` | does not pass it, 25 is taken | up to 5 | **dead forever** |

The default values of the request record itself (budget 1, interval 25, threshold 0.002,
lines 576–578) also give a dead check.

**Measured by execution.** The oracle
`Tests/ExperimentFixes/oracle-capability-training-convergence-two-diseases.ps1`
with the saved output `…-output.txt`: 150 settings (budgets 1..5 × intervals
1..30); divergences of the sign from the observed behaviour: 0; the run is shortened in
exactly 2 settings (interval 1 with budget 4 and with budget 5); settings with
an interval of two and above that shorten the run: 0. With a zero threshold: the former
loop asked 27 questions, of them answered "yes": 0; divergences between the former
and the present number of performed steps: 0, that is, the edit is observably neutral.
A negative zero behaves as a zero. The sensitivity to a substitution:
`…-mutation.ps1` with the saved output, six mutations, in the released version
0 broken settings, every mutation declared detectable was detected.

**An independent confirmation from the side of the product.** The rule of three questions
is confirmed by the product's own test
`LogicalDpoTrainingUnit_ConvergenceStopsBeforeConfiguredMaximum`
(`Tests/LlmIngredientLogicalUnitTests.cs:775`): with the interval 1 and the budget 5 it
asserts exactly three steps (line 803). The product itself documents the rule from
which the defect follows.

**The zero threshold in the tree.** There is no settings key for the threshold at all;
there is only the key of the observation interval, therefore the threshold can come only from
code. Not a single production caller passes a threshold; not a single test gives
zero here. A zero threshold is met only in the settings of the bridge and only in tests, and there
it is handled deliberately. The settings check of this unit lets zero through on purpose
(`LlmIngredientLogicalUnits.cs:897–899` reject only a non-numeric value,
a negative one and an interval of less than one). Therefore zero is left a lawful
value: a refusal would break the accepted contract and would contradict the neighbouring
consumer.

**What the work does not prove.** There is no measured training experiment exactly on this
consumer. The ground is the same evidence of experiment seventy-eight plus
the removal of an obvious logical error of detection. An acceleration or an improvement
of the training is not promised. The lane of building and running the tests is closed by the settings of the session,
therefore "the tests passed" is not asserted: the proof is given by an oracle with
a verbatim transfer of the mechanism and with named line numbers.

---

## Part 2. Recorded, not done: four rows of works

### Row 112.1 — whether two production callers must pass the interval 1

Two callers of three do not pass the observation interval and get 25, because of which
their convergence check is dead. Making them pass 1 is **a change of the behaviour**
**of the product**: the run will begin to exit at the third step instead of the fifth, that is,
the number of training steps and the number of published checkpoints will change. Such
a change requires a measurement, and therefore a separate experiment card with a measurement
of the quality before and after, and not an edit on the spot. The decision is up to the owner.
The affected places: `14.ContinuousLearning/Training/DpoTrainingExecution.cs:446`,
`25.ModelServer/DesignConversion/DesignConversionDpoTrainingHandoff.cs:405`.

### Row 112.2 — the refusal code of the convergence settings is not checked by any test

The refusal "the convergence settings are inadmissible"
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs:903`) is declared in the product,
but a search through the whole tree gives exactly one hit, the product line itself. Not
a single test asserts that a non-numeric threshold, a negative threshold or an interval
of less than one really get this refusal. This is a hole in the coverage of the same
class "declared but not checked". The subject of a separate work: to add
checks of the three unfit inputs.

### Row 112.3 — a real window of a moving average

It stays unclosed from the former decision of the coordinator. The field `windowSteps` in
the convergence monitor is called a window but is not a window: there is no buffer of losses,
there is no averaging, the number is only added to the counter of performed steps
(`11.DPO/DpoConvergenceMonitor.cs:47`). The tenth work corrected the description in
the comments without a change of the behaviour. The question whether a real window
of a moving average is needed instead of a comparison of two neighbouring observations stays
open and requires a measurement.

### Row 112.4 — a claim with a sign that its owner is alive

From experiment 86. It is recorded here because the registry keeps such rows together with
the others. In substance it does not relate to the convergence check and was not investigated
in this work; the record is made only so that the row is not lost.

### Row 112.5 — the storage rule for large files is bound to the name and not to the path: 36 pointers are not checked by anybody

A finding of the second executor, the scale is checked by the numbers of the coordinator. In this
work it **was not investigated and was not performed**: the record is made by a direct
instruction, so that the finding does not dissolve in a report.

**What was found.** In the common attributes file of the project (`.gitattributes`), line 52,
there is the rule `comparison.json filter=lfs diff=lfs merge=lfs -text`. It is
bound to the **file name** and not to the path. So any file with such a name in
any place of the project silently goes to the large file storage, regardless of
whether the author wanted this or not.

**The scale, the numbers of the coordinator.** At the server head there are
**38** files with this name. Of them **37 are pointers** of the large file storage, and only **one** is
an ordinary file, taken out by a targeted exception in line 67 of the same attributes
file. That is, someone has already stumbled on this trap once and mended it for
one path and not at the root.

**Why this is important.** These are the measurement files of experiments, that is, evidence.
The storage rule of the project admits the large file storage only when
the pointer and the object itself are published and a fresh clone is able to restore the same
bytes by the hash. For experiment 86 this is checked: the object is uploaded. **For the other 36**
**pointers this is not checked by anybody.**

**What exactly is recorded for execution.**

1. Check that all 37 pointers have published objects and that a fresh
   clone restores the bytes by the hash. If some object is absent, this is
   **a loss of the evidence of an experiment** and not cosmetics.
2. As a separate point: consider narrowing the rule from the file name to paths. **Do not**
   **do** this before the check of point 1 is performed, because the narrowing
   may bring the already published pointers out of agreement.

**Why the check is not performed here.** It requires network requests to
the large file storage whose cost and permission are not established by the owner, and
this is not what the current work was ordered for. The rule in the attributes file is not touched.

---

## The list of the files of this work

| File | What was done with it |
|---|---|
| `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` | changed: two signs, the output of the trace, the monitor is not created with a zero threshold |
| `Tests/CapabilityTrainingDpoConvergenceReachabilityTests.cs` | created |
| `Tests/ExperimentFixes/oracle-capability-training-convergence-two-diseases.ps1` | created |
| `Tests/ExperimentFixes/oracle-capability-training-convergence-two-diseases-output.txt` | created |
| `Tests/ExperimentFixes/oracle-capability-training-convergence-two-diseases-mutation.ps1` | created |
| `Tests/ExperimentFixes/oracle-capability-training-convergence-two-diseases-mutation-output.txt` | created |
| `docs/projects/11-dpo.md` | changed: a second dated note in section 10, one outdated phrase is marked as historical |
| `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/112-convergence-two-diseases-second-consumer-2026-11-01.md` | this file, created |
