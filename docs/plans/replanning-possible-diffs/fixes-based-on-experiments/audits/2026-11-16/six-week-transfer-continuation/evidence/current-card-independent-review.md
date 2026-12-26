# Independent check of the documentary package M2

Date: 16 November 2026. Checker: a separate read-only reviewer `audit_continuity`.

## The outcome

**There are no blocking remarks. The package is consistent in the checked documentary area.** Mandatory corrections before publication are not required as a result of this review.

**9 changed files: 7 core + 2 planning**, the published M1 report `18-transfer-execution-and-consumers.md` and two JSON proofs were checked. This is a check of the text, the addresses, the queue and the correspondence to the saved sources. It does not mean a new acceptance of algorithms, the completion of Q11 or a check of all 1 272 diffs.

Product slice of the sources: `c9a5723377d55c1dd49c17738b0a4dd06a61437d`; source planning: `01459fc3a13ee2d4b4bade2fb401ab0415b7ab87`. The last update of the introductory paragraph of the registry, which replaced the former pin/count with c9 / 1 272 / 3 commits / 43 files, was taken into account.

## The package that was read

Core:

1. `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/README.md`.
2. `01-registry.md` in the same directory: all changed orders, the Q11 row and the inventory of works.
3. `20-prompt-domain-e2e.md`: the new entry and the current wordings in the body, including §5/§6 on lines 317/321.
4. `14-wiki-routing-taxonomy.md`.
5. `21-sft-optimizer-continuity.md`.
6. `audits/2026-11-16/six-week-transfer-continuation/14-next-small-transfers.md`: the whole current small plan, including A/B/C and the table of later remainders.
7. README of the same audit directory.

Planning:

8. `llm mvp/design to code session/replanning/possibleDifs/README.md`.
9. `llm mvp/design to code session/replanning/possibleDifs/2026-11-16-six-week-transfer-audit.md`: the current results, the table of remaining transfers and the separation of historical task setups.

Ground: `cache/m2-active-cards.diff`, `cache/m2-planning.diff`, the current changed files, M1 report 18, `evidence/current-history-and-execution.json`, `evidence/current-saved-result-review.json`. SHA-256 of the read core diff: `72e1998c8b6ed176a7dfcb5473f2b286f515e27f9150ae15aad8babc46914dee`.

## Results by review questions

| Checked boundary | Conclusion |
|---|---|
| Ordinary host / producer / training gate | Not declared finished. In card 20:9–13,317,321 and plan 14:23–36,44–52, A and C remain: the current admission policy, the real producer, the distinction of absent/valid/invalid, ordinary composition/restore and HTTP/assistant. The plan does not replace the current WT gate with the status `Selected`. |
| What was withdrawn after c9 | The repeated order about confidence was withdrawn; the observed area of the shared restore is kept. This corresponds to the final saved results. The documents contain no conclusion that confidence closes the subject verdict or the ordinary lifecycle. |
| Same-call verdict | Stays inside C, not a separate campaign. Card 20:11–13,317,321; plan 14:40–50; planning summary:13,29 require keeping the actual answer of the wrapper and comparing `RecipientVerdictMetricKey` on the existing read: **0 new lessons / 0 additional requests**. |
| Q63 and Q04 | Wiki is correctly labelled **Q63 / FIX-WT / card 14**, SFT continuity **Q04 / FIX-MC / card 21**. Plan 14:64 corrects the wrong row itself. Both registry rows are completely unchanged compared with the original; HOLD/admission conditions are not lifted. The static Wiki transition is not assigned again. |
| Registry of works | Before and after: **124 unique work anchors**, one and the same order, nothing added/deleted. In addition, all 124 first cells of the work rows match: queue ID, work ID, title and card link are not rearranged. |
| Minimal scope of future execution | No new scientific experiments, coverage percentages or a mandatory broad matrix were added. Q60 keeps the three former pairs, the two former reads and one distinguishing read. A: two new refusals without lessons. In C: reuse of the ready state, one familiar answer and the former deferred observation; the conditional minimal preparation stays only for the case that there is no compatible fixture. |
| Negative consumer/state conclusions | Transferred without extension: the absence of a confirmed new error in the named paths is not presented as proven soundness of the whole module. SmartSkills support KNN is not equated with a loss of choice; the exact Translation correction is not equated with full cross-language isolation of the common fallback. |
| Core ↔ planning | The current pin, 1 272, the delta 3/43, the absence of product changes in the last delta, Q60 first, the remainder A/C, the zero additional budget of the verdict and the hold of Q63/Q04 are consistent. Historical task setups are separated and are not presented as new orders. |

