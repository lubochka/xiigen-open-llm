## Clarification of the contract in force — audit of 11 November 2026

The ground: `llm_mvp_core@009bf226174441fa0fbf0336e74ad2f2b7174d92`. This is an addition to the card, and not a statement about a completed repair. The accepted narrow FIX-RET and its saved results remain the historical positive ground. Below the next concrete boundary is assigned: a correction of the target, then a new paraphrase of this corrected target. A native launch was not performed in the present audit.

### What exactly remains wrong

In `PromptFlowGroundingModel.Train`:25–38 the comparison goes with **all** the former lessons of the same FlowRef. `CanAccumulateCompatibleInputFeatures`:202–243 rejects the accumulation if at least one old positive target differs. Therefore the sequence "old target A → correction B with the feature beta → compatible paraphrase of B with the feature gamma" leaves only gamma. The old A forever forbids the accumulation of the features of the new B. This is not a repeated absence of the union: the union through max is already implemented and is accepted for its compatible set.

The second side of the same state: `FindLearnedPair`:154–168 limits the search by FlowRef, but not by the active revision of the body. The preservation of the correct route does not by itself guarantee the reading of the up-to-date plan. `OrchestrationKnnStore`:48–59 chooses, at a tie, the first result by PairId; a renaming of PairId must not return an obsolete target.

### The chosen form of the repair

The owner remains the existing `PromptFlowGroundingModel` inside `OrchestrationPlanMachine`; new separate trainers, a teacher, a classifier and an exact table of ready answers are not introduced. The deterministic comparison of targets is a service check of the compatibility of the state, and not a proof of semantic understanding.

A **new** typed record `ActiveFlowTargetRevision` is proposed with the fields `FlowRef`, `RevisionId`, `ChosenFlowRef`, `ExpectedRouteMode`, `NormalizedPlanText`, `MemberPairIds`. The names denote the contract that is being designed, not an existing API. `RevisionId` is the identifier of a change of the accepted target; a match of the content is determined by the same explicit tuple and the same normalization of spaces that the current code uses. Hash/PairId are not used as an evaluation of quality.

1. At the first lesson create the active revision. When the tuple matches the active revision, unite **only** the input features of this revision through max, as in the accepted FIX-RET, and add PairId to its composition.
2. At a real correction of the target begin a new revision and fresh input features. Leave the old pairs in the history, but exclude them from the admission of the accumulation and from the choice of the executed body. Do not unite the features of A with B.
3. `FindLearnedPair` gets the already chosen FlowRef and chooses the body only among the `MemberPairIds` of its active revision. If there is no such pair, it returns the absence of a proven learned body; the calling code uses its own explicit fallback. Do not add the predicted FlowRef to the input features of the request.
4. The saving/loading of the state transfers the weights, the pairs and the active revision together. Extend the existing checkpoint contract in its owner; assign a version of the schema and a check of the referential integrity. The new DTO must not live only in the test or next to the real state.
5. For an old checkpoint it is permitted to restore the revision automatically only if FlowRef has exactly one compatible group of targets. If there are several groups and the snapshot has no reliable order of acceptance, do not guess the "last" one by PairId, by the file name or by the order of JSON: return an explicit state of ambiguity and the existing safe fallback. To continue the training an explicitly chosen up-to-date snapshot/a repeated input of the accepted target is needed; do not overwrite the old bytes.

### The checks that really distinguish the repair

The main owner of the tests is the existing `Tests/ExperimentBasedPromptFlowRetentionTests.cs`; the neighbouring checks of the body of the route from card 48 must read the same contract. The following scenarios are **proposed** ones, their execution is not claimed:

| Scenario | Mandatory observation |
|---|---|
| A → B1 → B2 with one FlowRef | After B2 the input features of B1 and B2 are available; the features of A do not return; the body corresponds to B |
| Compatible B1/B2 in the reverse order | The composition of the features is the same; not one paraphrase is lost because of the order |
| The old PairId is sorted before the new one, then the ID are renamed | The executed revision does not change from the lexicographic order of the ID |
| Save → a new object Load without Train | The revision, the positive readings and the negative control are preserved together |
| Load → the next compatible B3 | B continues, and not A anew; the dose of the training is explicitly accounted for |
| An old ambiguous checkpoint A+B without an order | There is no silent choice of the old body; the cause of the ambiguity is visible |
| The restriction by revision is switched off | Exactly the test of the up-to-date body must turn red; a match of only the number of pairs is not sufficient |

The training scenario keeps the budget already proposed: **5 one-element batches = A + the competing route C + B1 + B2 + B3**. Five states for reading: after A/C, after B1, after B2, after Save/Load without Train, after B3. On each one the same five requests set in advance: the paraphrases B1/B2/B3, the route C and the negative request; in total 25 readouts, 1 save, 1 load. The expectations of each state are fixed before the execution; the future B3 before its lesson is not counted as learned merely by the name of the request. The former 9 tests keep a separate, historically assigned expense.

Permutation/renaming of IDs, the merge comparison and the ambiguous legacy scheme are separate structural checks with Train=0; disclose their import/load calls and readings separately, do not hide them in the 25 scientific readings. Mutation runs are separate attempts with their own full expense. If a new scientific set beyond the named one is needed, first assign its dose separately. Do not remove the negative checks of compatibility and no-leakage that are already in force.

### The neighbouring boundary of an empty/unconfirmed neighbour

`OrchestrationKnnStore.Jaccard`:69–78 now gives 1.0 to two empty sets. A text of punctuation alone can be a non-empty string and have empty tokens. The search itself also does not exclude a zero intersection. Empty lexical information is not a confirmation of the route. This is a separate row of the repair of the common store/caller, not a ground to lower the threshold of the current learned grounding. Before the change record the distinction: the similarity empty/empty, the absence of a neighbour, a weak neighbour and a permitted fallback. Check the ordinary Mode2 caller, empty/punctuation requests, a positive non-empty example and a negative pair of another route; do not claim native reachability only by the Jaccard formula.

**The condition of the acceptance:** the source and the checkpoint of one candidate, the build/discovery/assigned tests of the same DLL, the positive and negative readings through the ordinary consumer, a mutation of the filter of the active revision, a full accounting of the dose and the final result of the runner. The Python model of the predicate from the audit explains the defect, but does not replace this acceptance.

---
