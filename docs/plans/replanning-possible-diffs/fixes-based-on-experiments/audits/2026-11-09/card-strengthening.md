# Strengthening of the cards against recurring errors

Date: 9 November 2026. This document links each found error with a concrete strengthening of the setup. It does not assign all checks to all cards: applicability is determined by the card's own chain and promise. Full analysis: the [audit](2026-11-09-experiment-transfer-audit.md); execution: the [plan A01–A08](repair-plan.md).

## Targeted changes

| Card/contract | What could pass before | What was added |
|---|---|---|
| `03-test-and-execution-contract.md` | A correct new report on top of the published old one; baseline failures were called someone else's and forgotten | Unique output root, immutability of the old bytes, repeat/concurrent writer, a separate task for the baseline and a check of all assertions |
| `15-prompt-flow-retention.md` | The retention of compatible paraphrases and, separately, the change of target passed; the next paraphrase after the change was not checked | Active revision of the target, chain S0(A)→B1→B2→fresh-load→B3; 5 outer Train and 25 readouts, a separate request B3 and an independent gold for each stage; the old `Exam().GoldBody` is not reused as the current B; the narrow 9/9 are kept |
| `106-feedback-and-transition-memory-plan-2026-10-30.md` | The content of rejected was used as proof of issuing | Issued-answer provenance; a lawful echoed source and an unlawful substitution of the source are distinguished; the presence of the adapter is separated from the producer |
| `62-supervised-framing-and-learning-readout.md` | The test reader was taken for the product one; hash/manifest was taken for the actual donor | Product callsite, bytes/tokenizer/framing identity, zero new updates in reading a ready state; the stop-policy is separate |
| `20-prompt-domain-e2e.md` | An existing coordinator/API meant a working end-to-end leg | Named producer/caller/learner/state/consumer/restore; the existing decision `00.Core` is kept; concrete dependencies and blockers |
| `P36-incremental-router.md` | Any Train method was considered an addition; a local repair was carried over to all routers | Replace/append/merge as an explicit contract; the accumulated dataset at the caller, the next lesson and restore, without making FIX-RET universal |
| `P37-empty-router-query.md` | A historical defect was assigned for correction again in an already corrected source | Reconciliation of the current guards and of the actual consumer; an empty request and zero overlap are separate; native UNRUN does not turn into PASS |
| `P48-weighting-curriculum.md` | A NaN readout was taken for a negative result of the curriculum; equal answers were not linked with the ceiling | Numerical validity, an independent gradient oracle, TRAIN/EXAM overlap, the ceiling of the available input, an honest non-discriminating A/B |
| `P49-probe-warm-start.md` | EXAM was considered independent because of its name; old_only replaced the whole retention; finiteness was recorded but did not take part in the machine verdict | Recomputation of 64 matches, +1/8 kept, 4/4 overlap, 6/6→3/6 of the old rows, price 600setup; finiteness of the states/readouts of **both** arms governs `learningValidity`; NaN/Inf in one arm gives the hypothesis OPEN even if the second arm succeeds |
| `P50-graph-dependencies.md` | A separate experimental reader meant a native product restore | Separate memory types/loading API/regular consumer; the local effect 2/4→4/4 is kept |
| README/registries of both sides | The top NEXT is outdated; RESULT_RECORDED or ROOT_ACCEPT in the text became a global PASS | Dated snapshot, 124/131 inventory, separate axes of completion and a direct link to the open remainder |
| Planning `2026-10-30-P42-P52-TRANSFER-EVIDENCE.md` | The old crosswalk was used as evidence of a later core | Slices of both repos and links to the current clarifications; do not rewrite the historical attempt |

## Prevention for the other cards

Each applicable card must answer the questions below with its own content. Inserting the general phrase «maintain quality» does not replace an answer.