## Reconciliation of the saved sources

### Confidence and the subject verdict

The exact current places `Tests/ExperimentBasedPromptDomainE2ETests.cs` were read in addition:

- 1880–1915: `directWiki` serves as a separate comparison read; the passing of the recipient's own metrics is checked.
- 2455–2560: the computed set of compared metrics excludes the named volatile readings; the values of the others are reconciled.
- 3648–3701: the counting wrapper counts the call and returns `_inner.RunAsync` without keeping the actual result.

Therefore the saved confidence check does not need to be assigned again, and the carefully named remainder, the same-call verdict, is justified by the code. This is a check of passing the value of the same result; a new model call is not needed for it.

Four source `fin-*.trx` were independently read as XML without running tests. Their counters and the arrays `UnitTestResult` match `current-saved-result-review.json`:

- confidence substitution: 1 executed, 1 expected failure;
- nonexistent volatile key: 1 executed, 1 expected failure;
- targeted green: 1 executed, 1 successful;
- whole class: 12 executed, 12 successful.

The two negative results are not called successful tests. A repeat of one shared method is not counted as several capabilities. This review does not create a new native PASS.

### History

In `current-history-and-execution.json` the consistency of the newest registry itself was checked: 21 records and 21 unique SHAs; the classification 12 documentation + 3 product + 3 tests/results + 3 merge; the sum of the weeks is 1 272; 1 251 + 21 = 1 272; the last file delta is 0 product + 1 test source + 2 fixture + 40 artifacts = 43.

The primary former registry of 1 251 was not reconstructed anew in this review; it stays the reused base of M1. The merging of the history is not called a deep audit of each diff.

### Consumer/state and links

The wordings of section 4 of report 18 correspond to two finished limited investigations of the reviewer: `cache/consumer_audit.md` and `cache/state_consumer_audit.md`. In particular:

- E22 passes the full TRAIN into the replace-all writer.
- The protection of MethodKnn and the common parse of FileActionKnn are not assigned again.
- HNSW is already reachable from the public Train; the resource gain was not measured here.
- P130/ST01 is kept as a known scoped gap.
- SmartSkills restores negative decision weights; support diagnostics can differ, but a loss of the decision was not established.
- Translation exact topic/source is read first and is kept at its direction executor; the common fallback did not get an unjustified status of full isolation.

All pinned source paths of report 18 are present in the current local pin cache; the stated ranges lie inside the corresponding files. The new relative links of the core diff were checked: **11 new targets, unresolved targets/checked explicit anchors: 0**. This is a local check of addresses; the remote content of future publications is not confirmed by this review.

## Historical text and the limits of acceptance

The new wordings were checked not only in the introductory block. The current order in the body of card 20:317/321 and in the whole plan 14 is consistent with A → C and the reuse of B. No really active contradicting order to repeat confidence or to declare the ordinary host finished was found in the changed package.

Old dated task setups, former doses and source results are not treated as newly assigned work: the current entry explicitly limits the budget of small steps, and planning separately directs historical statuses to the current start of the file.

**Scope finished:** an independent documentary review of 9 changed files + report 18 + two JSON proofs; an addressed reconciliation of the saved source/XML. Only this review file was written. The product, cards, data and tests were not changed; the reviewer did not run builds, tests, training, commit or push.

