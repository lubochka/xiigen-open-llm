# A neighbour of another flow confirms the confidence of the chosen flow

## Verdict and the limit of the proof

**A separate mechanism of mixing the owners of evidence in `TryGround` is confirmed: a positive neighbour of FLOW-02 is added to the score of the chosen FLOW-01, although FLOW-01 has zero similarity to the original query.** The counterexample was traced through the sources up to the ordinary `OrchestrationPlanMachine.GeneratePlanAsync`, including the genuine classifier and composer. A manually passed `HumanIntentContract` is not needed for this.

This is **a statically derived reachable path and a performed arithmetic recount**, not a performed C# test. The .NET SDK is absent; training, GeneratePlanAsync, save/load and plan execution were not run in this check. The number 0.966667 is the result of the product's formula, not a measured accuracy and not a probability of correctness.

Core `dcb931773147267c8864a532351d22b4c351265b` was checked. The six sources in [the recount](codex-flow-confidence-recompute.py) were checked by Git blob SHA before and after the calculation. [The JSON](codex-flow-confidence-recomputed.json) contains nine analytical cases, full inputs, tokens, scores and an explicit `native_runtime_executed=false`. Card 48 was separately reconciled with blob `287143d663d1c8bdf9e4c984836ef14b24f65217` of the same pin.

