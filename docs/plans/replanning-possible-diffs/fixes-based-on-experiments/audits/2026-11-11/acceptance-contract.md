# Contract for checking a transfer and an experimental conclusion — 11 November 2026

Scope: new work on the cards in `fixes-based-on-experiments` and `experimets` that use the result of an experiment to change the product or for a scientific conclusion. This is a targeted strengthening against established errors, not a new order to repeat all experiments. An accepted result is kept in its exact scope. Each application names the concrete card, attempt, source, recipient and budget.

## 1. First the claim and its real consumer

For each card, record separately: what changes in the algorithm; which task the user solves; which measured quantity must change; through which **regular** caller it is read. The chain producer→choice→guard→consumer→saved state has no unexplained transitions.

A positive result of a component confirms only the component. A product claim requires the actual route hit, the introduced factor, the executed guards and the final answer. If the scorer chooses one variant and a late guard can reject it, check the case «inadmissible winner + admissible runner-up». A control on full coverage alone does not close this boundary. Restoration is checked after the primary regular reading and does not replace it.

Do not count the model's numeric confidence as independent proof of its correctness. Name separately the source of the gold, the matching rule, the constant/identity/replay baseline, the negative control and the exact limit of the conclusion. A deterministic helper remains a helper; its existence does not mean a trained skill.

## 2. The meaning of a quantity is checked independently of its carriers

| Quantity | Independent definition | Error to be excluded |
|---|---|---|
| Cold score | Correct actual answers of the untrained state on the stated panel | Calling this the maximum of the constant answer |
| Constant-answer ceiling | The maximum of correct answers of one fixed candidate with the same scorer, with numerator and denominator | Comparing the ceiling with another file where cold is written again |
| Exact-pair overlap | Training had the same input and the same target | Calling all non-repeated pairs unseen inputs |
| Input novelty | The input is absent from all training inputs that were actually presented | Checking only a difference of target |
| Epochs with updates | Per-epoch ledger of actual changes | Equating the number of erroneous examples with the number of epochs |
| Resource delta | `(B−A)/A` for one and the same metric, work, window, process/build and panel | Dividing the delta of a component by an incomparable total expense that includes the harness |
| Completeness of testing | An independent discovery/case inventory matched with the results by identity | Deriving completeness from the sum of pass/fail/skip |
| Scientific conclusion | A conclusion from a fit measurement of exactly this factor | Considering a warning on a mandatory guard compatible with SUPPORTED |

Comparing two JSON files produced by one formula confirms the consistency of the serialisation, but not the correctness of the formula. The negative oracle must distinguish meaning: a change of the target alone does not change the input novelty; cold0 can coexist with ceiling2/4; 7 updates can lie in 4 epochs. Do not change the gold to hide a violation by the product.

## 3. Ownership of an attempt and immutability of evidence

Before preparing data and the first Train, allocate a `run_id` and exclusive ownership of the directory. The absence of tracked files in Git does not prove that the place is free. An existing non-empty, foreign or interrupted attempt is kept; a repeat gets a new address or an explicit refusal. Create the marker atomically with a fail-if-exists policy (`FileMode.CreateNew` or an equivalent), not with an Exists check before a regular write. The marker links the source SHA, the dirty delta, the project, the configuration, the filter and the start time.

All writers use this root: JSON, snapshots, logs, TRX and terminal. One-time artefacts are not overwritten. An intentional append or a change of an intermediate state needs a separate owner-only operation; the final file is published whole through a temporary file and an atomic rename with an explicit conflict policy. This is not declared a guarantee of surviving a disk failure without a separate requirement and check.

`ResolvePath` does not allow leaving the root. The mode of continuing an interrupted attempt differs from a new run and checks the identity of the source, of the attempt and of the stages already finished. Cleanup does not delete published, foreign and unfinished proofs. Even a regular test helper that writes into a hard-coded tracked path must take part in this contract; the presence of a common sink does not by itself cover bypassing writers.

## 4. Measurement, scientific outcome and the end of the process are different results

The test writes the observations and the validator's decision. Until the runner ends, the overall result stays `IN_PROGRESS`. The test body cannot certify a literal «N/N passed», the success of the build or the real process exit. If `verdict.ExitCode` is used, call it the internal code of the validator.

After the terminal of the process, the external owner links command/handle/PID, source+assembly identity, process exit, the full stdout/stderr and the raw TRX. A failed neighbouring Fact, a late assertion, a testhost abort or a missing TRX do not turn into success of an earlier written report. A missing terminal means incompleteness, not 0 errors.

