# After the P131 audit: remove the false stop and make the check executable

3 November 2026. This is a correction of the current instructions and cards, not the execution of product transfers and not a new experiment.

**The executor's next action is not changed:** take the assigned work from the [single transfer queue](01-registry.md#executor-next). At the checked slice Q01 /135-R01-CONCURRENCY remains first. P127/P131 are recorded experiments with addressed remainders of checking, not a permission to repeat training. The [experimental queue](../experimets/cards/00-execution-index.md#experiment-next) contains 131 RESULT_RECORDED; no new PRIMARY is assigned.

## What became clear after reading the new audit

The source package is [audit 149](codex-149-post131-transfer-and-experiment-audit-2026-11-03.md), [repair 150](codex-150-post131-addressed-repair-plan-2026-11-03.md), [coverage 151](codex-151-post131-card-coverage-2026-11-03.md) and [contract 49](../experimets/codex-49-post131-output-binding-and-test-coverage-2026-11-03.md). Their already made corrections are not declared new findings. The local source/docs were checked on core `4ca88a5951c`, planning `eabb34aa26`; the fetch of both origins finished successfully, and the working branches coincided with origin before these edits. Unmerged paths and MERGE_HEAD were absent. The pull shown by the user ended as a fast-forward: there is no new conflict to resolve.

| Remaining error of the task | Why the executor could make a mistake | What is corrected now |
|---|---|---|
| «Missing API/filter/data → HOLD» in 417 live entry blocks | A technical error of the filter was equated with the absence of a scientific set; the executor stops instead of doing the permitted QA | In each such block build/discovery/tests and the repair of filter/fixture/expected according to an independent contract are explicitly allowed; a missing scientific source and a change of requirements are escalated separately. The contradicting wordings of 120 and 03 were also corrected |
| P131 VerifyOnly does not build the DLL | The commands of the common Tests project do not build the experiment checker; one could check an old DLL or mistakenly go back to PRIMARY | In 49§5.1, separate Checks/Probe and host, 14 existing FQNs plus new cases, discovery/TRX and source/DLL identity are assigned. Original producer bytes are kept until Rebuild |
| For P127 it was proposed to accept a consistent replacement of actual as an honest scientific minus | A changed historical report under the old proof is mixed up with a lawful wrong answer of the model | The historical immutable baseline, the corrupted copy and the full synthetic validator fixture have different roles and identities; the last one is not part of the scientific results |
| The P127 finalizer checks an incomplete set | `All()` on the remaining rows does not prove completeness; A-perm/B-perm are not part of the payload check | Exact68 reads and 12 graph keys **for each attempt**, missing/duplicate/extra/empty and permutation-payload controls are assigned |
| The requirement «bind to native» does not take the form of P127 into account | One could produce a second «piece of evidence» from the same summaries and take it for an independent one | It is stated that P127 has no separate native-flow payload; the available reads and A/B traces are checked. Unobserved provenance remains open |

These are five causes in the documents, not five new training measurements. Four clarifications of P127/P131 were returned independently by `/root/post131_context_review`; the parent checked the corresponding fragments of source and made the edits. A full repeated reading of all large AGENTS/CLAUDE/skills is not claimed by this record: the large sources were viewed in a targeted way, and a number of QA/debug/prompt skills were read in full. Therefore this is an addressed repair of the context, not a claim about the full qualification of the whole project.

## Checked primary sources and limited repairs

- `P13101/Run-Experiment.ps1:13,154–170`: VerifyOnly reads `bin/Release/net9.0/NegationExperiment.dll`, requires a ready host and does not build it. `Checks/Checks.csproj` contains separate linked measurement sources and Probe. `Checks/MeasurementChecks.cs` defines 14 Fact tests; this is a source inventory, not a new executed discovery. Assignment: 49§5.1 and 150§5.2; after the future repair, a real build/tests/outer exit are mandatory.
- `P12701/Program.cs:274–307`: A/B/A-perm/B-perm have 16 each, C has four; graph only for A/B × the six-row EXAM. `1175–1183` uses All and excludes the permutation arms. Assignment: 49§6, 150§6, card KNN-ORDER-PERMUTATION-01; the scientific targets and the number of fit are kept.
- `P12701/Program.cs:697–724,459–482`: the native result is turned into ReadOutcome, and AllReads is written into metrics. There is no second native payload in the checked package. A new copy of the summary does not create independent provenance.
- The common old order was found exactly 417 times, once inside each `EXECUTOR-CONTEXT-120`. The [explicit list of paths](evidence/codex-152-live-context-paths.json) records the scope of the replacement: 276 files of the cards directory (including service files), 25 prompt files, 86 files of fixes, 11 files of fixes-based-on-experimentsperiments, 17 experiment contracts and 2 root READMEs. **These are not 417 experiments, completed transfers or independent audits.** The lower passports and raw were not rewritten by this replacement.

