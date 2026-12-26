# RETENTION-M1-01: a new paraphrase erased the old connection; the merging of the features kept it

The domain: orchestration (the choice of a learned plan of handling a query). The material is the laboratory specification simulation, not a real project flow; `LAB-A` and `LAB-B` are names of subject routes, and the arms are called "control" and "change".
The executor: Claude Opus 5 (the default model of the session, without an override). The checker: the check was not performed.

execution_status: COMPLETED for both arms. The exit code is 0, the budget matched the assigned one exactly: 3 calls of the training and 3 presented rows, 8 calls of the answer, 3 snapshots of the state per arm (6 / 6 / 16 / 6 in all). `EvaluateAsync`, the saving and the loading of a state, the optimizer, a warm-up and repetitions are 0.

learning_validity: VALID_FOR_NAMED_UNIT. The trainable memory is `PromptFlowGroundingModel` inside `OrchestrationPlanMachine`: a lesson writes `_knn.Add(pair)` and the weights of the features for a flow, and they are read by the real answer `GeneratePlanAsync` through `TryGround` and `FindLearnedPair`. The old skill is **shown before the intervention**: after two common lessons both arms answer the retention task right, and their states are identical byte for byte (one and the same semantic hash `5856573d504f`; the empty state is also one hash `1fdb7ed67d97`). This obligatory condition of an experiment on retention is fulfilled.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: the loss of the old skill from the next lesson of the same flow is reproduced in the control and removed by the change, with the acquisition and the competing route preserved.

The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/N61-mode1-retention-and-identity.md#queue-retention`; the copy of the logic `35.ExperimentsV2/Experiments/Rp01Micro/N61Mode1`; the bench `experiments-v2/RP01-MICRO/N61-MODE1`; the raw ones are `A/raw-answers.json`, `B/raw-answers.json`, `states.json`, `training-receipts.json`, `costs.json`, `run-receipt.json`, `manifest.json` in each arm.

**The deviations are recorded honestly.** (1) I did not check the checksums of the copies: under Luba's direct rule, baseline checks are not needed; the origin is recorded by an exact list of the files and a description of the projection in `manifest.json`. (2) The results are written into R of the card (`experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01`) and not to the old address inside `docs/plans/...`, which the card itself replaces with this R in its upper block. (3) Only the subcase of retention is executed; the subcase of the conformity of the chosen flow (IDENTITY-M1-01) was not started, and the bench refuses when an attempt is made to ask for it.

## What was changed

One factor, only the body of `PromptFlowGroundingModel.Train` after the existing checks of the admission. The control: the weights of the features of a flow are replaced with fresh ones at each lesson. The change: the input features of one flow are merged by taking the maximum for each token, the other fields are taken from the fresh `BuildWeights`, as before. The index of nearest neighbours, the tokenization, the confidence, the final extraction and the composer of the answer are identical. The difference of the copies is two places of one file; the second changed file (`OrchestrationKnnStore.cs`) is identical byte for byte in both arms.

The common projection of the sources is identical for the arms: five files are copied from `42.ProjectWikiDomain`, only the base interface of the learning machine and the unused `GetOrchestratorAsync` are removed from the machine; the bodies of the training, of the answer, of the admission, of the snapshot and of the saving are not touched. From the core the operation result and seven records of the contracts are copied word for word.

## What it was checked on

Three lessons in one order, one lesson per call: `00-b` (LAB-B, «validate payment receipt email»), `10-a1` (LAB-A, «validate payment approval ledger»), `20-a2` (LAB-A, "check invoice consent journal"). The two lessons of LAB-A have different identifiers of the pair and different sources: this is not a repetition of one and the same lesson and not a fight with deduplication.

Four tasks, each differs from a training row by one added word: retention (RQ1), the new paraphrase (RQ2), the competing route (RQ3), the negative query (RQ4). The order of the states: an empty machine → two lessons → a snapshot and four tasks → the third lesson → a snapshot and the same four tasks. The reference is passed neither into the training nor to the classifier, the extraction or the composer; the assessment is made on the finished answer: what is needed is the right mode of the route, the right `FLOW_REF` in upper case and a match of the **body** of the plan after a normalisation of the spaces. A match of the identifier of the flow alone, without the right body, is not considered a right answer.

## What came out

All 16 answers:

| State | Task | Control: answer | Control | Change: answer | Change |
|---|---|---|---|---|---|
| after the preparation | RQ1 retention | LAB-A, the body is right | **right** | LAB-A, the body is right | **right** |
| after the preparation | RQ2 new paraphrase | a generalisation without a learned block | wrong | a generalisation without a learned block | wrong |
| after the preparation | RQ3 rival | LAB-B, the body is right | right | LAB-B, the body is right | right |
| after the preparation | RQ4 negative | a generalisation, there is no block | right | a generalisation, there is no block | right |
| after the third lesson | RQ1 retention | **LAB-B, the body of another plan** | **wrong** | LAB-A, the body is right | **right** |
| after the third lesson | RQ2 new paraphrase | LAB-A, the body is right | right | LAB-A, the body is right | right |
| after the third lesson | RQ3 rival | LAB-B, the body is right | right | LAB-B, the body is right | right |
| after the third lesson | RQ4 negative | a generalisation, there is no block | right | a generalisation, there is no block | right |

| Indicator | Control before → after | Change before → after |
|---|---|---|
| Retention task RQ1 | **right → wrong** | **right → right** |
| Acquisition task RQ2 | wrong → right | wrong → right |
| Competing route RQ3 | right → right | right → right |
| Negative query RQ4 | right → right | right → right |
| Right of 4 in total | 3 → **3** | 3 → **4** |
| Pairs in the memory | 0 → 2 → 3 | 0 → 2 → 3 |
| Routes with weights | 0 → 2 → 2 | 0 → 2 → 2 |
| Input features in the weights, tokens | 0 → 8 → **8** | 0 → 8 → **12** |
| Semantic hash of the state | `1fdb…` → `5856…` → `9cc3…` | `1fdb…` → `5856…` → `225a…` |

The costs (single values, one fresh process per arm): the whole training: the control 47.7 ms, the change 51.6 ms; all the answers: the control 49.8 ms, the change 75.6 ms; the allocations of the memory of the process over the training 70 896 and 47 448 bytes, over the answers 453 632 and 456 776 bytes; the observed peak of the working set of the process 38 117 376 and 38 326 272 bytes. The native field `CpuMs` is saved as it is and means a difference of the system time counter and not the processor time.

## The gains and the deteriorations

The gain on the named indicator and in this domain: after the next lesson of the same route the control **loses** the old skill: to the retention task it already answers with the route of another task, LAB-B, and with another task's plan body; the change **keeps** this skill, at the same time acquiring the new paraphrase and not breaking the competing route and the negative query. The total is 4 of 4 against 3 of 4.

A structural proof of the mechanism and not only a count of the answers: after the third lesson the number of the input features of the route in the control remained 8, the fresh features replaced the old ones; in the change it became 12, the four features of the new paraphrase were added to the previous ones. The states of the arms before the third lesson are identical according to the semantic hash, after it they differ, as the card predicted.

The deteriorations and the limits, side by side. The aggregate hides the loss: in the control it is "3 of 4" both before and after, because the acquisition of RQ2 compensates for the loss of RQ1 in the sum: the loss is visible only in the transition of the task RQ1 itself. The price of the change is a growth of the memory of the features by 4 tokens per route and, in this single measurement, 3.9 ms in the training and 25.8 ms in the answers, plus 208 896 bytes of the peak of the process; while the allocations of memory over the training turned out to be **smaller** in the change (47 448 against 70 896 bytes), although there is more work. Such a contradiction means that at a scale of tens of milliseconds and a single process the meter is dominated here by the start-up and the just-in-time compilation and not by the factor: I record these axes as observations and not as a proved price. What remains structural and reliable is the price measured by the number of the features.

## The limit of the conclusion and the candidate of a change

One A/B, one fresh process per arm, without a warm-up, repetitions and a rearrangement of the order. The measurement proves: with two agreed wordings of one plan a replacement of the input features with the last ones erases the previous wording, and a merging that takes the maximum keeps both. The measurement does **not** prove: the correctness of such a policy with **contradictory** corrections (this is another task: there the merging may keep what is outdated), a language generalisation, a transfer to other tasks and the stability of the time costs. Four tasks are a narrow stability of the choice and not a general transfer.

The candidate of the transfer (the decision is up to Luba, the product code did not change): `42.ProjectWikiDomain/PromptFlowGroundingModel.cs`, the method `Train`: merge the input features of one route by taking the maximum for each token instead of a replacement, leave the other fields from the fresh `BuildWeights`. The details and the obligatory preliminary checks are in `candidate.md` next to this report. No new calls of the training or of the answer were performed for the sake of the report.
