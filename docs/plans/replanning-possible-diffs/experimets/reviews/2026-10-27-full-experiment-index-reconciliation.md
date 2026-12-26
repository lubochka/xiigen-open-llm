# The full catalogue and the concrete P experiments: a reconciliation of 27 October 2026

## The result and the current entry

The working navigation is fixed in [the single index](../cards/00-execution-index.md). In the absence of an ID assigned by Luba the next new experiment is Q001 DPO-TERMINAL-TARGET-QUALIFIED-02, then Q002 P01-PRIMARY-01. An assignment to research or to format cards does not permit launching them.

Each of the 125 P cards now begins with a concrete PRIMARY passport. It assigns one subcase, real source/learner/consumer, data and an independent gold, the model/state, the comparison, a finite budget, host/output/entry and the order of completion. This is the formatting of future experiments; the hosts with SHALL_IMPLEMENT still have to be implemented in separately allowed experimental work.

## The cause of the gap and the right count

Earlier the common execution index listed 56 rows corresponding to 52 unique files. Later cards had their own setups and reports, but were not part of this table. P01–P125 stayed research references: the presence of a hypothesis and sources was wrongly taken for the presence of an assigned experiment. The executor really was not assigned all the data, the trainable state and the command. The new passports fix this cause, and not a simple addition of names.

| What we count | Number | Meaning |
|---|---:|---|
| Ordinary card files |146|145 have found links to saved reports; TTQ02 is formatted as a new experiment |
| P files |125|All got a PRIMARY; P25/P125 refer to concrete previously performed experiments |
| Cards in total |271|146+125 |
| Common KNN fixture |1|Supports two experiments; it is not a launch itself |
| Substantive card files without the index |272|271+1, explains the number from the library |
| All Markdown card files, including the index |273|Physical files, not the number of performed experiments |
| Rows of the full catalogue |275|150 ordinary stable IDs+125 PRIMARY; N62 contains 4 IDs, N61 2 |
| New queue |124|Q001 qualification+123 new P-PRIMARY; two P aliases are not launched again |

150 ordinary IDs are unique. All 271 cards and the fixture are represented in the active part of the index; the former index is kept below as an archive. The new Q001–Q124 go without gaps. The historical numbers are not replaced by an invented end-to-end numbering. The scientific status, the presence of a report and the execution status differ: RESULT_RECORDED does not mean SUCCESS, readiness for a product transfer or the absence of regressions.

The passport chooses **one concrete experiment per P card**, and does not execute all 470 subcases listed in the old texts. The other variants are kept as future directions; they must not be automatically included in the PRIMARY budget.

## Two KNN experiments

[KNN-DOMAIN-PRINCIPLES-01](../cards/KNN-DOMAIN-PRINCIPLES-01.md), [KNN-DOMAIN-CONSTRUCTOR-ROUTE-01](../cards/KNN-DOMAIN-CONSTRUCTOR-ROUTE-01.md) and [their fixture](../cards/KNN-DOMAIN-PRINCIPLES-01-fixtures.md) have separate visible rows.

The saved reports were checked:
- [KDP01](../../../../../experiments-v2/RP01-MICRO/KDP01/results/attempt-01/report.md): reader improvements RU5/8→8/8, HE6/8→8/8, OR5/8→8/8; CS/EN without such a gain. These are limited profiles and a reading of the trained memory, not a proof of a general improvement of all domains.
- [KDR01](../../../../../experiments-v2/RP01-MICRO/KDR01/results/attempt-01/report.md):10/46→24/46→28/46; the RU/HE routing stays 0/8 in each. The presence of an improvement does not hide these failures.

The Git history was read: KDP — `e585a3290e5606ca416649be22fee401a0746372`, KDR — `f1309ffb2196e2bc1be63cd71cf5451b1101affc`. Neither of these experiments was launched in this work. The old "the code and launches were not performed" refers to the moment of the initial formatting, and not to the results found later.

## Substantive fixes of the recipes

An addressed check of the sources revealed and removed the following errors **in the new setups**, before their execution:

| Card | Error or risk | Accepted fix |
|---|---|---|
| P01 | After zeroing the adapters four DPO steps do not give a qualified learned start | A fixed 400 native SFT for each rank, its own S400; DPO only after both acquired T1; cap808 updates |
| P76 | The old sign donor does not know Russian answers | A common 400 SFT and a really acquired full RU TRAIN answer before comparing the decoders |
| P42 | A wrong gluing request/answer was attributed to the current checker; EN not does not create RU «не» (not) | A is an explicit experimental ingress ablation, B a real separate response; marker/DTO assigned; training only from a real error of the actual output |
| P64 | TrainOnExample automatically writes the target under several keys, destroying the supposed separation of tiers | Mandatory controlled full/prefix keys of the component consumer; the native records are kept; the ordinary Flow separately; owner FindNearestCascade |
| P92 | The internal projector was called public, the fallback Flow no-hit; the default factory domain=plan did not match the Unit domain=orchestration | A direct public TransformerKnnTrainingExample ingress is assigned; a real fallback A, a generated B and an explicit unitDomainTag; a common frozen checkpoint without an invented seed API |
| P94/P111 | Non-existent retrieval from an empty KnnLogicalUnit | Cold=NO_TRAINED_UNIT, a separate count of observations and real calls; restoration of the immutable S0 without a hidden repeated Train |
| P88/P123/P124 | The historical diagnostic/static path could be wrongly called a learner | The new native-memory adapters are named future experimental components; the historical mechanisms are not declared trainable |
| TTQ02 | Donor/framing could be substituted by H64 and the number of characters | The exact authority-acquired.bin V629/H512/L4/C2048, SHA and 23 BPE targets; 12 teacher-forced forwards assigned without a new Train |

The source bindings are in the passports themselves. The common rules spread these fixes through [contract 34](../34-P-experiment-execution-contract.md), [fixtures 35](../35-P-fixture-packs.md) and [the ready executor prompt](../prompts/P-SERIES-CONTINUE-executor.md).

## The limit of what was checked

Authorship: the parent formatted 75 P passports; the single research worker `/root/transfer_math_audit` 50 P passports and TTQ02. Its [evidence package](2026-10-27-p-card-promotion-evidence.md) separately records the addressed check of the parent's P42/P64/P92/P94/P111/P118 and the common 34/35. The authorship of its own cards is not called an independent review.

A static check of the structure of the new blocks, of the coverage of files by the index, of the Q sequence and of the local links was performed. The primary check of 1048 links found no missing targets. After the addressed fixes and the completion of the worker review 1090 local links were checked: missing targets 0. Exactly 125 PRIMARY blocks, 145 result-navigation blocks and 1 new TTQ02 passport were found; there are no PRIMARY repetitions. The check of the presence of the fields model/data/budget/command/output/STOP/NEXT found no gaps in the 125 P passports. This is a check of the documentation, not a compilation and not a proof of the workability of all future hosts.

`git -c core.whitespace=cr-at-eol diff --check -- docs/plans/replanning-possible-diffs/experimets` ended with code 0. An ordinary check without this Windows setting earlier reported CR as trailing whitespace in two existing CRLF/-text cards; this is not hidden as an unconditionally clean default check.

**Not performed:** creating runners/sets/weights, product changes, builds, tests, inference, training, commit or push. The new Markdown passports and the index are written into the live planning directory. The shared working copy was changed by other executors; this work does not appropriate or cancel their sources and results.
