# Rules and historical pointers for the audit of 11 November 2026

## Limit of this intermediate step

The attached text and the ZIP directories were examined, and the applicable short skills from `01-all-skills.zip` were read. This is a map of the inputs for the audit, not a confirmation of the current code. The current SHA of both branches must be pinned by the main auditor; archive numbers and commit titles are not counted as the result of a new check.

## Attachment

Source: `upload/Pasted text(20261111-203636).txt`. All substantive lines were read. The attachment contains commit titles of 9–10 November and relative time stamps, without SHAs, diffs and run results. A title «accepted» requires matching with the real commit, code and receipt.

The following groups of claims are especially important:

| Lines of the attachment | What to re-check |
|---|---|
| 2, 504 | Which board of eight findings exactly was being closed: the early audit of 9 November and the late audit of the same day are separate documents |
| 50, 72, 88 | Tie-break through the ordinary facade, sensitivity to mutation, two neighbouring prediction implementations |
| 111, 510 | Both loads check admission before the state changes; three life phases of the reference cache; a rejected call does no superfluous work |
| 151–174 | 6201 binaries are damaged, not 3771; the measured class of corruption does not equal a performed restoration |
| 243 | The panel for row 64 and the difference between unique training addresses and the number of records |
| 259, 300, 356 | Thread-local allocation instead of process-wide; frozen matmul backward; actual reduction of DPO guard allocations |
| 267, 292, 308, 332 | Server-side provenance, provider injection, the order of prohibitions, reachability of the assertion after the input is prepared |
| 340, 364, 396, 404, 434, 518, 526 | Repeated writes into published evidence, coverage of all writers, absence of new changes from two sequential runs |
| 388 | The trained signal really influences the choice of the skill; the Jaccard baseline is not passed off as learning |
| 419, 615, 631 | A correction becomes a lesson; someone else's memory is not changed; fresh-process reading without repeated training |
| 441, 464, 488 | Last-axis/causal contract tests, trained state, RNG/restore, real calls of the updater |
| 448, 456 | P49 warm start: arms separately; the former attributed speed is withdrawn |
| 472 | P48: the model does not see the distinguishing factor; the negative conclusion of the panel does not equal a universal ban on weighting |
| 496 | P58: the lesson is obtained without a counterexample; rejected does not take part in the trained ordinary consumer |
| 534 | P52: annotation influences the training address, but an influence on the user answer is not proven |
| 607, 623 | P50: an advantage over a constant degenerate answer, not over a working heuristic |
| 591, 599 | New owner rules: cards and the user's word rank above agent files; full reading; tests and proofs must not be deleted |

## Archives

| Archive | Files (without directory entries) | Total uncompressed bytes | Applicability |
|---|---:|---:|---|
| `01-all-skills.zip` | 166 | 412340 | Short adapted LlmFromScratch skills; a useful map, but the April–May state is clearly outdated |
| `02-session-docs-updated-2026-05-14.zip` | 15 | 176826 | LLM session/teaching documents of May; the full inventory was read, the content has not been applied for now |
| `04-session-start-and-skills.zip` | 573 | 5923639 | Extensive original XIIGEN skills, much NestJS/.NET product governance; do not carry them over automatically to the LLM |

The separate `03-WHAT-TO-DO-WHAT-NOT-TO-DO-XIIGEN-v2.md` belongs to the XIIGen Lite/Enterprise flow products. It does not replace the rules of `llm_mvp_core`/`xiigen-planning` named by the user.

## Applicable skills from ZIP 01 read in full

The paths inside the archive have the prefix `all-skills/`.

