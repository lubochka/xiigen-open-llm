# After P131: which cards were strengthened and which repetition of an error they prevent

Date: 3 November 2026. Ground: [audit 149](codex-149-post131-transfer-and-experiment-audit-2026-11-03.md) and [addressed plan 150](codex-150-post131-addressed-repair-plan-2026-11-03.md). The executor's acceptance: [contract 49](../experimets/codex-49-post131-output-binding-and-test-coverage-2026-11-03.md). Checked source revision: core `b27783593745ffac8e74e81f917539717cd33615`, planning `9aef94e0aa02f462141ffb82331eccb96da282a5`.

**Scope of the delta:** 13 experimental cards, one transfer card 35, four existing common documents of acceptance/proof/repair, four core navigation entries and two planning documents. The new 149/150/151/49 combine the conclusions, the plan and the contract. This is addressed prevention for the identified causes, not 13 newly found defects or a repeated audit of all 131 experiments.

## 1. The cards themselves and the handed-over tasks

In all 13 cards the current block and the copyable prompt were updated, or an explicit copyable delta was added. For Q130 precisely the current wrong future status was changed; the historical passport is marked as history. In P129 the already outdated NEXT Q130/Q131 was withdrawn; in P131 the current RESULT_RECORDED/saved-only entry was singled out. Training sources, gold, budget, paid attempts and raw answers are preserved.

| Card | Named check | Clarification | Current prompt |
|---|---|---|---|
| [KNN-ORDER-PERMUTATION-01](../experimets/cards/KNN-ORDER-PERMUTATION-01.md) | `POST131-P127-ORDERED-CONTROL` | Confirmed weakness: route names were compared; correspondence with the full steps and, separately, with the exact C targets was added. | The existing one was supplemented |
| [P16-semantic-order-roles](../experimets/cards/P16-semantic-order-roles.md) | `POST131-P16-ORDERED-PAYLOAD` | The full ordered roles are bound to the actual answer; a short label is not enough. | A copyable delta was added |
| [P45-learned-reordering](../experimets/cards/P45-learned-reordering.md) | `POST131-P45-REORDER-BINDING` | The full result of the permutation that was really reached is checked; an early return is not hidden. | A copyable delta was added |
| [P97-learned-graph-order](../experimets/cards/P97-learned-graph-order.md) | `POST131-P97-TRACE-SINK-BINDING` | The trained order is bound to the edges, the execution log and the final result of the graph. | A copyable delta was added |
| [P105-frozen-reference](../experimets/cards/P105-frozen-reference.md) | `POST131-P105-STATE-AND-OBSERVATION` | The actual state of the reference, the right of the recipient to change and the source of the observed answer are separated. | The existing one was supplemented |
| [SAVED-STATE-PANEL-0407-01](../experimets/cards/SAVED-STATE-PANEL-0407-01.md) | `POST131-P126-TF-SOURCE` | The teacher-forced token score keeps its meaning; generation is not claimed when generate_calls=0. | The existing one was supplemented |
| [P25-cold-restore](../experimets/cards/P25-cold-restore.md) | `POST131-P25-NATIVE-READER-BINDING` | Two derived reports are matched with the available native answers; the equality of their lengths does not replace the source. | The existing one was supplemented |
| [METHOD-KNN-TARGET-SCOPE-01](../experimets/cards/METHOD-KNN-TARGET-SCOPE-01.md) | `POST131-METHOD-NATIVE-TARGET-BINDING` | Source/symbol/span, the actual KindBag and the existing native Predict form a checkable chain. | A copyable delta was added |
| [METHOD-KNN-SCOPED-EXPRESSION-TARGET-01](../experimets/cards/METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md) | `POST131-Q130-RECORDED-DELTA` | The current status of the already performed ST01 was corrected, the expense and HOLD were kept, and the passport is marked historical. | The existing one was supplemented |
| [WIKI-MARGIN-BALANCED-01](../experimets/cards/WIKI-MARGIN-BALANCED-01.md) | `POST131-WIKI-EXACT-ROUTE-CONTROL` | The exact assigned class and payload are checked separately from any change of the label and of the number of refusals. | A copyable delta was added |
| [PHRASE-COVERAGE-CAP-01](../experimets/cards/PHRASE-COVERAGE-CAP-01.md) | `POST131-P128-COMPOSER-READER-SOURCE` | The separate sources copied composer, ordinary reader and live planner are kept; their indicators do not replace one another. | The existing one was supplemented |
| [P131-negation-training-contrast](../experimets/cards/P131-negation-training-contrast.md) | `NATIVE_OUTPUT_BINDING` | 128 original raw/native matches; a mandatory binding of the full actual and a 16-row mutant. The old producer and the new verifier have different identity/schema. H/X0/4 remain a scientific result. | A new current block and a full prompt |
| [HELDOUT-ADMISSION-ATOMICITY-01](../experimets/cards/HELDOUT-ADMISSION-ATOMICITY-01.md) | `HELDOUT_SYNTAX_TYPED_FINITE` | Syntax does not prove the DTO/finite guard. The immediate failure state is measured before restore; staging atomicity already existed, and the preflight saves unnecessary work. Native binding here is prevention, not a proven bypass. | The outdated current block and prompt were replaced |

