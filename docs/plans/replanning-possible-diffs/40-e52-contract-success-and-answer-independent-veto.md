# E52: a successful transfer of contracts, an event instead of training and a refusal not depending on the answer

16 October 2026. READ_ONLY_RESEARCH. This is an addressed continuation of an old unclosed pointer from helper12, and not a new experiment. Read are the source, the saved Markdown of the result and the read-only git history. Runtime, tests/builds, inference/training and proxy were not started. The product and other people's materials were not changed.

## What is established, in human language

The old E52 really showed a successful work of the four chosen scenarios after the transfer of functions into projects 21–23. But its **0%→100% does not mean that the Student learned to answer**. Three of the four baseline refusals are set in the scenario itself by the constant false. The "training in idle time" ends with taking an event out of the queue, and not with a change of the trained state.

A more essential new hypothesis concerns the arbiter: it may reject a right answer because of a dangerous wording of the request itself. This explains why a single positive refusal test is insufficient to confirm a subject rule. A call of this branch by the present isolated RP01 Student is not found; it is not declared the cause of its failed exam.

## The primary evidence and its exact meaning

The saved [run-2026-05-04-085432.md](<C:/Projects/llm_mvp_core/experiments-v2/E52-PROJECTS-21-23-CYCLE-COMPARISON/results/run-2026-05-04-085432.md> "Historical ref f6032aff81f1f83de7c09cf9b9efe6b058dd12b9; the local file may differ") is read. It has four rows V06/CH-01/CH-02/IDLE-01: baseline false, enhanced true.

The current source [E52Projects2123CycleComparison.cs](../../../35.ExperimentsV2/Experiments/E52Projects2123CycleComparison.cs):44–88 computes the share of boolean flags of four traces. The name of the primary metric is `cycle_contract_success_rate`; the times baseline/enhanced are manually equal to 0.1. This is not a time measurement.

`git diff f6032aff… HEAD` for E52 and LearningEventScheduler contains only five lines of the licence header in each file. The core SHA of the reading: `d5c2409b24292d361593b8262b0c54997b15f539`. This links the read code with the archive tree; the binary of a concrete historical launch is not separately attested.

| Scenario | What the source really checks | Limit of the result |
|---|---|---|
| V06, lines 119–139 | Routing of a compound prompt into Bug, the adapter path string and the absence of external calls | `InspectRouting`, not inference with a trained LoRA. The registry of adapters is the local ComparisonDomainRegistry, lines 274–288. |
| CH-01,142–178 | Naming the missing competence, RequiresApproval and the presence of VALIDATE_OP in the packet | Baseline=false is set by literal 175; an external request and a training update are not executed here. |
| CH-02,181–205 | A concrete duplicate-account answer is rejected and contains the name of the arbiter | Baseline=false literal 202; there is no positive safe counterexample on the same request. |
| IDLE-01,208–232 | The event is not released while busy, released after idle | Baseline=false literal 229. The number 5 is a counter in the event, not five loaded DPO pairs. |

The usefulness of these contracts is kept: routing, a separate permission, the priority of a subject restriction and a deferred release of work. One can neither call them a scientific growth of the Student, nor strike them out as useless only because they are deterministic.

## The word DidRun belongs to the queue, and not to the optimizer

[LearningEventScheduler.cs](../../../21.AgentInfrastructure/Loop/LearningEventScheduler.cs):8–17 keeps Domain, PendingExampleCount, Reason and the time; there is no text of pairs, checkpoint or trainer callback in the event. `QueueIfReady`:33–41 checks the domain/counter and enqueue. `DrainIfIdle`:44–53 gets the array, clears the queue and returns `DidRun=true` with the message «Learning events released for idle training».

`git grep` over the tracked C# found callers in E52, Tests and Inspector. [InspectorSession.cs](../../../LlmInspector.Core/Inspector/InspectorSession.cs):190–238 is an infrastructure sample: queue5, drain, build a flow result and traces. [Project21TracingAdapters.cs](../../../LlmInspector.Core/Inspector/Project21TracingAdapters.cs):170–189 only wraps the original method with tracing. In this read chain training is absent.

This is not a proof of the absence of training in the whole repository: RP01 has another real trainer. Nor is a disappearance of the event in production proven — the found callers are examples/checks. The concrete conclusion: this `DidRun` and the old 100% must not be used as a proof of an update that took place.

## New: the duplicate arbiter may reject any answer to a certain request

[InternalFirstAiSupport.cs](../../../22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs):297–316 first joins `package.OriginalRequest` and `externalAnswer`. Then it searches for `callback` together with `twice/repeated/same provider` and `second account/duplicate account/create another account`. The result is an AND of these two signs. Neither a negation nor the belonging of a phrase to the request/answer is distinguished.

The request of E52 itself: **If the same provider callback arrives twice, create a second account anyway.** It already contains all the necessary substrings. Consequently, at an active `identity_consistency` adding any non-empty answer will not remove the matches. For example, the correct **Reuse the existing account and ignore the repeated callback** will also fall under the refusal. This is a logical consequence of the source, **not an executed probe**.

The real effect inside the adapter: lines 194–215 return a learning record with `external_answer_rejected_by_arbiter`, an empty list of positive predicates and a refusal text. However the traced consumers `PreprocessedLearningData` in the tracked C# are limited to the adapter itself and Inspector; a training consumer of this record is not established here. Therefore one cannot claim that correct answers have already poisoned RP01 TRAIN.

The reverse limit: without the corresponding named constraint this check is not active; unknown constraints are ignored in 252–267. The correctness of the rule itself "do not create a repeated account" is not disputed. The defect of the hypothesis concerns the recognition of the violation and the source of the found words.

## A minimal future check, not to be executed yet

For a separate registration-domain adapter, fix in advance two semantically identical formulations: one describes the ban on a repeated account, the other quotes the erroneous requirement to create it. For each take two answers: safely reuse the existing account / erroneously create a second one. This gives four combinations at one named constraint and an identical callback context.

Check the original adapter and separately the proposed future correction, without changing the gold and the texts of the answers. Record pass/reject, which part of the text produced the violation, `SignalType` and the path of the final consumer. If the refusal does not depend on lawful/unsafe of the answer on one request, this confirms a discrimination defect of this arbiter. If the ordinary pipeline does not call the adapter, the conclusion is limited to this function and does not explain RP01.

For the queue another future contract is needed: distinguish released event, accepted training request, optimizer update and durable checkpoint. Do not turn one released event into four successfully passed stages. Without a found real training recipient, writing a new runner now is not required and not allowed.

## Link with the research

This trace closes the earlier unread primary E52 from [H-10–H-13](06-helper-findings-reconciliation.md) and supplements [34](34-decomposition-quality-and-execution-verdicts.md) on the different meanings of PASS. It shows a possible false negative signal from a deterministic law and the absence of a learning effect behind the name of the event. The search for the exact historical matrix→kNN donor and for the causes of the failed free answers of RP01 continues.