**The novelty is limited.** In [the board B12:285–297](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md#L285-L297) a negative pair of another route is already planned; its main analysis is empty/empty, zero overlap and the PairId order. In the reviewed audit of 11 November, the repair-plan, followup/addendum, the board B12 and card 48, exactly this numerical counterexample was not found: **a foreign positive neighbour changes the admission of the chosen flow before the body is read**. This is a new concretisation of the known neighbouring boundary B12, not a claim of full uniqueness in the whole history of the repository.

The former FIX-IM is correct: the body found belongs to the chosen route. This check does not cancel its acceptance and does not reopen the experiment IDENTITY-M1-01. Card 48:125 explicitly required keeping the global search for TryGround — so the plan must be explicitly clarified, rather than declaring the conscientious execution of the old narrow repair an error.

## Sources and the real chain

All links below are pinned at one source SHA.

| Link | What is established in the source |
|---|---|
| [HumanIntentBoundaryClassifier:12–32,48–92,111–117](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/HumanIntentBoundaryClassifier.cs#L12-L117) | `FLOW-01` is recognised as a span and normalised into AllowedFlowScope. No early special branch fires for the chosen prompt. |
| [TrainOrchestrationBatchAsync:195–205](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/OrchestrationPlanMachine.cs#L195-L205), [PromptFlowGroundingModel.Train:17–62](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L17-L62) | Two ordinary Mode1 lessons with different PairId/FlowRef get into the KNN and the weights. Neither an import of fake weights, nor a damaged snapshot, nor a change of the target revision is needed. |
| [BuildWeights/Query:254–328](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L254-L328), [Tokenize/Jaccard:62–78](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/OrchestrationKnnStore.cs#L62-L78) | The prompt gives input features, FlowRef gives scope features; the tokens are unique. The query contains prompt, allowed scopes, requested spans, constraints. |
| [TryGround:70–148](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L70-L148) | Choice by input+scope; on a tie the larger scope wins. Then the two-argument search on line 115 checks the neighbour **without FlowRef**. |
| [GeneratePlanAsync:73–137](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/OrchestrationPlanMachine.cs#L73-L137), [AllowsLearnedGrounding:490–498](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/OrchestrationPlanMachine.cs#L490-L498) | A confidence of no less than 0.75 and an allowed chosen FlowRef let the learned branch through. The owner of the neighbour does not take part in this check. |
| [FindLearnedPair:154–168](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L154-L168), [composer:10–35,111–116](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/TrainedRouteComposerUnit.cs#L10-L116) | The body is already correctly limited to the chosen FlowRef. The composer outputs its title and the full PlanText. This is exactly the observed output of this task; the execution of the steps by an external executor is not proven. |

## A counterexample that reached the ordinary GeneratePlanAsync

This is a proposed small synthetic fixture, not found historical TRAIN rows. Each pair has `Mode=Mode1LearnedFlowGrounding`, `Chosen.FlowRef=FlowRef`, a separate immutable PairId, `IsHeldOut=false`; chosen title/body are distinguishable. The expected fields are filled according to the contract of the pair and are not fed into the query. One lesson per flow; there are no revision conflicts.

| Pair | PairId | FlowRef | Prompt | Unique marker of PlanText |
|---|---|---|---|---|
| A | witness-a | FLOW-01 | alpha | ALPHA_BODY_ONLY |
| B | witness-b | FLOW-02 | beta | BETA_BODY_ONLY |

Query: **`beta FLOW-01`**. The original variant `route-a` from the hypothesis was replaced by the recognisable name FLOW-01 precisely to check the facade. The classifier gives:

~~~json
{
  "Kind": "KnownFlowPlanning",
  "AllowedFlowScope": ["FLOW-01"],
  "ForbiddenFlowScope": [],
  "PhaseScope": [],
  "RequiresApprovalGate": false,
  "RequiresSaveState": true,
  "HumanConstraints": [],
  "RequestedFlowTextSpans": ["FLOW-01"]
}
~~~

BuildQueryText creates `beta FLOW-01 FLOW-01 FLOW-01`. Repetitions do not increase the weights: Tokenize returns the set **{beta, flow, 01}**. `FLOW-01` gives the scope tokens {flow,01}, `FLOW-02` gives {flow,02}.

| Candidate | Matched input tokens | InputScore | ScopeScore | Sum |
|---|---|---:|---:|---:|
| A / FLOW-01 | none | 0 | 2 | 2 |
| B / FLOW-02 | beta | 1 | 1 | 2 |

On a tie of the sum, A wins by ScopeScore2>1. This is not a dependence on the order of addition or on PairId: the reverse order B,A in the recount gives the same result.

**State with A only.** Jaccard({beta,flow,01},{alpha})=0. The global nearest neighbour is A with the value 0. TryGround returns null; GeneratePlanAsync goes into Mode2, where the Mode2-store in this fixture is empty. The learned body of A is not output.

**State A+B.** A and its own features did not change. The global neighbour is now B:
Jaccard({beta,flow,01},{beta})=1/3. Substitution into [the current formula:330–346](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L330-L346):

~~~text
min(1, 0.70 + 2 × 0.10 + (1/3) × 0.20)
= 29/30
≈ 0.9666666666666666
~~~

Both existing thresholds are passed: 0.50 in TryGround and 0.75 at the facade. AllowedFlowScope contains A, so AllowsLearnedGrounding allows A, although B is not part of this scope.

After that, BuildRuntimeEvidenceFeatures(A) gives {01,alpha,flow}. For the body lookup alpha is added; its query becomes {01,alpha,beta,flow}, Jaccard with A=1/4. FindLearnedPair is already limited to FLOW-01 and returns A. The composer prints `flow_ref=FLOW-01`, confidence rounded to 0.967 and **ALPHA_BODY_ONLY**. Neither the foreign body B nor a violation of FIX-IM is needed for the counterexample. The additional similarity of the body lookup is not an independent confirmation of the query: alpha got into it from the chosen weights.

| Analytical control | Current formula/call | Proposed flow-scoped witness |
|---|---|---|
| Only A; beta FLOW-01 | Mode2, learned body absent | the same result |
| A+B; beta FLOW-01 | LearnedFlowGrounding A, confidence29/30, bodyA | Mode2, learned body absent |
| A+B; alpha FLOW-01 | LearnedFlowGrounding A, confidence1 | the same result |
| A+B; beta FLOW-02 | LearnedFlowGrounding B, confidence1 | the same result |

These four rows are a calculation from the sources. They must not be written into a native receipt as a run that took place.

## How to strengthen the card and what exactly to repair

**Proposed invariant:** after f is chosen, the neighbour score accepted as positive evidence of this choice must be obtained among the Mode1 pairs of the same f. Adding a lesson of another flow must not turn f's own zero evidence into positive evidence. The owners of the candidate, of the confidence witness and of the body must be observable separately.

The minimal form of the repair is to use the already existing overload in TryGround:

~~~csharp
var nearest = _knn.FindNearestWithScore(
    queryText,
    PairMode.Mode1LearnedFlowGrounding,
    best.FlowRef);
~~~

This is a proposal, not a change that was made. Keep the candidate ranking, the query construction, the finiteness of the numbers, the condition nearest.Score>0, the current formula and both thresholds. Do not add flow or gold-body to the original query. Do not fall back to the global neighbour when the same-flow neighbour is absent/zero. The already implemented FlowRef filter in FindLearnedPair is kept.

In [card 48:125](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/48-learned-route-body-identity.md#L125), clarify with a date that keeping the global search was the boundary of the former body-only FIX-IM; the new separate control closes the trust in a foreign neighbour. In B12, name this ordinary witness so that it is not replaced by a single empty/empty test. In card 15, keep the boundary: this is not a correction of the active revision; the fixture has no change of chosen within one flow. A future revision repair must decide separately whether the confidence witness is part of the membership of the active revision.

Such a repair does not prove the semantic relevance of each same-flow lesson and does not calibrate confidence. The scope tokens still take part in the query and the score. It closes the specific mixing of FlowRef, not the whole task of grounding quality.

## Proposed native acceptance — UNRUN

The new test must call the public `TrainOrchestrationBatchAsync` and `GeneratePlanAsync`, must not substitute the contract and must not edit weights/checkpoint manually. Record before execution the literal A/B, source+assembly SHA, the positive/negative oracle and the full expense. `ExpectedIntentKind` for the training prompts alpha/beta is ImplementationExecutionRequest; for the query with FLOW-01 the classification KnownFlowPlanning is expected. The body and the title are set directly in the fixture; expected is not obtained through the candidate SerializeChosen.

One small package can be executed with **2 single-element batches / 2 pairs / 2 calls of PromptFlowGroundingModel.Train**, **17 GeneratePlanAsync**, **2 SaveCheckpointAsync**, **5 LoadCheckpointAsync**:

| Stage | State/operation | GeneratePlanAsync |
|---|---|---:|
| Original code, preparation of A | Train A; negative query and positive A; save S-A | 2 |
| Original code, preparation of A+B | Train B; negative query, positive A, positive B; save S-AB | 3 |
| Candidate | Load S-A; negative and positive A | 2 |
| Candidate | Load S-AB; negative, positive A/B | 3 |
| Separate fresh candidate | Load S-AB into a new object; the same 3 queries | 3 |
| Reverse mutation | Bring back only the two-argument global lookup; load S-AB; negative must turn red | 1 |
| Restored candidate | Load S-AB; negative and positive A/B | 3 |
| **Total** | **The training states are prepared once; after load Train=0** | **17** |

On the original code the negative query A+B must violate the independent oracle. Therefore first collect the actual outputs of all three queries of this stage, save S-AB and its receipt, and only then present the distinguishing failing assertion or complete the baseline with an explicitly recorded expected FAIL. If the assertion interrupts the stage before saving, further candidate loads are impossible and the package remains INCOMPLETE. This order does not change the oracle and does not turn the observed baseline FAIL into a PASS; it keeps the material for the already assigned comparison without a repeated Train.

Compare before/after RouteMode, FlowRef, confidence, the full title/body and warnings. The negative oracle is the former Mode2 without ALPHA_BODY_ONLY/BETA_BODY_ONLY; the positive ones are each pair's own full learned payload. Record the actual candidate score and the owner of the witness by test diagnostics; do not add a public production API for the sake of the report. The absence of an observation mechanism does not justify invented runtime fields: in that case keep separately the cause proven from the source and the real public results.

This is an addressed check of the link between memory and reading, not a new neural acquisition programme. There is no BPE/Grammar/teacher/neural Train in the listed sources of this path. The expense of the existing regression classes is disclosed separately; it is not hidden inside the 17. If an additional order of lessons or a case of another scope is needed, assign separate calls before the run. Saved evidence is not overwritten.

## Reproduction of the performed recount

~~~bash
python docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/codex-flow-confidence-recompute.py \
  --core . \
  --output /tmp/codex-flow-confidence-new.json
~~~

Run from the core checkout of the named pin; the output must be new. The script would refuse on a mismatch of any of the six source blobs and does not overwrite an existing output. In the current check it completed successfully: 6 checked source blobs, 9 analytical cases, native calls0. It uses only the ASCII part of the tokenizer; the C# regex of the classifier is read from the pinned file and evaluated by Python only on these simple ASCII inputs. This is a deliberate limit of the portable calculation, not a .NET equivalence of the whole implementation.