1. **Where will the result become observable?** Name the real input, the recipient, the state write and the consumer. A correct label without a correct final answer closes only the label. A correct FlowRef without a correct PlanText does not close the plan.
2. **Which defect will the negative example detect?** For the correction of the admission/cap order: a fit candidate after several unfit ones; for UTF-8: a boundary inside a multibyte character; for a shifted window: exactly the window boundary and one token more; for a metadata carrier: a one-off sequence and a wrong type. The control must break the promised mechanism, not only expose the absence of a method.
3. **What will happen on the next action?** Add, correct, repeat, continue after restore. Describe the replace/append behaviour, the target conflict, dedup and the active revision separately. Do not extend each local card to the whole platform.
4. **What counts as the same state?** Besides the weights: tokenizer, RNG, indices, dictionaries, schema, learner/receiver identity and version, if they determine the answer. A copy of an object and a fresh load from disk are different proofs.
5. **Can this result be obtained without the mechanism under study?** Constant/majority baseline, zero overlap of features, a constant projection, identical candidates and target leakage. Check the actual input of the model, not the names of variables.
6. **What does EXAM mean?** Check the overlap with TRAIN item by item, by input and target, and by family/project when there is a corresponding promise. Exact recall is useful and must be named directly. Generalization needs an independent set and an oracle recorded in advance.
7. **Was the training stage executed numerically and operationally?** Attempted/completed updates, state change, finite guard, terminal outcome. The finiteness of each participating arm must govern the validity of the comparison, not only be printed in the report. NaN means a numerical failure of training that has already started; zero updates is a separate outcome; an unmeasured resource is not zero. The negative control damages only one arm while the second one succeeds.
8. **Where does the expected value come from?** An independent contract/data/mathematical oracle. The actual of a previous run does not become gold automatically. Any repair of a test explains why the test or the implementation was wrong.
9. **Can the result be read in a new process?** Name the API and the payload; Train during readback equals zero; normalising the gold does not restore a missing learned state. Reflection in the experiment is not presented as a native import.
10. **Can the next run destroy the proof?** The input artifacts are immutable, the output root is unique, publication is separated from computation, the sources and the build are tied to the attempt.

## How the executor prompt is strengthened

Instead of «implement the card, run the tests, get green», the task must contain independent fields:

> The problem and the observable effect. The checked source and the state of the existing acceptance. The concrete owner and call site. The data and an independent oracle. Positive/negative and the next step of the lifecycle. Allowed changes and product decisions that are still open. The full budget and output root. A named set of checks and the criterion of the terminal outcome. What must not be claimed on the basis of the result obtained.

A task to audit documents contains no hidden permission for a new Train. A task for an assigned code repair includes the necessary local checks and the correction of a fixture under an independent contract; the executor does not stop to ask for repeated permission for each such step. If the current code is already corrected, the executor keeps the accepted area and checks only the open remainder.

## Applied principles of the skills

The table lists the principles used and their sources; it does not mean that every large file was read in full or that the whole catalogue was loaded. The exact scope of reading of the independent part, including the partial reading of `test-integrity` and the large documents that were received but not read completely, is stated in `experiment-review.md`, §7. A principle of a skill does not replace proof that its checks were executed.

| Area | Project sources | Use in this delivery |
|---|---|---|
| Architecture | `human-readable-architecture-audit`, `architectural-decision-testing`, `learning-path-audit` | Causal chain and the limits of the consumer, active target, the existing decision on the place of the contracts; do not declare an API a working product path |
| Planning and checking | `plan-self-validation`, `task-slice-golden-rule`, `plan-execution-feedback` | Separate open remainders, dependencies and budgets; history kept; the action is not replaced by a single status record |
| Code | `code-examination`, `claim-verification` | Symbol and branching read; blob checked; a conclusion from the code is not called a performed test |
| Experiments | `experiment-design`, `improvement-measurement`, `score-interpretation` | The corrected derivative is separated from the factor; overlap, ceiling and gained/lost; percent and p.p. are distinguished |
| QA / automation / debug | `qa-session-type`, `test-integrity`, `test-failure-triage` | TRX analysed by names and stack; the receipts writer is included in the tested boundary; native UNRUN is explicitly kept |
| Prompts | `prompt-patch-authoring` | The cause of the error is turned into a concrete executable condition, with a positive and a negative example |
| Communication | `human-communication-GLOSSARY`, human-readable audit | Training topic, mechanism, recipient and measurement are distinguished; conclusions are expressed through the user result |

General examples from the skills are not a permission to add arbitrary data, APIs, new models or an all-embracing training programme. The required depth is set by the concrete defect and the promise of the card.