- Management: `SESSION-START-PROMPT.md`, `HOW-TO-USE-SKILLS.md`, `agent-constitution-SKILL.md`, `no-product-decisions-SKILL.md`, `dev-safety-SKILL.md`, `BEHAVIORAL-CORRECTIONS-REGISTRY.md`, `document-hierarchy-SKILL.md`, `infrastructure-discovery-SKILL.md`.
- Architecture and plan: `architect-behavior-classifier-SKILL.md`, `architectural-decision-capture-SKILL.md`, `plan-review-SKILL.md`, `plan-self-validation-SKILL.md`, `planning-session-startup-SKILL.md`.
- Code and audit: `audit-protocol-SKILL.md`, `code-examination-SKILL.md`, `generated-code-review-SKILL.md`, `capability-measurement-SKILL.md`.
- Checks and diagnostics: `test-integrity-SKILL.md`, `three-level-verification-SKILL.md`, `qa-session-type-SKILL.md`, `qa-user-journey-SKILL.md`, `qa-data-flow-integrity-SKILL.md`, `test-failure-triage-SKILL.md`, `systematic-debugging-SKILL.md`, `debug-session-SKILL.md`, `mental-debug-SKILL.md`, `verification-before-completion-SKILL.md`, `self-verification-SKILL.md`.
- Experiments: `promptops-cycle-SKILL.md`, `dpo-triples-to-experiment-pairs-SKILL.md`, `experiment-data-integrity-SKILL.md`, `learning-signal-capture-SKILL.md`, `improvement-measurement-SKILL.md`, `score-interpretation-SKILL.md`, `learning-loop-closure-SKILL.md`, `adaptation-map-SKILL.md`, `output-skepticism-SKILL.md`.
- Communication: `human-language-gate-SKILL.md`.

## What from the skills governs this audit

1. First read the specific owner and the call chain, then formulate a checkable hypothesis and compare it with the tests. The card must have the existing path, the signature, the ordinary caller, the specific result and the exact failure scenario.
2. A green test does not prove that the branch is reached. A transfer needs sensitivity to the removal/mutation of the transfer and a preserved negative control. Guard stacking, wrong input preparation and a full mock chain are singled out separately.
3. For a multi-link chain, trace the actual field between the stages. The presence of a parameter in a DTO does not prove its consumption; a change of internal memory does not prove an influence on the ordinary answer.
4. The number of tests, the number of files and someone else's mark «accepted» do not replace an observable delta and our own run. Explicitly separate code that was read, a historical native run, a new native run and an independent recount.
5. Check the result of an experiment against its own baseline/enhanced, panel and direction of the metric. After the algorithm is mended, determine the window of contaminated experiments and only then assign a rerun.
6. Keep negative results, the origin of attempts and an addressed journal of hypotheses. An edit of the plan is not an execution of the plan.
7. The corrected plan must provide for a check of the completeness of the goal, of the existence of paths and test filters, of live counts, of architectural limits and of the self-sufficiency of the order.
8. Accompany technical abbreviations in an explanation with a human name; start a report with the detected effect and with what proves it.

## Archive statements that must not be taken as the current state

- `499 passing`, `E51 next`, `1 pre-existing RulesFileParser failure` are May numbers, not the present baseline.
- `promptops-cycle-SKILL.md` requires delta ≥0.20, which contradicts the owner's stated criterion of any measured useful improvement. The gate of the specific current card and the user's rule rank above the archive threshold.
- `learning-loop-closure` describes `38.ContinuousLearning` as future, which must be reconciled with the live tree, not copied.
- `SESSION-START-PROMPT` requires an initial stop and additional confirmations; the current user has already ordered the audit, the plan and the strengthening of the cards. This archive formal step is not a ground for stopping authorised work.
- The old `dev-safety` records at the same time the admissibility of one old failure and an absolute zero. Do not inherit this contradiction; give the actual current composition of the run.
- There is no separate `experiment-design-SKILL.md` in ZIP01, although the index refers to it. The current file from the `docs/skills` repository is required.

## The previous checkpoint that was found

Directory:

`/workspace/scratch/51fc687326af/audit_work/delivery/XIIGEN-experiment-transfer-audit-2026-11-09/`