## What was transferred to the neighbouring cards

| Card | Concrete protection against a similar error |
|---|---|
| [P52](../experimets/cards/P52-semantic-annotation.md) | Canonical RULE:TENSE=PAST from 105§4.4; the rejected-side negative is kept; namespace/FQN is not derived from the folder |
| [P62](../experimets/cards/P62-signature-monotonicity.md) | The candidate is found before the source floor; an early key miss is not passed off as the work of the threshold |
| [P64](../experimets/cards/P64-tier-postfilter.md) | The unsuitable target really reached eligibility; miss/cap/the next tier are separated |
| [P65](../experimets/cards/P65-history-admission.md) | An early refusal of the receipt does not replace the check of history admission; the positive confirmed contrast is kept |
| [P97](../experimets/cards/P97-learned-graph-order.md) | Corruption of the historical trace/sink and the full synthetic validator control are separated; the card's own keys follow its passport, without the 68/12 of another card |
| [Q127](../experimets/cards/KNN-ORDER-PERMUTATION-01.md) and [Q131](../experimets/cards/P131-negation-training-contrast.md) | The beginning of the card **and the copyable order** were corrected, including the composition of evidence and the preparation of the checker |

The common mechanism is pinned in 03/04/120/49 and plan 150. A link to the new document does not replace these edits. The assignment examples are not new TRAIN/EXAM or a permission to launch an experiment; the positive/negative controls are executed by the already assigned QA/repair worker. STOP/NEXT from the user ends the former order; do not finish it instead of switching.

## What the repair executor must present

1. The named queue ID, the current phase, the actually re-read AGENTS/CLAUDE and the full applicable stack 120. QA-session-type: define the coverage; code-examination/generated-code-review: trace the real caller; test-integrity: check the independence of expected; systematic-debugging/test-failure-triage: establish the cause; bug-to-tests/integration-testing: keep distinguishing controls; prompt-patch-authoring: do not mix WRONG/CORRECT; output-readability/human glossary: explain the result in Russian.
2. For each affected project: a concrete build, sources/DLL, discovery of the expected names and the TRX of the same build. Encoding/compilation/setup/assert are different stages. A failure of a technical command is repaired inside the work order; a disputed change of a requirement is passed to the architect with input/expected/actual/log, not with a request to permit the tests again.
3. For saved reanalysis: unchanged input bytes, a separate new output, the actual verifier and outer exit; Train/Predict/Flow/Load0. The positive package and the addressed corruption differ at the needed boundary. If the producer archive is unavailable or the new checker build is not verified: the exact NOT_PROVEN/UNRUN, without a fictitious PASS.
4. Separately: the reliability of the procedure, the scientific result and the product acceptance. Any measured useful improvement is a success of precisely this metric/profile; the other changes are shown next to it. The documentary repair does not change admission/HOLD for resource deteriorations and does not declare a new gain in accuracy.

Builds, tests, training and the launch of the new verifier were not performed in this documentary work. They remain a mandatory part of the future assigned repair, not forbidden actions of the executor. The statuses of the product implementation are not closed by this document.

## Check of the documents made

- Matching of the 417 paths against HEAD through `git cat-file --batch`: in all 417 the replacement is inside the live block and the old phrase is absent; 407 files differ only by this phrase, another 10 received addressed additions/navigation. This is a check of the delta, not a repeated audit of each experiment.
- The changes of core are limited to documentation: 421 previously tracked files and 2 new ones. Sources of the product, tests, experiment runners, data, checkpoints and results did not change. Q table: 131 rows, 131 unique IDs, 131 RESULT_RECORDED.
- 36 new local links/anchors were checked: no non-existent addresses were found. The four PowerShell blocks of 49 were parsed by the standard syntax parser without execution: syntax errors 0. This is not proof of a successful build or tests.
- `git diff --check` of both repositories ended with exit0. In five explicitly named Markdown paths, where a CR in a new line was counted as trailing whitespace, only that one CR was removed; the other content and other line endings were kept. Binary files were not touched.
- `/root/post131_context_review` checked four addressed conditions and the corrected order of P131. It also read both saved P127 metrics: each has 68 unique reads and 12graphs without missing/extra. Its package is an independent review of documents/source/JSON, not an executed runtime. The parent kept this limit of claims.
