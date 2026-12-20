# HIERARCHICAL-LOCAL-HISTORY-01: the trained row has to be read by the history of the cluster into which we predict

The topic of the training is orchestration: the order of checking and saving a task. The trained mechanism is the counting
`BigramMarkov` from project 34, not a further training of a neural network and not a low-rank adapter.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is a hierarchy of counting models (the trainer
`E05LocalTraining.Fit` → the changed state: the tables of the counters of the level of the clusters and inside
the clusters → the consumer: the loop of the hierarchical reading).
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: on two axes: "how many of the 16 assigned
queries got the right answer after the training" and "do the answers change with a renumbering of the members
of the cluster".

The raw files: `metrics.json` (all the numbers), `predictions.jsonl` (all 128 decisions), `verdict.json`
(three statuses), `source-manifest.json` (the pinned fingerprints), `train.json` and `exam.json`
in the root of the node, `candidate.md` (the analysis of the candidate).

## What was checked

In a hierarchical prediction first the next **cluster** of events is chosen, and then, inside
it, a particular event. The model of the cluster "save" is trained on its own subsequence,
where its members have their own local numbers 0, 1, 2. The present reader feeds into the model of the predicted
cluster the local number of the **current** token, which most often belongs to another cluster.
Numbers from different lists do not denote the same states: the local 0 of the cluster "check" is
`validate_input`, and the local 0 of the cluster "save" is `persist_input`.

The only factor:

- the arm "control" (A), as it is now: `withinBigrams[predCluster].Predict(tokenToLocal[curToken])`;
- the arm "change" (B): the same training and the same chosen cluster, but the reading is
  `withinBigrams[predCluster].Predict(lastObservedLocal[predCluster])`: the last observed
  state of **that very** cluster into which we predict. The history is updated by the current
  observed token before the prediction of the next one; the future right token is not used.

What did not change: the selection of the subsequence, the formula of the counters, the choice of the next cluster, the resolution
of ties, the rollback and the semantic marks. The clustering is set in advance: the external kMeans and the division of words
into parts are not started in this experiment; this is a control common to both arms that excludes an accidental
shift of the clusters.

Eight trainings of the hierarchy: two readers × two orders of the composition of the cluster "save"
(the canonical `[3,4,5]` and the rearranged `[5,3,4]`) × two states of the training (before and after).
The actual counters matched the assigned budget to the unit:

| Counter | Fact | Assigned by the card |
|---|---:|---:|
| Native calls of `Train` | 24 | 24 |
| Predictions of the level of the clusters | 128 | 128 |
| Predictions inside a cluster | 80 | 80 |
| Native predictions in all | 208 | 208 |
| Queries of the examination | 128 | 128 |
| Times the laboratory control "there is no history of the target cluster" worked | 0 | 0 |

The training really took place and is not replaced by statics. Before the lessons only
the cluster "beat" got its own model (a subsequence of 16 observations, the row of the counters `[15]`); after
the lessons all three clusters did (subsequences of 60, 60 and 32, the row of the beat `[31]`). The four
control queries of the beat were read exactly from this positive trained row.

## The table "before" and "after" on one and the same 16 queries

| Condition | State | Right of 16 | Intercluster of 12 | Beat of 4 | check→save | save→check |
|---|---|---:|---:|---:|---:|---:|
| A / canonical | before | 6 | 2 | 4 | — | 2 of 6 |
| A / canonical | **after** | **10** | **6** | 4 | **0 of 6** | 6 of 6 |
| B / canonical | before | 6 | 2 | 4 | — | 2 of 6 |
| B / canonical | **after** | **16** | **12** | 4 | **6 of 6** | 6 of 6 |
| A / rearranged | before | 6 | 2 | 4 | — | 2 of 6 |
| A / rearranged | **after** | **10** | **6** | 4 | **6 of 6** | **0 of 6** |
| B / rearranged | before | 6 | 2 | 4 | — | 2 of 6 |
| B / rearranged | **after** | **16** | **12** | 4 | **6 of 6** | 6 of 6 |

An analytical lower control: the constant answer "beat" gives exactly **4 of 16** and only in its own
class. Both states "after" are above this line, the state "before" (6 of 16) is too, but its advantage
is given only by an accidental match of the constant answer `validate_input`.

The semantic comparison of the two orders of the composition (the predictions are decoded back into global events):

| Reader | State | Predictions of the canonical and the rearranged order that matched |
|---|---|---:|
| A | before | 16 of 16 |
| A | **after** | **4 of 16**: all 12 intercluster queries differ |
| B | before | 16 of 16 |
| B | **after** | **16 of 16** |

## Improvements

1. **The main one.** After the training the arm "change" answers all 16 queries right against 10 of
   the arm "control": 6 queries more, and all 6 are intercluster ones (12 of 12 against 6 of 12).
2. **The semantic stability.** A renumbering of the members of the cluster "save" does not change a single
   answer of the arm "change" (16 of 16 matched). In the arm "control" all 12 intercluster
   answers change.
3. **The acquisition of a new skill is confirmed in both arms.** There were 2 of 12 right intercluster answers
   before the lessons, there are now 6 of 12 (control) and 12 of 12 (change): new transitions are mastered, and
   positive trained rows were read and not empty ones.
