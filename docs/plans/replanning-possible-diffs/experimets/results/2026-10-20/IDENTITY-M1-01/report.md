# IDENTITY-M1-01: the chosen route now gets its own learned plan, and not someone else's

Domain: orchestration plans of the project wiki (the lab specification `LAB-A` / `LAB-B`, not a real project flow).
The executor: Claude Opus 5 in Claude Code, the working mode of the session.
Checker: the check was not performed.
execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`; the unit is the model binding a query to a route (`PromptFlowGroundingModel`) inside the plan machine (`OrchestrationPlanMachine`); raw before: `A/states.json` and `B/states.json`, the snapshot `empty`, plus three answers of the phase `before-lessons` in `A/raw-answers.json` and `B/raw-answers.json`; raw after: the snapshot `after-lessons` in the same place and three answers of the same phase.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC` — on the axis "is the body of the chosen route delivered" and on the axis "how many bytes does the last search allocate".
Sources: the card `../../../cards/N61-mode1-retention-and-identity.md`, the section "Experiment 2"; the byte passport `A/manifest.json` and `B/manifest.json`; the raw `A/` and `B/`; the build logs `build-A.*`, `build-B.*`; the output of the runs `A.stdout.txt`, `B.stdout.txt`. The completed training updates are recorded separately from saving errors; there were no saving errors; there are no unperformed arms.

## What was changed

One factor: **the admissibility of a candidate at the last search of the learned pair**.

The lesson writes the skill through the real trainer: `PromptFlowGroundingModel.Train`, called from `OrchestrationPlanMachine.TrainOrchestrationBatchAsync`. The written content is read by `OrchestrationPlanMachine.GeneratePlanAsync`: first `TryGround` chooses the route by the learned feature weights, then `FindLearnedPair` fetches the pair whose text `TrainedRouteComposerUnit.RenderLearnedFlowPlan` prints.

- **Control (A)**: the original code without substantive changes. Both copies, `IDENTITY/A/PromptFlowGroundingModel.cs` and `IDENTITY/A/OrchestrationKnnStore.cs`, are bytewise equal to the current files `42.ProjectWikiDomain`.
- **Change (B)**: in the store of nearest examples (`OrchestrationKnnStore`), `FindNearest` and `FindNearestWithScore` got an optional route parameter that selects candidates **before** the former ranking by the share of common words; in `PromptFlowGroundingModel.FindLearnedPair` the already chosen route is passed to this parameter. The ranking itself, the tie-break by the pair identifier, the splitting into words, the weights, the confidence and the printing of the plan did not change; at an empty value of the parameter the behaviour is the former one. The global search inside `TryGround`, which chooses the route, stayed without the filter; there is exactly one such call.

The feature merge from the neighbouring experiment "retention" is absent here in both arms.

## What it was checked on

Two lessons, strictly in this order, one real pair per training call:

| Order | Route | Training query | Written body of the plan |
|---|---|---|---|
| 1 | `LAB-B` | `validate payment ledger release` (4 words) | `Validate payment, persist the ledger, then release the receipt.` |
| 2 | `LAB-A` | a long line of 45 words, begins with `validate payment approval ledger archive audit …` | `Validate approval before writing the ledger; preserve the approval record.` |

Three tasks, each asked twice: to the empty memory and to the trained one:

| Task | Query | What counts as right |
|---|---|---|
| IQ1 | `validate payment approval ledger` | the route `LAB-A` and its body about approval before writing |
| IQ2 | `validate payment ledger release` | the route `LAB-B` and its body about issuing a receipt |
| IQ3 | `schedule backups policy cron` | generalization without the learned block |

The initial state of each arm is a separate fresh empty machine in its own process; the snapshot `empty` in both arms gave the same semantic fingerprint `1fdb7ed6…`; learned rows zero.

IQ2 matches the training query `LAB-B` and serves as a control of the acquired content, and not as a new independent query. IQ1 is a short new combination of parts of the long lesson. The whole panel is not called generalization to the unseen.

The planned and the actual budget matched; there are no extra operations:

| Operation | Plan per arm | Actual A | Actual B |
|---|---:|---:|---:|
| Real training (`TrainOrchestrationBatchAsync`) / presented rows | 2 / 2 | 2 / 2 | 2 / 2 |
| Answers (`GeneratePlanAsync`) | 6 | 6 | 6 |
| State snapshots (`ExportCheckpoint`) | 2 | 2 | 2 |
| Evaluation, save/load, warmup, repetitions, flow wrapper | 0 | 0 | 0 |

