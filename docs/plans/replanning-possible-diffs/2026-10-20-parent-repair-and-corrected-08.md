# No. 08 remains uncompleted: the repair of the parent and the corrected training setting

This is the snapshot of the correction of 20 October. The repair of the parent and the open goal No. 08 are kept; the later addition of SFT-EXP and the queue 47 are described in [the log of 21 October](2026-10-21-study-log.md). The number 46 below belongs to the former snapshot.

20 October 2026. Changes only in `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs`. READ_ONLY_RESEARCH + documents; no build/test/inference/training, materialization of a host or change of the product.

## The error of the previous decision is corrected

The previous statement "the cards are corrected" was too wide: the saved attempt No. 08 was removed from the uncompleted work, and the necessary repair of the adoption of a trained state was left in P02.PARENT with the status schema gap and without an entry. This **did not fulfil the request of the user**. The presence of a native DPO Publish/Load does not prove the workability of the SFT chain of No. 08.

In the primary N63I/Program.cs:48–50 a fresh base is created; FrozenFactory:363–371 loads this base, installs new adapters and creates a new AdamW. The trained candidate is not chosen as the parent. This is a concrete break of the caller integration. It does not prove a universal breakage of all native loaders or that step1/parent=null always means being untrained.

## Now two sequential work orders are assigned

| ID and card | What the author assigned to the executor | What is not a result yet |
|---|---|---|
| [PARENT-ADOPTION-01](experimets/cards/PARENT-ADOPTION-01.md), No. 10 | H=PA01, typed SFT accepted writer/selector/session factory, H16 donor after 1000, private repositories A/B, full optimizer comparison, 4 new updates/29Forward/4Backward, one Run-PA01.ps1 | The module is not implemented/not built yet. The mechanism of the repair is not declared working |
| [N63-INGRESS-LENGTH-LEARNED-01](experimets/cards/N63-INGRESS-LENGTH-LEARNED-01.md), No. 11 | H=N63IL; both arms choose the immutable accepted000002/step1000; A native length refusal, B200SFT updates; 20scoring Forward; the common ceiling 220Forward/200Backward; one run.py | The training goal No. 08 is open until the actual before/after; the expected 3/40→4/40 are not passed off as a new result |

The original [card No. 08](experimets/cards/N63-ingress-length.md) is now `ATTEMPT_CONSUMED / LEARNING_OBJECTIVE_OPEN`. The old raw/claim are kept. The withdrawn old entry is not started, and the new ID explicitly describes the corrected setting of this uncompleted task. The repair receipt must have technicalStatus=COMPLETED and handoffReady=true; the dependent experiment does not replace it by an accidental start.

PC01/H32/entry=null is cancelled as an acting handoff. H16 is chosen, compatible with the original ingress fixture. The SFT snapshot does not get an invented DPO lineage: the new schema honestly marks an imported reviewed snapshot and an unknown historical training parent. The adoption ordinal and the optimizer step are separated. The two continuation updates of the parent probe are not published instead of the original donor1000; corrected08 gets a strictly agreed start.

## Amendments to the setting of the experiments

- The fact of saving a result, the presence of an update and the achievement of a training goal are different states. 0→0 by right tokens/answers does not close the training. A partial token gain is not called the mastery of a full answer; NLL and the resources remain independent observations.
- The number 2 in the old No. 08 was assigned by the author, not by the user. In corrected08 a finite continuation budget200 is chosen by a compatible saved diagnostics, without a promise of minimality and without a selection until PASS. The previous 1000updates are not repeated secretly as a preparation.
- The start is set before the launch: a concrete bundle, topology, tokenizer, the full AdamW m/v/step and the applicable RNG. The actual imported state is compared; an identical first loss does not replace the comparison of m/v.
- The repair of the parent and the admission are different factors, therefore two IDs. In corrected08 the parent is identical for A/B; only the admission changes. The long material is explicitly deferred, not cut and not counted as learned.
- First the claim, then prepare/build/model calls. The preparation, the scorer and the gradient probes have a separate explicit budget. No new attempts because of an unfinished report or an inconvenient result.

These rules are entered into [contract 29](experimets/29-learned-start-and-parent-continuation.md), P02, the original No. 08, the new cards/prompts, the input READMEs, [the queue](experimets/cards/00-execution-index.md), [output/entry](experimets/26-output-and-entry-contract.md) and the machine registry. The model of the executor is the default of its current session; the Student is assigned separately. The current research Astra does not execute runtime.

## The arrival dd150aa: what is taken into account

The input packet planning2d174 contains 35 files plus one pointer:28Markdown,7JSON,1CSV. [The intake by name](2026-10-20-card-reconciliation/dd150aa-intake.json) contains bytes/hash, the reading area and a decision for each. JSON/CSV are read as structured metadata; this is not a new independent reading of all 1571 transitive files or an approval of 161 old cards. Six neural/review documents are read by worker `/root/rp01_primary_evidence`; the other Markdown by the parent, including synthesis/reviews and concrete KNN recipes.

The external wordings "No. 08 is completed, the next is No. 09" are not transferred into the current queue: No. 09 already has later saved results, and the user explicitly returned the training goal No. 08 into work. The historical external reviews belong to their own bytes; they did not check the present changes. The external ban on changing the protected folder belonged to another's order; here the direct permission of the user for the named internal folder acts.

Two separate factors from the arrival are added: [DPO-SHIFTED-CONTEXT-01](experimets/cards/DPO-SHIFTED-CONTEXT-01.md) and [IDENTITY-TRAIN-INDEX-01](experimets/cards/IDENTITY-TRAIN-INDEX-01.md). For SC01 the Prepare gradient probes and the early bridge guard, the full target carrier at inputT−1, fixed calibration/comparison and one external entry are taken into account. For IDX the TrainOnExample before the identity index, the explicit price of restore+Train, 520 presentations of only 8 contents and the post-output scorer are kept. Both have internal roots and own prompts; runtime is absent.

In total 46ID; 9 saved attempts, 37 future settings. These are **not 46 ready or checked runtimes**. The active beginning parent10→corrected08-11→N63C12. The tail JSON42→SC0143→IDX44→IDENTITY45→KN46. The independent resource hypotheses are kept; the incompatible H16 is not imposed on all H64/H512 cards. Their old small budgets do not get a confirmation of learning quality from this repair; the conclusion about the sufficiency of every panel remains limited by its own data.

## Check and limits

The document consistency is checked: 46 unique IDs, NEXT, the table 37future roots/entries; 666JSON are parsed; 1240local link targets are checked in 65 changed Markdown, broken0. The Git status on this snapshot contains 70 changed/new files, all in the allowed folder. This is a static check of documents, not tests/runtime and not a check of all old recipes in substance.

Worker `/root/rp01_primary_evidence` returned [a limited source/readback](2026-10-20-parent-adoption-repair-evidence.md) on parent/SC01 and the corrected sections corrected08/IDX. Its remarks on the native assembly identity, the clean refusal at step1000 and the phase claims are applied; for PA01 the study.claim is now before the common model/load/panel. This is not an independent approval of the whole catalogue. The sources N63I/RESTORE/IncrementalTrainer/TranslationMachine were read by address; binary load, tests and training were not executed. The proposed commands remain a specification of future hosts. For the allowed documentation the work is applied; the runtime mechanism is still to be implemented and checked by a separate order.
