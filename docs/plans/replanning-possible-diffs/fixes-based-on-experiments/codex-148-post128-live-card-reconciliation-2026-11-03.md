# Correction of the executor context after receiving the P128 audit

Date: 3 November 2026. Order: analyse the published audit and correct the cards of experiments and of transfers, including similar cases, and resolve the local conflict. The product algorithm, runner, tests, data and weights were not changed by this work; no new scientific attempts are assigned. The current addition is [48](../experimets/codex-48-post128-executor-verification-2026-11-03.md).

## Checked sources and the new delta

`git fetch origin` was run for both repositories. Core: `abf83ee797b`, including the audit `94423d92f01`, the queue clarification `739e510b4d4` and the result of Q129. Planning: local `da569d7c40`, origin `33186b6bed`, common ancestor `95f992c1b2`. At the start there was no unfinished merge; the assigned merge reproduced the README conflict. Both added entries and the local corrections of P125 were preserved; the historical numbers of the audit are separated from the current queue. Commit/push are confirmed separately by the actual Git result, not by this text.

The main [audit 145](codex-145-post128-transfer-and-experiment-audit-2026-11-03.md), [plan 146](codex-146-post128-addressed-repair-plan-2026-11-03.md) and [map 147](codex-147-post128-card-coverage-2026-11-03.md) are not declared a new independent audit of all experiments. What was checked is precisely the contradictions of the current tasks and the addressed primary sources below.

| Finding in the context | Checked evidence | Correction made |
|---|---|---|
| Q129 was still called not launched, and Say-only a current defect | [Run-Experiment.ps1](../../../../experiments-v2/RP01-MICRO/P12901/Run-Experiment.ps1):70/81, [terminal-shell](../../../../experiments-v2/RP01-MICRO/P12901/results-01/terminal-shell.json), [report](../../../../experiments-v2/RP01-MICRO/P12901/results-01/report.md); the index already has 129/131 | The card, handover, registry and planning README were made consistent. What was executed is not assigned again; the transfer HOLD is preserved |
| The common contract required changing execution/validity/hypothesis/exit at the same time | The former row 23 of [03-test-and-execution-contract](03-test-and-execution-contract.md) contradicted the separation of the three results in 146 | The contradicting row was replaced; 48 defines three types of check and each one's own result |
| The helper pairs did not check the negative third verifier exit through the real external path | [Check-Exit.ps1](../../../../experiments-v2/RP01-MICRO/P12901/Check-Exit.ps1), [Exit-Pair.ps1](../../../../experiments-v2/RP01-MICRO/P12901/Exit-Pair.ps1), [four results](../../../../experiments-v2/RP01-MICRO/P12901/checks-exit-01/results.json); SavedEvidence.Run accepts the expected mutants inside a successful verifier | The future QA was clarified: 0/0/9 and a negative saved input through the real verifier-process/entrypoint, separately from the helper, without PRIMARY |
| A saved-only repeat could overwrite history | [SavedEvidence.cs](../../../../experiments-v2/RP01-MICRO/P12901/SavedEvidence.cs):29 reads Evidence.Root, line 54 writes validation.json there | Separate input/output, hashes before/after and a ban on the former writer for the historical root were specified. Until a safe seam is added: reading files, not an invented launch |
| The control with the string "NaN" did not reach the numerical guard | SavedEvidence.cs:50 sets the string; 119 reads a double; 120 checks finite. [validation.json](../../../../experiments-v2/RP01-MICRO/P12901/results-01/validation.json):79–84 contains the refusal String→Double | The existing refusal was recognised as a type check; the numerical branch remains separate QA. Raw/validation were not rewritten |

The last three rows are limits of the sufficiency of the check, not a claim that the successful saved Q129 was unsuccessful. No new runtime pass was performed here. The current procedure of Q129 and its results are not annulled.

## Addressed propagation to other cards