The four saved-state cards — P25, P105, SAVED-STATE-PANEL, PHRASE-COVERAGE — additionally received a concrete compatibility rule producer/verifier: the new checker must not require that its DLL has the old producer hash. If provenance of this type applies, the historical bytes/schema are checked separately; the absence of the originals is not closed by a self-reseal. This is a preventive propagation of the dependency found in P131; the presence of a similar defect in these four hosts is not claimed.

In KNN-ORDER, `label_sensitive_c_holds` and its indirect control dependencies `c_substituted_by_b_control_passed`/`corrupted_receipt_control_passed` are named separately: in the new finalizer, scientific success is part of the procedural all-pass neither directly nor through a helper. Integrity controls accept a consistent wrong actual and reject corruption of fields; separate scorer unit controls are labelled synthetic. The exact assigned C target is a metric, while the consistency of route/steps/the existing graph trace is mandatory integrity. The historical status with nine checks is kept. An honest consistent wrong answer does not turn into INVALID.

## 2. Transfer and common contracts

| Changed document | Concrete clarification | What it prevents |
|---|---|---|
| [35-method-knn-target-scope](35-method-knn-target-scope.md) | The recorded ST01; source/symbol/span→target extraction→actual native pair→ordinary Predict; the limit of the old trained targets | A repeat of PRIMARY and passing the experimental extractor off as completed integration |
| [03-test-and-execution-contract](03-test-and-execution-contract.md) | Required FQN/discovery/TRX, guard reachability, raw/native, producer/verifier versions | An incomplete green set and a «positive» control that did not reach the checked branch |
| [04-evidence-and-novelty](04-evidence-and-novelty.md) | Source of actual, full IDs/payload, independent gold, type of metric, provenance of the old TRX | Substitution of the scientific result by a summary, confidence instead of accuracy and mixing of different runs |
| [QA46](../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md) | Broad OR+2classes, four different causes of failures, actual case IDs and the real outer exit | Replacing expected values to fit a product defect, missed tests and a fake native PASS |
| [Plan 146](codex-146-post128-addressed-repair-plan-2026-11-03.md) | The current filter command itself and the copied prompt were corrected; delta 150/49 | A competing old work order that again does not execute the needed three tests |
| [New executor49](../experimets/codex-49-post131-output-binding-and-test-coverage-2026-11-03.md) | Six exact FQNs, commands and outcome mapping; P127/P131 controls; versioned reanalysis | Different interpretations of one new requirement in neighbouring cards |

The two wrong expected values are assigned to the tests according to 105; the unreachable fixture to a setup repair; rows[0] to a product resolver repair. There is no general replacement of assertions. The mandatory set of six FQNs keeps the whole ExperimentFixes family and does not cancel the candidate/Q01 tests.

## 3. Two repositories and two different queues

In core the [transfer README](README.md), the [registry](01-registry.md#executor-next), the [experiment README](../experimets/00-README.md) and the [index](../experimets/cards/00-execution-index.md#experiment-next) were updated. The main Q rows do not change: 131 unique, 131 RESULT_RECORDED. The experiment queue has no unrecorded NEXT. The transfer queue keeps Q01/135-R01-CONCURRENCY→Q02→Q03→Q06, Q04 is suspended, Q05 depends on it. A direct assignment by the user has priority.

In planning, the [new POST131 review](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/codex-2026-11-03-POST131-TRANSFER-AND-EXPERIMENT-AUDIT.md) and a top link in the [README](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/README.md) were added. The historical POST128 documents and their source pins were not overwritten. Planning does not create its own queue next to the canonical core.

## 4. A check of the documentary delta

The list of changed files and their identities is in the [evidence](../../../../experiments-v2/_audits/post131-2026-11-03/README.md). Checked: the original Git blob hashes; the preservation of the Q rows; the existence of the new link targets; the absence of a change of product/test/experiment-source/raw/checkpoint; the preservation of historical passports; the correspondence of each card's own current block and copied prompt. The new insertions pass parent review and an addressed independent check, without fictitious 30/50 passes.

An independent review of the original plan found a real unexecutable dependency of the P131 producer/verifier identity and a wrong store name; both are corrected. An additional review pointed to the concrete old mandatory scientific gate of P127; its reclassification is now named directly. The evidence keeps the original remarks and the later check of the corrected candidate; the early NEEDS_FIX is not erased and does not count as an automatic PASS.

The check of documents does not replace the build and native acceptance. In this host .NET/PowerShell are absent; the Python rechecks confirm only the named saved data and source-derived counterexamples. The code repair, a fresh TRX and the real verifier exit remain open rows of 150 until they are executed.