Next to it is a ZIP of the same name. Inside: full versions of `repositories/core` and `repositories/planning`, patches, reproduction, source-review, README. Main report:

`repositories/core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-09-late/audit.md`

Slice according to the README: core `31612135c97e15be64e1b2a4a21efd3ffd58e443`, planning `b6fd49de851432389df834744a245d970ec57cf6`, late delta `9687b9cf4e55aef36e86c614b7b2aeaefdf9a355`. Accounting of 124 work IDs and 131 Q rows; a deep re-evaluation of five experiments P48/P49/P50/P52/P58; there were no native runs by the auditor themselves at that time.

The former late plan contained eight addressed works: protect the evidence writers; correct the admission of typed annotation before mutation; separate parser/contrast/quality; provenance of the actual correction; a genuine rejected consumer; the active revision of the target; reconcile the unclipped loss and the gradient; close only the specific lifecycle/resource remainders of accepted transfers. Each row must be reconciled with the current commit: these are historical conclusions, not newly confirmed defects.

## Addition: current rules from verified blob copies

The parent confirmed that the Git blobs for `/workspace/scratch/ae63a457d7be/repos/llm_mvp_core/AGENTS.md` (`29f2c0bddf72aa5ac8161ea37a9d716191b59dd8`) and `CLAUDE.md` (`ff02466f37dcaff42a5beac1815f4f52bd17ce8b`) match core `009bf226174441fa0fbf0336e74ad2f2b7174d92`.

This working agent read the applicable full sections: AGENTS lines 1–282, 938–1091, 1113–1461, 1648–1869, 3666–4049, 4204–4339, 6051–6117; CLAUDE lines 876–897, 1091–1133, 1290–1667, 2406–2480, 3841–3926. A full reading of 8711+4379 lines is not claimed; the files were not edited.

The influence of the present rules on the audit:

- AGENTS 938–942: audit/QA requires a real build of the affected projects, discovery and checks on the final source; the word «audit» by itself does not make the task read-only. Contracts `experimets/45-learning-claim-and-native-acceptance-contract-2026-11-03.md` and `46-qa-execution-test-repair-and-fresh-results-2026-11-03.md` are mandatory. A justified adaptation of a test to an already approved contract is part of the order; the expected value must not be fitted to the defect.
- AGENTS 3666–3692 and CLAUDE 1353–1389: a full reading is required before a specific file is changed. Reading without a change must not be turned into independent «check passes»; an applicable working conclusion is needed.
- AGENTS 1044–1091: a repeated request requires new work. The old package is the starting basis. Implementation is proven by the chain of the ordinary call, the source and checks; invariants are read before the tests are evaluated. The parent personally reads the actual result after the independent review.
- AGENTS 6051–6117: exact memory, weighted nearest neighbour, held-out generalization and fallback are shown separately. `no_replay` compares sets of identifiers of one type. Literal flags do not replace observation of the path.
- CLAUDE 1437–1525: a trainable mechanism must have an owner in the allowed `ILearningMachine/ILogicalOrchestrator/ILogicalFlow/ILogicalUnit` hierarchy, a real typed state and the checkpoint/read/continue path. The general words «wrap in a unit» do not give a ready architectural decision.
- CLAUDE 1526–1667: a repair is described in human language with specific methods, the algorithm, data and distinguishing examples; schemas and a ledger by themselves do not equal the result. Neighbouring areas are checked for leakage, confidence, fallback and false export/accuracy claims.
- AGENTS 206–282: weights/training sets are product artefacts. An LFS pointer without a backing object does not prove saved weights; hashes/manifests without a regular load do not prove that it works.
- CLAUDE 876–897 and AGENTS 1238–1312: what a standing requirement has already decided must not be returned to the owner as a question. A technical route with a safe reversible decision belongs to architectural work.
- CLAUDE 3841–3926: the main task «audit and plan» remains analysis/a plan; meta-rules do not automatically extend it to the full introduction of all future corrections. Product acceptance, a documentary result and publication are distinguished.