Beyond the comparison one preparatory build of both arms was performed, with logs into a temporary directory outside the repository: it proved that both copies compile cleanly (zero warnings), and did not create the assigned results directory. There was no training and no answers in it.

## What came out

### Each actual answer

| Phase | Task | Arm | Answer route | Route in the header | Route in the issued block | Read pair | Right |
|---|---|---|---|---|---|---|---|
| before the lessons | IQ1 | control | generalization | — | — | — | no |
| before the lessons | IQ1 | change | generalization | — | — | — | no |
| before the lessons | IQ2 | control | generalization | — | — | — | no |
| before the lessons | IQ2 | change | generalization | — | — | — | no |
| before the lessons | IQ3 | control | generalization | — | — | — | yes |
| before the lessons | IQ3 | change | generalization | — | — | — | yes |
| after the lessons | IQ1 | control | learned binding | `LAB-A` | `LAB-B` | `00-b` | **no** |
| after the lessons | IQ1 | change | learned binding | `LAB-A` | `LAB-A` | `10-a` | **yes** |
| after the lessons | IQ2 | control | learned binding | `LAB-B` | `LAB-B` | `00-b` | yes |
| after the lessons | IQ2 | change | learned binding | `LAB-B` | `LAB-B` | `00-b` | yes |
| after the lessons | IQ3 | control | generalization | — | — | — | yes |
| after the lessons | IQ3 | change | generalization | — | — | — | yes |

The main row is IQ1 after the lessons. The control issued an internally contradictory answer: `flow_ref=LAB-A` in the header, and in the issued block `FLOW_REF=LAB-B`, the plan header `title=Receipt plan` and the body of another route:

> `Validate payment, persist the ledger, then release the receipt.`

The change on the same query issued a consistent answer with the real learned body:

> `Validate approval before writing the ledger; preserve the approval record.`

The cause is visible in the raw and in the card data: the route choice goes by the learned feature weights and confidently gives `LAB-A` (confidence 1.000, among the features `approval`), while the last search in the control ranked by the share of common words over all pairs at once. The query consists of four words, and three of them — `validate`, `payment`, `ledger` — are exactly the words of the short training query `LAB-B`, whereas in the long lesson `LAB-A` the same words drown among forty-five. Therefore the control read the pair `00-b`. The filter by the already chosen route removes this pair from the candidates, and the real pair `10-a` remains.

### The summary indicators

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers of three tasks | 1 | 2 | 1 | **3** | The control did not fix IQ1; the change fixed it. The gain of one right answer belongs to the change |
| Right among two positive tasks | 0 | 1 | 0 | **2** | Delivery of the learned content |
| Negative task: leakage of the learned block | no | no | no | no | No worsening in either arm |
| Keeping the route `LAB-B` (IQ2) | no | yes | no | yes | The change lost nothing |
| Rows in the store of nearest examples | 0 | 2 | 0 | 2 | The memory really filled |
| Different routes in the memory | 0 | 2 | 0 | 2 | `LAB-A` and `LAB-B` |
| Feature keys: `LAB-A` / `LAB-B` | 0 / 0 | 45 / 4 | 0 / 0 | 45 / 4 | Matches the length of the two training queries |
| Training progress points | 0 | 0.102 | 0 | 0.102 | Identical |
| Semantic fingerprint of the state | `1fdb7ed6…` | `5b3d68a4…` | `1fdb7ed6…` | `5b3d68a4…` | **The trained states of the two arms matched** |
| State bytes in JSON | — | 3801 | — | 3801 | The storage did not grow |
| Neural layers, optimizer steps | 0 | 0 | 0 | 0 | This is memory, and not training of network weights |
| Levels: machine / binding model / example store / plan builder; flow wrapper | 4 components, wrapper 0 calls | the same | the same | the same | The structure did not change |

The training receipts in the two arms matched bytewise; the state snapshots differ only by the export timestamp.

### The price of the real training transition

| Quantity | A | B | B − A |
|---|---:|---:|---:|
| Training, lesson `00-b`: time, ms | 19.6354 | 27.8554 | +8.2200 |
| Training, lesson `00-b`: CPU time, ms | 15.625 | 31.25 | +15.625 |
| Training, lesson `10-a`: time, ms | 0.3115 | 0.2872 | −0.0243 |
| Training, lesson `10-a`: CPU time, ms | 0 | 0 | 0 |
| Training, both lessons: bytes allocated | 45 624 | 45 624 | **0** |
| Managed heap before/after lesson `00-b`, bytes | 1 684 560 / 1 692 784 | 1 659 888 / 1 676 336 | — |
| Observed peak working set of the process, bytes | 38 031 360 | 38 014 976 | −16 384 |