| Condition | Measurement outcome | Scientific conclusion | Runner terminal |
|---|---|---|---|
| All mandatory invariants hold, there is an effect | VALID | Only the named effect is supported | Taken from the actual runner |
| The measurement is fit, there is no useful effect | VALID | Negative/not supported | Can be a normal successful completion |
| Dose, finite, equal-start, identity or a mandatory stage violated | INVALID or INCOMPLETE with causes | Not concluded as SUPPORTED | Failure/incomplete, tied to the same run |
| No erroneous example for correction | NO_CONTRAST | The correction factor is not checked | An observed regular outcome; corrective Train=0 |
| Execution broke off before the required arms/readouts | NOT_MEASURED for what was skipped | UNKNOWN | ABORTED/INCOMPLETE |

A violation that the validator must present must not be intercepted by an early assert before this outcome is written. If continuing is unsafe, keep the partial raw, the actual expense and the named completed stage; do not obtain missing numbers through a hidden repeat of training. A negative-path test goes through the real executor→sink→external terminal, not only through Serialize of a receipt made in advance.

## 5. Full expense and the causal boundary

Before the run, describe the physical run, source rows, Train calls, Unit lesson calls, optimizer updates, epochs, flow observations, component queries, save/load and external calls. Main, setup-probe, control, mutation, rerun and restore have separate counters; the overall total is derived from them. The chain Unit Tokenizer→Executor is one reading chain of these units; it is not by itself a full call of TranslationMachine/Orchestrator/Verifier. It must not be renamed a product Flow, and the tokenizer must not be counted twice as one more such reading. Equal hashes of independent retrained objects do not make repeated Train calls free.

Correcting the arithmetic from saved raw does not require a new Train. Later scientific comparisons get a new passport and budget; the report shows what was actually executed, what is only planned and what is blocked by the environment. A diagnostic run does not erase the cost of the earlier one.

The cost of quality and of the mechanism are checked separately. A mutation that cancels a speed-up can lawfully leave a semantic-equivalence test green. A claim that the resource gain is protected against regression needs a control that is sensitive to a return of the costs while the answers are kept. Record repeats, spread and the threshold area; the median and the threshold 2× do not prove the absence of a 5% regression and do not guard all outliers.

## 6. Mandatory targeted applicability matrix

These are preventive additions, **not a list of proven defects of each neighbouring experiment**.

| Family | What to add to its own card |
|---|---|
| P48/P49 and neural probes | Finite/state/loss controls; the difference between the clipping diagnostic and the optimised CE; source/model/attempt; whole-run terminal outside the Fact |
| P49 and warm-start | Three disjoint overlap groups, kept and lost IDs, preparation in the full price; +1 answer is not called a speed-up curve |
| P50 and graph/flow | Guards take part in all verdicts and the exit; assigned node/output identity; budget; endpoint gain separate from monotonicity; bespoke restore separate from the native unit |
| P52/P58 and correction | Cold/constant/Train-control separate; actual wrong response with provenance; no-errors terminal; a reachable invalid write; the full setup/control expense |
| P54, P60/P64 and top-k/cascade | Selection and admission checked together; the lawful runner-up is not lost; the ordinary route and the fallback are observable; resource windows are comparable |
| Wiki/retention/route identity | The active revision is separated from the history; same-owner state; parameters/metadata/answers separate; update count is not an epoch; public gate is not internal acquisition |
| Cache/restore | All constructor families; warm same-owner hit→restore/rollback→miss; rejected-before-mutation separate from failure-after-begin; optimizer/RNG are compared field by field |
| Batch inventory and QA | Known solution scope; explicit routes of new classes; discovery vs executed cases; a partial fix does not recompute the full baseline |

## 7. Acceptance package of one repair

A sufficient package contains the concrete source+dirty delta, the exact changed owner/caller, the previous and the new observed answer/outcome, an independent oracle, positive+negative/retention, a sensitive mutation, the actual budget, build/discovery/test identity, the full terminal and the original raw. Where a checkpoint is used, show its load through the same assigned API without Train, and separately the continuation of training if it is part of the claim.

Not all rows require an expensive new experiment. Numerical formulas, overlap classification, file ownership and the order of the terminal can be checked with small independent fixtures. The scientific and product result is not replaced by an infrastructure PASS in doing so.

Historical data are not rewritten: a correction keeps the original path+hash+JSON pointer, the new formula/conclusion and the ground. Card, registry, report and the general conclusion get a consistent **dated** state. If a giant carrier was not read in full, a separate supplement is explicitly marked as such and included in the link map; this does not mean that the whole carrier passed the audit.