The local limits on the number/role of subagents and the large historical pass chains were read as project rules. They are not applied against the higher-priority current developer instructions and do not serve as a ground to invent 30/50 passes for this audit.

## A fresher checkpoint of 10 November

The main report `/workspace/scratch/da0e73f25a91/deliverables/XIIGEN_Audit_2026-11-10.md` (overlapping outputs restored the middle of the initially truncated tool output) and `XIIGEN_Card_Strengthening_2026-11-10.md` were read in full.

The final base is core `998304d9857cef3cafdd17d0d131867d359ef066`, planning `04ae31e9232d7c8763bd393a36fc163ac2fd0149`. An important property: **the 13 strengthenings (8 core, 5 planning) are presented as texts/patches and explicitly called unpublished into the source branches**. They must not be counted as already installed on the current HEAD without a comparison.

### What had already been withdrawn or narrowed on 10 November

| Old claim | State at the final slice of 10 November | What to check now |
|---|---|---|
| There is no common evidence sink | The sink already existed; the remainder is the untracked existing directory, non-atomic ownership and external TRX | Do not propose to create the sink anew; check the full attempt lifecycle and the new correction of the writers |
| The numerical validator of P48 does not take Infinity into account | Already corrected; raw TRX 7/7, mutation 3/7 and 5/7, restore 7/7 | Do not reopen the numerical defect without a new fact; check the terminal and the scientific scope separately |
| Two old baseline failures are still defects of the current code | Both were code-fixed; the author claimed the late 4/4 and 100/100 | Find the raw late receipts/check the current versions; do not count the old red TRX as a present red |
| Learned skill routing is absent | Connected in SkillRetriever and AdaptiveLogicalOrchestrator | What remained then was the whole chain learned result→metadata→consumer→selected body, not the absence of production code |
| The P52 builder uses rejected tags | The builder already uses VerifiedRuleTags | Do not repeat a repair already done; separately the address metric and the ordinary answer |
| The whole binary classification was executed anew by the audit | Only 16 tables were independently recounted: 6201 unique paths, 622840 removed bytes | Do not pass off the table reconciliation as a byte-level check of all pairs or as a restoration |
| 124 transfer work IDs contradict the 53 of the queue | Different counting units: work anchors and qualified executable rows | First determine the denominator, then compare the states |

### Hypotheses open on 10 November that require a current review

- The current target of PromptFlow: the history of A hinders the accumulation of B1/B2 and can bring back the old body.
- Provenance correction: the string inequality admits an arbitrary string and rejects a real echo.
- Probe loss/gradient: clipped loss versus `p−y` at saturation; the backward ordering is already correct.
- In P52/0002 and P58/0002, cold=0 is wrongly labelled the constant ceiling; the refutation of P52 quoted a different attempt0001.
- Three writers claimed `2/2` before the terminal (P48/P52/P58); P49 wrote success before the tail of assertions.
- P54: the fraction of about 3.3% was mixed from unequal measurements, a lower estimate does not give an upper guarantee <5%; the historical 20/20 from a modified working copy did not equal the published HEAD.
- The Q31 frozen broadcast map was already present in the code while the registry still said «not implemented».

A separate group P48/P49/P50/P52/P58 was deeply recounted from the saved data; the remaining 131 Q rows were inventoried. No new native run was executed by the audit of 10 November itself. These limitations must be kept when the past package is used as a source.

## State of this working package

`subagent_id_or_NONE: /root/rules_and_history`

`subagent_identity_self_check: spawned_worker=true; used_NONE=false; parent_must_reconcile=true`

This working agent did not start nested agents. `skill_load_status`: the archive skills above were read; the present AGENTS/CLAUDE were read in the explicitly named applicable sections; the current `docs/skills` are still being materialised by the parent and are not counted as read by this worker. This package is an investigation of rules/history, not an independent product acceptance.