4. **The trained tables are identical in the arms.** For each pair "order of the composition × state" the fingerprint
   of the table of the clusters and the fingerprints of the tables inside the clusters matched in both readers. So the difference
   is given exactly by the reading and not by another training.

## The deteriorations

1. **There is no gain in the expense, and it is not claimed.** The allocations for the training matched byte for byte
   (2 152 bytes "before", 4 552 bytes "after" in both arms); the allocations for reading the panel are practically
   equal (39 408 bytes in both arms after the training). The retained trained state is identical:
   184 bytes "before", 448 bytes "after". The arm "change" also stores a small dictionary of the history by
   clusters: at this size it did not get into the measurements.
2. **The time is not a proof.** The first training took 18.97 ms, the other seven
   from 0.02 to 0.11 ms; the first reading 6.19 ms, the others about 0.08–0.10 ms. This is the just-in-time
   compilation and not a property of the factor; there is nothing to attribute the difference of time between the arms to.
3. **The four control queries of the beat do not tell the arms apart**: 4 of 4 under all eight conditions. There
   the source and the target lie in one cluster, and both readers feed one and the same number.
4. **The state "before" is identical under all four conditions** (6 of 16): as long as the clusters "check" and
   "save" do not have their own models, the reader goes into the rollback with the local number 0, and both arms behave
   identically. The factor shows itself only after the training has created the target models.

## Concrete examples of queries

The most important observation: **the visibility of the mistake depends on the numbering**. In the canonical order the direction
"check → save" breaks in the arm "control", in the rearranged one "save → check",
and the total accuracy is one and the same in both cases, 10 of 16. Without an analysis by directions this
would look like a stable "10 of 16", although different queries are mistaken.

| Query | Source | Predicted cluster | What is fed into the target model | Row that was read | Reference | A / canonical | B / canonical |
|---|---|---|---|---|---|---|---|
| q02 | `validate_input` (check, number 0) | save | A: 0 · B: 2 | A: `[0,20,0]` · B: `[19,0,0]` | `persist_input` | `persist_schema`: wrong | `persist_input`: **right** |
| q04 | `validate_schema` (check, number 1) | save | A: 1 · B: 0 | A: `[0,0,20]` · B: `[0,20,0]` | `persist_schema` | `persist_policy`: wrong | `persist_schema`: **right** |

The arm "control" feeds the number of the event of the check into the model of saving and gets a neighbour one step
ahead. The arm "change" feeds the last observed event of saving and gets the right
successor.

| Query | Order of the composition | A: what is fed | A: answer | B: what is fed | B: answer |
|---|---|---|---|---|---|
| q01 | canonical | 2 | `validate_input`: right | 2 | `validate_input`: right |
| q01 | rearranged | 0 | `validate_schema`: **wrong** | 2 | `validate_input`: right |

The query q01 shows why accidental hits of the arm "control" are not a skill: in
the canonical order the local number `persist_policy` accidentally equals the number `validate_policy`,
and the answer matched. As soon as the members of the cluster are rearranged, the same query breaks, although the training,
the reference and the data are the same. In the arm "change" the answer did not change.

The control query of the beat q13 reads under all conditions the trained row of the cluster "beat"
(`[15]` before the lessons, `[31]` after) and answers right: this is the required nonzero "before".

## The meaning for the topic

For orchestration this means: the hierarchy first guesses the **phase** correctly (after a check comes
a save), but then looks for the particular step inside it by the number of a step from the previous phase. On
phases of a parallel construction such a mistake is masked, a half of the answers match accidentally,
and with any renumbering of the steps it pops up in another place. Reading by the history of the target phase makes
the answer depend on what has already happened in this phase, and it stops depending on how
the steps are numbered.

## The limits of the conclusion

- The external clustering and the division of words into parts **were not started**: the clusters are set in advance and
  are identical in both arms. This is not a complete repetition of the original hierarchical experiment and not a check
  of the neural part of RP01.
- The set is synthetic and on one topic: 7 events, 152 training tokens, 16 queries. This is not
  a family-separated examination of a real orchestration and not a measurement of the quality of a translation.
- One run in a fixed order of the conditions. The observed difference of the quality is stable by construction
  (a counting model is deterministic), but no statements about the stability of the time are made.
- The question "should one train on a filtered subsequence at all" was not decided here.
- The behaviour of the original with a complete absence of the history of the target cluster was not investigated:
  the laboratory control did not work even once (0 of 128).
- The protection of the original about 50 seen tokens remained in the product without a change and was not applied to the separated
  local part.

## The candidate and the place of the future correction

The product code was not changed by this experiment. The address of the future correction is
`34.Experiments/Experiments/E05HierarchicalPrediction.cs:125–147`: store the last observed
local state by cluster, feed into the model of the predicted cluster the state of **the same**
cluster and reset the history between independent sequences. The training of lines 108–123
is kept without a change. The analysis of the candidate is next to it in `candidate.md`. The transfer into the product is a separate
decision of Luba; this experiment does not change the common list of possible edits.

The environment: the development kit `dotnet` 10.0.302, the working environment `net9.0` (execution on .NET 9.0.18).
The build passed without warnings, the only permitted entry ended with a zero code.
The copies `Native/MarkovChain.cs` and `Native/ExperimentTypes.cs` are equal byte for byte to the pinned sources
(the fingerprints are in `source-manifest.json`).
