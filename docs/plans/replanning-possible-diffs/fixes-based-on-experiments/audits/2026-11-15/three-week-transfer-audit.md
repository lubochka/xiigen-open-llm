# Transfers of experiments into the product, 26 October — 15 November 2026

## What to do based on the results

1. **Q22.** On the examined working copy machine A showed the answer, but the confirmed lesson was received by B of the same version and topic. Pin the link to the instance at output. One confirmation must reach the owner or, under a substitution, be rejected before the write. This is a reproducible address error. [Observation A/B](evidence/q22-two-machine-readout.json).
2. **Q12.** In `9fca177e94f` one object already keeps the ledger and delivers the lesson to U1. In the check the object is assembled by hand. Connect the ledger to the output and the confirmation in the session being created and in the restored session. The saved short scenario U1/U2 is enough. [Plan and connection points](repair-plan.md).
3. **P131 and R26.** Withdraw the orders to change the phrase branch and to require a refusal on one unfamiliar input. In P131 the four lessons of B contained full negative commands, and all presentations had one and the same artificial rejected. In R26 the subject of the transfer was the admission of a confirmation to a specific pair. Evaluate the general skill of recognizing a wrong answer on real sets as a separate work. [P131 and the construction of the lesson](../../109-p53-p55-transfer-plan-2026-10-30.md) · [R26 and its recipient](../../111-post-p55-transfer-plan-2026-11-01.md#r25-r26).
4. **After the transfers, by separate assignment.** In Q52 a technical exception of the harness is passed off as a detected corruption. In Q53 different ways of comparing strings give a different verdict on one saved answer. It is enough to correct the corresponding readers. An early improvement by the reference prefix does not establish the quality of the free output. [Q52 and Q53](../../codex-124-post107-addressed-repair-plan-2026-11-02.md).

## Which period was checked

The commits reachable from `9fca177e94fcfe9afc8ef0da218da86534a72284` were selected by committer time from 00:00 on 26 October to the end of 15 November, Jerusalem time. For a merge, the changed paths were counted relative to the first parent. Separate local references to remote branches also contain `813dc215a75` and `2fad6d60cb0`, including materials of the audit harness. The table counts the history of the checked build. [All SHAs, times and paths](evidence/three-week-history.jsonl).

| Dates | All commits | With product C# | With test C# | With an experiments path | With an artifacts path |
|---|---:|---:|---:|---:|---:|
| 26 October — 1 November | 285 | 61 | 102 | 200 | 0 |
| 2–8 November | 234 | 42 | 50 | 131 | 6 |
| 9–15 November | 274 | 41 | 88 | 34 | 107 |
| Total | 793 | 144 | 240 | 365 | 113 |

The path groups overlap. In 137 commits both product and test C# changed. In the 144 product commits the patch hunks were analysed for 303 "commit, file" combinations. For each, the path, the headers of the changed hunks, the size and the identifier of the product part of the patch are kept. This allows checking the attribution with shared headers and repeated application. The scientific programs of projects 34/35 are counted separately. For example, under the contract the consumer of R04 is the run of E05 specifically in project 34. [Patches](evidence/three-week-product-diffs.jsonl) · [Former weekly analysis and runs](weekly-transfer-audit.md).

In the affected part of RP01-MICRO 256 top-level folders were found, three of them shared. 248 have saved result files, and a report was found for 246. For 147, 320 selected structured records were read, including the records of all 130 affected folders of the format P + digits. Such an index contains attempts, controls and technical checks. For conclusions about training, the specific data, the labelling and the working recipient were compared. A separate analysis contains links to 72 reports of the queue P60–P131. [Index of primary records](evidence/three-week-experiment-records.jsonl) · [Original examples and measurement conditions](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/codex-2026-11-15-three-week-primary-sources.md>).

The counters of 329 TRX versions from the history of the counted product artifacts and transfer checks were analysed (315 in the weekly index, another 14 in the first two weeks). Versions of one report may occur in several commits. A fresh narrow run gave 4/4. Q07 observes the tokens before the update, R18 the absence of an update at zero weight, 121 the invariance of the decision under the geometry transfer, P118 the boundary between the choice of a lesson and the output of its body. Separately, one load of B and two readings without training were made. [First two weeks](evidence/three-week-additional-trx.jsonl) · [Last week](evidence/weekly-archived-trx.jsonl) · [Fresh TRX](evidence/three-week-selected.trx) · [Answers of snapshot B](evidence/three-week-p131-restored.json).

## Where the experiment reached a specific call

| Transfer or family | What could be traced in the code | Limit of the result |
|---|---|---|
| P68, window loader | `84db9575` changes the position step in DataLoader; the consumer has checks of the window sequence. | Shows which windows the training receives. A gain in model quality was not measured here. |
| Neighbour graph | `5b4fdad0`, `44169d87`, `7fef16e5` change the structure checks of HnswIndex. | With a damaged graph even 12 right answers do not prove the integrity of the file. The state is checked at loading. |
| Router and ownership | `c2f0ad36` and `e093aa83` have the same product patch-id. `0eb7227e` separately changes the case of missing evidence in the classifier. | Copying the arrays of one row and refusing on empty evidence are two different duties. |
| Tokenizer and generation | `31943109` changes BpeTokenizer and TextGenerator, `625534c0` the admission of incomplete UTF-8 in the working generation. | The contract is whether an end marker exists and whether a token can be chosen. The quality of free text is not measured here. |
| Origin of the material | `c2575231` changes the evaluation material, `61732d99` the check of the actually consumed material. In P112 the result 2/4 in both arms hid a change of all four answers. | Q09 closes the link to the material. The needed and the lost rows can be read in the archive. [Card](../../codex-132-p112-material-lineage-transfer-2026-11-02.md). |
| DPO and SFT training | Among the product files of `36866e5b` is the translator key, in `3499063a` DpoTrainer and DpoMetrics. In Q07 the recipient of the test records the tokens of the chosen side. | The attempt number, the optimizer step and the fact that tokens were fed answer different questions. [R18](../../codex-135-post113-addressed-repair-plan-2026-11-02.md) · [Q07](../../17-dpo-sft-correction-collision.md). |
| First warmup step | `2a8d9a0f` changes the rate of Trainer at the first step. There is a direct check of the rate and a separate reconciliation of coordinates after four lessons. | The result of 896 coordinates concerns the whole sequence. [R42](../../95-experiment-transfers-repair-plan-2026-10-29.md). |
| Wiki plans and skill choice | `3cba7b3e` changes TrainedRouteComposerUnit. A permutation of the same words leaves the same style-source ID, and the learned text does not get into the plan body. `4216115b` already concerns the consumption of the signal in skill selection. | Trace the choice of the source and the receipt of its body at a specific caller. [Example for R02](../../48-learned-route-body-identity.md). |
| Final Wiki snapshot | `d79c0d34` introduces reading the final state in the publication chain, `8f544120` changes the fields of the training pair at the metrics reader. In the harness the sides are distinguishable by literal markers. | The origin of the number and of the pair text is checked. A judgement about new tasks needs separate material. [Examples of measures](../../04-evidence-and-novelty.md). |
| Design geometry | `ea5b36ce` changes the feeding of the geometry. In P123 the decisions of the experimental reader changed together with the features, while for the native critic the test keeps the former score, passed and defects. | The delivery of the feature is confirmed. The 4/4 of the experimental bridge must not be attributed to the native solver. [Card 121](../../codex-143-post125-addressed-repair-plan-2026-11-03.md). |
| Translation memory | `881b6bc8` reconciles the KNN state with an independent ledger. In R23 `6a6628c4` and `7c667264` take into account the admissibility of the phrase plan. | P131 has no observation that distinguishes the splitting of the lesson from the order of branch choice. None of these changes is proven necessary for recognizing a wrong translation. [R23 and P131](../../109-p53-p55-transfer-plan-2026-10-30.md). |
| Mass and repeated changes | `d3df5e25` touched 45 product files and 51 test files. The commits `e4fe2da8` and `2004e810` have the same name but different product patches. | Bind every claim about a transfer to a file and a caller. One commit may mix independent transfers. |

## Observations during the reconciliation

- **Q07.** The entry of the regular transaction checks the collision of SFT with the rejected side of DPO. The SFT executor in the check records the passed tokens, and the expected outcome of the transaction is `NO_ADAPTER_UPDATE`. In this way the chosen and the rejected texts in the lesson are distinguishable. The answer after the update was not measured here. [Check](../../../../../../Tests/ExperimentFixes/DpoSftCorrectionCollisionTests.cs) · [Fresh TRX](evidence/three-week-selected.trx).
- **Repeated appearance of a patch.** In `c2f0ad3637a` and `e093aa83d02` the stable Git patch-id of the router's product files coincided. These are two commits, but one change of the ownership of training rows. Two commits with the same title about `already` have different product patches. [Changed hunks and patch identifiers](evidence/three-week-product-diffs.jsonl).
- **R04.** Commit `f5c5049337b` changed E05 and the test of its reader in project 34.Experiments. For this work it is the run of E05 that is the assigned consumer. The final observation of its ordinary path was pinned later, in `e87081ebf2`. In the counters below the code of the laboratory projects is shown separately. [Card](../../53-hierarchical-local-history.md) · [Call of E05](../../../../../../Tests/ExperimentFixes/HierarchicalLocalHistoryRunWiringTests.cs).

**P131, the limit of the conclusion.** B absorbed the four presented correspondences. C reproduced the four substituted translations. Two readings of the held-out H1/X1 reproduce the original result. The lessons contained no labelling of these errors, and the control did not separate the causes in the data from those in the algorithm. The assignment of an edit of the phrase branch is withdrawn. There is no accuracy acceptance at such a size. [Two answers](evidence/three-week-p131-restored.json) · [Lessons and the original measurement](../../109-p53-p55-transfer-plan-2026-10-30.md).

## All product changes by project

Each of the 144 commits is placed in a row according to its first product file in Git. If several projects are touched, the remaining paths and hunks are kept in the [patch index](evidence/three-week-product-diffs.jsonl). The numbers are commits in each week, without counting one SHA twice.

| Project | 26.10 | 02.11 | 09.11 | SHA for viewing with git show |
|---|---:|---:|---:|---|
| 00.Core | 0 | 2 | 0 | `d3df5e25` `09219dc7` |
| 00.TensorCore | 5 | 0 | 4 | `8a5b1b12` `1a66159f` `b9c68a99` `4a727793` `4a7839d4` `046e0ded` `39330a83` `416a64d7` `91154df3` |
| 01.Tokenizer | 2 | 3 | 0 | `d673addf` `31943109` `2d9f58ce` `8565b6cd` `f317cd7e` |
| 02.DatasetPipeline | 1 | 0 | 0 | `84db9575` |
| 04.TrainingLoop | 1 | 0 | 1 | `d114b9ea` `2a8d9a0f` |
| 06.VectorSearch | 7 | 0 | 0 | `7fef16e5` `44169d87` `dc4f725a` `337d1b65` `03baa4e5` `5b4fdad0` `a37d0b9f` |
| 09.Inference | 3 | 0 | 1 | `625534c0` `e9e491d0` `563e9b7f` `9a199e5b` |
| 11.DPO | 6 | 2 | 5 | `e21e46c8` `7941a456` `1f002f7a` `3e3ce814` `66f49ba4` `04528ab2` `3499063a` `49a7a387` `2c3c1ca9` `f16a38a3` `9c0edc7f` `8370a1f7` `8056157e` |
| 12.SemanticCompiler | 7 | 2 | 2 | `07dfcbe3` `80b033cb` `6e343cb9` `e7b131f1` `2df183ae` `c2f0ad36` `e093aa83` `4ce8bdd0` `d28c9257` `4f85ac9c` `73a86de4` |
| 14.ContinuousLearning | 0 | 2 | 0 | `e5dea0a2` `38d6fc9a` |
| 15.OrchestratorModel | 0 | 0 | 2 | `94160131` `dbbe3070` |
| 18.CapabilityTraining | 5 | 9 | 6 | `9fca177e` `37543c03` `bb12c25d` `91794035` `906f376b` `50e3238c` `99a5562f` `4b2e2497` `854b6084` `61732d99` `c2575231` `ff1f9fee` `e16987c1` `024860a3` `cf84528f` `679280e7` `51add391` `10c8f406` `f447e421` `45995820` |
| 21.AgentInfrastructure | 5 | 1 | 4 | `23c9d3c6` `ee92d588` `4216115b` `c124f7c6` `84fcd8e4` `f60c9a7e` `e10c305b` `78b18201` `3814bf1f` `719d7ac6` |
| 22.AgentAlgorithms | 3 | 0 | 0 | `81388293` `a218264d` `a7fe1423` |
| 25.ModelServer | 0 | 0 | 2 | `3f5aaa3d` `f54ff8b2` |
| 26.TrainableRouter | 1 | 0 | 0 | `a88c019a` |
| 27.TranslationDomain | 10 | 14 | 11 | `53bc3080` `db6a3d13` `b64ba198` `7c667264` `6a6628c4` `967c0e7a` `babe5cba` `a1b3fa16` `a25f0cc9` `486d8bee` `0213a843` `7f0836d5` `b4af9eef` `f84eedf2` `881b6bc8` `d08eda3d` `985b6d3b` `0e7da168` `3b4d2b83` `9c2167ff` `945fe367` `5bb76427` `1aaa3bcd` `36866e5b` `a28bc355` `1c6eb412` `b46d1af4` `e992769a` `a55c8629` `98191a11` `e4fe2da8` `2004e810` `513965c7` `537ba0f7` `4d758bef` |
| 27.TranslationDomain.Tools | 0 | 1 | 0 | `85aa3c84` |
| 29.SemanticCompiler | 2 | 0 | 0 | `657ce0bd` `0eb7227e` |
| 42.ProjectWikiDomain | 3 | 5 | 2 | `b19e9508` `15936820` `3cba7b3e` `918765f8` `e9e2ef06` `35df0ac0` `d79c0d34` `8f544120` `e2b844f5` `4cb23f0f` |
| 44.DesignConversionDomain | 0 | 1 | 1 | `b83b0244` `ea5b36ce` |