The corrections are in the live cards themselves and in the handed-over additions, not only in this report. In total 12 experimental cards: Q129 and 11 neighbouring ones. Six transfer documents: 03, 16, 28, 132, 135, 146; separately QA46, two indexes and the handover. In planning, two project documents and the README were supplemented; the 10 corrections of the former author received from origin are not counted as new corrections of this session.

| Family and its own limit | Current files |
|---|---|
| Q129: executed experiment, typed guard, third exit, writable verifier root | [HELDOUT-ADMISSION-ATOMICITY-01](../experimets/cards/HELDOUT-ADMISSION-ATOMICITY-01.md) |
| Saved state and answer; downstream comparer after Load | [P25](../experimets/cards/P25-cold-restore.md), [P128](../experimets/cards/PHRASE-COVERAGE-CAP-01.md) |
| Accuracy, negative scientific outcome and completeness of the report | [P119](../experimets/cards/P119-learning-dynamics.md), [P124](../experimets/cards/P124-p3-fixed-discriminator-contract.md), [P126](../experimets/cards/SAVED-STATE-PANEL-0407-01.md) |
| Independent expected value, lawful repeated rows, actual mutable owner | [P112](../experimets/cards/P112-family-disjoint-evaluation.md), [P121](../experimets/cards/P121-project-adapter-selection.md), [transfer 132](codex-132-p112-material-lineage-transfer-2026-11-02.md) |
| Reaching the numerical predicate and the actual critic consumer | [P123](../experimets/cards/P123-design-conversion-critic-evidence.md) |
| Similar earlier cards: real token payload, replay consumption and losses by IDs | [DPO-TOKENIZER-SNAPSHOT](../experimets/cards/DPO-TOKENIZER-SNAPSHOT-01.md), [P15](../experimets/cards/P15-retention-replay.md), [P24](../experimets/cards/P24-replay-selection.md), [FIX-TS28](28-dpo-tokenizer-snapshot.md), [FIX-N63R16](16-replay-domain-retention.md). Their transfer bans/limits are preserved |
| Common acceptance process and the existing owners of the queue | [03](03-test-and-execution-contract.md), [135](codex-135-post113-addressed-repair-plan-2026-11-02.md), [146](codex-146-post128-addressed-repair-plan-2026-11-03.md), [QA46](../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md) |

## Check and limits

The independent researcher `/root/post128_card_review` returned five addressed remarks with code/saved JSON and proposed texts; the parent re-read the named passages before making changes. This is a separate review of documents/sources, not a native acceptance. The check of links, of the diff and of the immutability of the Q rows concerns editorial integrity, not the quality of training.

After the delta was made, the same checker separately reviewed the changed instructions: HOLD and the assigned full suite were preserved; its remarks about the «contract defect» and about moving to the next ID only inside an already assigned program were corrected. The parent's machine check established: the 131 rows of the main Q table did not change; in 11 neighbouring cards the original text is fully preserved after removing the single new insertion; 89 new/changed local links of core and 28 of planning have existing targets; there are no conflict markers, `git diff --check` of both repositories ended with 0. This is a check of file targets, not of all possible anchors, and not proof that the model executes the instructions. The planning number includes the received origin delta.

The full text of 12 large canonical agent/skill sources was freshly loaded into context-mode; indexing and targeted extraction are not called a full re-reading for meaning. Read directly in full were the local AGENTS, RTK, human-communication-GLOSSARY, prompt-patch-authoring, qa-session-type, test-failure-triage and systematic-debugging; the other applicable instructions were checked in a targeted way. This limitation of the reading coverage is explicitly kept; no full reload of the stack is claimed here.

The saved Q129 data and code were read, but no new build/test/Train/Flow/Load were run. Not claimed: a full green test set, a fresh runtime acceptance of the corrected instructions or the readiness of Q129 for transfer. For the assigned executors, build/discovery/tests and a justified edit of tests are included in QA46/48, without inheriting the documentary ban.