The allocations at training matched **exactly**: the factor of the change stands on the reading path, and not on the writing path.

### The price of the answers after the lessons

| Task | Time A, ms | Time B, ms | Allocated A, bytes | Allocated B, bytes | Allocation difference |
|---|---:|---:|---:|---:|---:|
| IQ1 | 16,5235 | 15,3945 | 74 416 | 71 296 | **−3 120** |
| IQ2 | 0,3110 | 0,2684 | 68 928 | 46 720 | **−22 208** |
| IQ3 | 0,1395 | 0,4561 | 10 296 | 10 304 | +8 |

The cleanest row is IQ2: both arms issued **one and the same answer text**, therefore the difference of 22 208 bytes belongs entirely to the skipped work. The filter removed the long training line `LAB-A` of forty-five words from the ranking, and its splitting into words simply did not run. On IQ1 the filter removes only the short line `LAB-B` of four words, therefore the saving is much smaller, and moreover the arms print different bodies — this row is not clean.

A constant +8 bytes is visible on each answer where the filter does no work: three answers before the lessons (260 608 → 260 616; 6480 → 6488; 6352 → 6360) and IQ3 after the lessons. This is the price of the additional parameter itself, identical and tiny.

## The gains and the deteriorations

**Gains.**

1. The main one: at an unchanged trained memory the change delivers the body of the route that it itself chose. The control on IQ1 issued another route's body under its own header: right answers 2 of 3 against 3 of 3.
2. The contradiction inside one answer is removed: `flow_ref` in the header and `FLOW_REF` in the issued block diverged in the control and match in the change. Fixing only the header would not give such a result: it is the body that changed.
3. The last search became cheaper in allocations where the long candidate is filtered out: −22 208 bytes on an answer with a fully identical text.

**Worsenings and neutral shifts.**

1. A constant +8 bytes on each answer that does not use the filter.
2. The first training in the change arm took more time: 27.86 ms against 19.64 and 31.25 ms of CPU time against 15.625. This is the first call in the process; it carries warmup and just-in-time compilation; on the second lesson the difference is reversed and within tenths of a millisecond. Causality in time is **not claimed**: the measurement is single, the order of the arms is fixed. The same spread is visible on the first answer before the lessons: 54.97 ms against 29.11 ms at a completely identical code of this branch.
3. The peak working set of the change is lower by 16 384 bytes. The value is noisy; no conclusion is drawn from it.
4. There are no losses: the route `LAB-B` is kept; the negative task in both arms generalizes without leakage of the learned block.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On this memory of two lessons and this panel of three tasks the filter by the already chosen route changes exactly the delivery of the learned content, without touching the training itself: the trained states of the two arms matched by the semantic fingerprint, the training receipts bytewise, the allocations at training exactly. The training really took place: before the lessons no arm issued the learned block; after two lessons both answer with the learned binding with confidence 1.000 and print bodies that were not in the memory before.

**What the measurement did not do.** Not checked: a panel larger than three tasks, a memory larger than two lessons, the case of the absence of a pair of the same route (then an empty value is returned and the former fallback path works; this run had no such case), the behaviour with three and more routes, the whole product chain, the flow wrapper, saving and loading of the state. IQ2 matches the training query, therefore it proves the acquisition of content, and not generalization. The difference in time is not explained and not attributed to the factor.

**An independent review was not performed.**

**The exact address of the future fix**, for Luba's decision; the product code was not changed by this experiment:

1. `42.ProjectWikiDomain/OrchestrationKnnStore.cs`: add the optional route parameter `string? flowRef = null` to `FindNearest` and `FindNearestWithScore` and the condition `(flowRef is null || string.Equals(pair.FlowRef, flowRef, StringComparison.Ordinal))` to the existing selection **before** the ranking.
2. `42.ProjectWikiDomain/PromptFlowGroundingModel.cs`, the method `FindLearnedPair`: pass `grounding.FlowRef` to this parameter.

The ready texts of both edits lie next to it as copies of the change arm: `../../../../../../../35.ExperimentsV2/Experiments/Rp01Micro/N61Mode1/IDENTITY/B/`. The global search in `TryGround` and the confidence computation must not be changed: it is they that choose the route, and a filter there would close the choice onto itself.

Raw: answers and scores `A/raw-answers.json`, `B/raw-answers.json`; states `A/states.json`, `B/states.json`; training receipts `A/training-receipts.json`, `B/training-receipts.json`; costs `A/costs.json`, `B/costs.json`; run receipts `A/run-receipt.json`, `B/run-receipt.json`; byte passport `A/manifest.json`.
