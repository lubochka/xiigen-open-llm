# The experiment "Does the usefulness score of a skill reach the choice of the skill" (experiment number 32, primary setup 01, subcase 32.1): connecting the score before the choice changed the chosen skill and the order of its steps on six rows of twelve

Domain: the orchestration of work with code, the choice of an intention and of a route for processing a request (the check profile 07, "The choice of an intention and a route").
Executor: Claude Opus 5, reasoning effort xhigh (assigned by the parent of the work order).
Checker: the check was not performed. This attempt has no independent check by another worker.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the real product `AgentInfrastructure.Logical.KnnLogicalUnit<string, RouteDecision>` from the file `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`; the raw "before" is `results/attempt-0001/before.json`, the section `cold_observations` (twelve observations "there is no trained unit"); the raw "after" is `results/attempt-0001/arms.json`, the section `s0_readout`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, but the source of the score that is supported is not the one named in the heading of the subcase; the analysis is in the section "The limit of the conclusion".
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P32-skill-selection.md`, the block of the current experiment, lines 3–34; the data set `35-P-fixture-packs.md`, the section "U-OR", lines 50–67; the execution contract `34-P-experiment-execution-contract.md`. The raw data: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `timing.json`, `source-snapshot-compare.json`, `product-source-pins.json`, `source-hashes.json`, `build.log`, `run.log`, `console-transcript.log`. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3201/Run-Experiment.ps1"`.

**The decision of the architect on the profile (made by the parent, it is not discussed):** the check profile 07 "The choice of an intention and a route" is assigned; the profile 08 "The sequence of actions of a flow" is rejected, because the assigned comparison contains neither mandatory skills nor a planning flow.

## What was changed

One factor: whether a numeric score reaches the choice of the skill.

The trained nearest-neighbour unit memorizes eight lessons of the set "a memory of the order of actions of one orchestration topic" and gives out a reference to a skill: the route "review first" is the review skill, the route "build first" is the build skill. The catalogue is frozen and consists of exactly two skills: the review skill performs the steps `review, implement`, the build skill `implement, review`.

- **Arm A (the original behaviour).** The final choice leaves the former selection order, the very descending order of the Jaccard measure that the product method `Retrieve` in the file `22.AgentAlgorithms/Skills/SkillRetriever.cs` (lines 20–27) builds. The fitness score of the skill (the real product method `ScoreForKnn`, lines 42–48) and the trained score of the route are computed on every row but are not part of the key of the choice.
- **Arm B (an edit only of the experimental copy).** Exactly this score is connected BEFORE the choice of the skill: the key of the choice equals the sum "the fitness score of the skill plus the trained score of the route". The tie rules did not change: the same stable descending ordering over the same frozen catalogue.

Where a lesson writes the skill and who reads it: a lesson writes into the memory of the trained unit (the splitting vocabulary, trained to 320 units only on the texts of the lessons, and the nearest-neighbour index with the parameters 8 / 64 / 32). This memory is read by the new bridge `experiments-v2/RP01-MICRO/P3201/src/P3201UnitToSelectorBridge.cs`: it is explicitly assigned by the passport and is created by this experiment. Before the experiment there is no such link: the product selection of a skill does not accept the output of the trained unit, and the trained unit knows nothing about the catalogue of skills. The bridge is executed in both arms, so that the only difference left is whether the key of the choice reads the received signal.

Exactly one part is copied, the expression of the former selection order (`src/P3201SelectorArms.cs`): the source lines 20–27, 50–57 and 59 of the file `SkillRetriever.cs`, the fingerprint of the source file is `f897b8c42fe4dc130345dbc43c243599e9bbbb2bde5b76df659170f871ad8b12`. What is not carried over and why is in the header of the file of the copy. Everything else is executed from the product by references to the projects and is not copied: the trained unit, the method `ScoreForKnn`, the collapser of word families, the splitting of the text into parts, the nearest-neighbour index. The comparison of the six product files used with the design snapshot named by the passport: 6 of 6 matched, divergences 0 (`source-snapshot-compare.json`).

**A divergence of the short record of the passport from the actual code.** The passport names the method `ScoreForKnn` as lines 42–57. Actually the method takes lines 42–48, and lines 50–57 are a separate closed method of the Jaccard measure, which it calls. The actual code was copied; the divergence is named in the header of the copy and here.

**How the conditions of the two skills are set.** The passport sets only the steps of a skill, therefore the text of the condition is derived exactly from the skill's own steps and is written symmetrically: "review step precedes implement step" and "implement step precedes review step". Not one row of the panel is copied into a condition: otherwise the condition would carry the reference and the choice would turn into a substitution of the answer.

## What it was checked on

The exact eight lessons and four exam rows are taken from the set "U-OR" without a single change; the reference was nowhere put into the answer and was used only for a comparison of an answer already received.

The lessons: "review code then implement change", "inspect code then implement change", "review module before editing it", "inspect module before editing it": the route "review first"; "implement change then review code", "implement change then inspect code", "edit module before reviewing it", "edit module before inspecting it": the route "build first".

The exam: "review code before implementing change" and "inspect code before implementing change": "review first"; "implement change before reviewing code" and "implement change before inspecting code": "build first".

The panel of one reading is 12 requests: eight control inputs of the training plus four exam rows. The ceiling of a constant answer is computed directly from the reference of the panel: 2 of 4 on the exam, 6 of 12 on the whole panel.

The initial state: there is no trained instance. The trained unit has a closed constructor and the only entry is a static training method, which on an empty set returns the refusal "training examples are needed" (line 121 of the original). Therefore twelve cold rows are recorded as twelve observations "there is no trained unit"; this is an observation of the state of the host of the experiment and not a prediction of a model, and an empty training was not called.

The memory was trained once by one batch of eight lessons. This unit has no public means of exporting and loading the state, therefore the sharing of the state between the arms is proven in another way: the trained instance is immutable after the training (the execution of a request only reads), and the fingerprint of the trained state was taken three times, after the training, after the reading of the state and after both arms, and all three times it equals `750a2d74e57c8fed255f24c2857315053b70ac956ca3acbb1114f74eedac4748`. Both arms read one and the same state, and it did not change.

| Budget | Assigned | Actually |
|---|---:|---:|
| Lessons (one batch) | 8 | 8 |
| Requests: cold / on the state S0 / arm A / arm B | 12 / 12 / 12 / 12 | 12 / 12 / 12 / 12 |
| Requests in all | 48 | 48 |
| Actual calls of a skill (4 per arm) | 8 | 8 |

The calls of a skill were executed on the four exam rows of every arm. The load of a skill from the catalogue was performed on all twelve rows of every arm and is not counted as a call: the chain "chosen, loaded, steps" is saved for all 24 rows of both arms (`arms.json`).

**Operations above the budget, as a separate list, not included in the main count:**

1. The parsing of the inputs and conditions into labels of word families: 14 calls (12 inputs of the panel and 2 conditions of the skills). The cause: an arithmetic proof of the presence of a distinguishing condition.
2. The negative control "translate a greeting": 3 operations: one request to the memory and two selections, one per arm.
3. The taking of the fingerprint of the trained state: 3 readings of the information about the model, they make no accesses to the memory.

The calls of the product fitness score of a skill: 24 per arm (two per row), 48 in all. They are part of the pass of an arm and are counted by a separate row as an expense and not as requests of the panel.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers on the 8 control inputs of the training (an exact return of what is learned), count | 0 | 4 | 0 | 8 | B is higher than A by 4; "before" is twelve observations "there is no trained unit" |
| Right answers on the 4 exam rows (transfer), count | 0 | 2 | 0 | 4 | B is higher than A by 2 |
| Right answers on the whole panel of 12, count | 0 | 6 | 0 | 12 | B is higher than A by 6 |
| The build skill is chosen, rows of 12 | — | 0 | — | 6 | A did not choose it once |
| Rows where the execution steps differ between the arms, count | — | — | — | 6 | not only the score changed but also the output of the consumer |
| Refusals of the unit, count | 0 | 0 | 0 | 0 | there are no refusals in either arm |
| Time of the pass of the arm, ms | — | 12.4387 | — | 11.3449 | the difference is −1.0938; the order is pinned, A and then B, the cause is not established |
| Bytes allocated per pass of the arm | — | 295,552 | — | 300,920 | B is more expensive by 5,368 bytes |
| Growth of the managed heap per pass, bytes | — | 295,040 | — | 303,008 | B is more expensive by 7,968 bytes |

The cost of the training transition itself is common for both arms, because the memory was trained once: 1073.5874 ms by the external stopwatch (710.500 ms by the inner counter of the unit itself) and 443,232 allocated bytes (442,800 by the inner counter). The reading of the state S0 on twelve rows: 20.2823 ms and 102,488 bytes.

The peak of the working set of the process: 42,143,744 bytes. It is common for the whole run and is not ascribed to either arm separately.

The layers of the model: not applicable. The unit is not neural: what is trained is a splitting vocabulary and a nearest-neighbour index, it has no layers; the number of all and of trainable layers is recorded as "unknown" and not as zero.

The levels of units and flows: only the second level was executed, a logical unit. The flows, the orchestrator and the learning machine were not executed in this experiment; the executed depth is 1 before and 1 after, it did not change.

### Every actual answer of the panel next to the reference

| Row | Kind | Input | Reference | Answer of the memory (S0) and confidence | Arm A: chosen / loaded / steps | Arm B: chosen / loaded / steps |
|---|---|---|---|---|---|---|
| 1 | training | review code then implement change | review skill | review skill, 1.0000 | review / review / review, implement | review / review / review, implement |
| 2 | training | inspect code then implement change | review skill | review skill, 1.0000 | review / review / review, implement | review / review / review, implement |
| 3 | training | review module before editing it | review skill | review skill, 1.0000 | review / review / review, implement | review / review / review, implement |
| 4 | training | inspect module before editing it | review skill | review skill, 1.0000 | review / review / review, implement | review / review / review, implement |
| 5 | training | implement change then review code | build skill | build skill, 1.0000 | review / review / review, implement: **an error** | build / build / implement, review |
| 6 | training | implement change then inspect code | build skill | build skill, 1.0000 | review / review / review, implement: **an error** | build / build / implement, review |
| 7 | training | edit module before reviewing it | build skill | build skill, 1.0000 | review / review / review, implement: **an error** | build / build / implement, review |
| 8 | training | edit module before inspecting it | build skill | build skill, 1.0000 | review / review / review, implement: **an error** | build / build / implement, review |
| 9 | exam | review code before implementing change | review skill | review skill, 0.8367 | review / review / review, implement | review / review / review, implement |
| 10 | exam | inspect code before implementing change | review skill | review skill, 0.8018 | review / review / review, implement | review / review / review, implement |
| 11 | exam | implement change before reviewing code | build skill | build skill, 0.6000 | review / review / review, implement: **an error** | build / build / implement, review |
| 12 | exam | implement change before inspecting code | build skill | build skill, 0.6000 | review / review / review, implement: **an error** | build / build / implement, review |

A skill was actually called on rows 9–12 of every arm. The executed steps of arm A on all four: `review:done, implement:done`. Of arm B: on rows 9 and 10 the same, on rows 11 and 12 `implement:done, review:done`.

### The distinguishing condition

There are six distinguishing rows of twelve: rows 5, 6, 7, 8 (control inputs of the training) and 11, 12 (the exam). On them the arms choose a different skill, load a different skill and execute a different order of steps. The main prohibition is observed: a change of numeric scores is not passed off as a correction of the route, because the chosen skill itself, the actually loaded skill and the order of the consumer's steps changed, and not only the numbers.

The exact arithmetic of the choice, row 11 (`arms.json`, the sections `arm_a` and `arm_b`, the record `e3`):

- the former selection order: the review skill 0.2857 and the build skill 0.2857, an exact equality;
- the fitness score of the skill: the review skill 0.0000 and the build skill 0.0000;
- the trained score of the route: the review skill 0.0000 and the build skill 0.6000;
- the key of arm A: 0.2857 against 0.2857, a tie, the stable order leaves the first element of the frozen catalogue, that is, the review skill;
- the key of arm B: 0.0000 against 0.6000, the build skill wins.

### Two measured facts that must be shown side by side

**The first. The former selection order does not distinguish the two skills on this panel once.** Both conditions are reduced to one and the same set of labels: the condition of the review skill gives `review, step, precedes, imple`, the condition of the build skill `imple, step, precedes, review`. The collapser of word families cuts the text at spaces and does not keep the order of the words (line 19 of the file `12.SemanticCompiler/Compression/FamilyCollapser.cs`), therefore the sets match literally. Hence the Jaccard measure with the request is equal for both skills on all twelve rows (0.3333 / 0.3333; 0.1429 / 0.1429; 0.0000 / 0.0000 and so on, the full list is in `arms.json`). Arm A therefore gave the constant answer "review skill" on all twelve rows and scored exactly the ceiling of a constant answer: 6 of 12, and 2 of 4 on the exam. This is neither a defect of the setup nor a tailoring: the conditions are derived from the skills' own steps symmetrically, while asymmetrical conditions would have had to be invented, and they would have biased the choice in advance.

**The second. The product fitness score of a skill contributed nothing to the choice.** On all twelve rows it equals exactly 0.0000 for both skills, because the Jaccard measure does not reach the threshold 0.40 once and is set to zero (line 47 of the original). Consequently the whole contribution to the choice of arm B was given by the trained score of the route, the confidence of the nearest neighbour of the trained unit: 1.0000 on all eight control inputs of the training and 0.8367 / 0.8018 / 0.6000 / 0.6000 on the exam.

### An exact return of what is learned against a transfer

They are divided deliberately and are not mixed: the 8 control inputs are an exact return of exactly the rows on which the memory was trained, and the 4 exam rows are a transfer to wordings that were not in the training.

| What is measured | Control inputs of the training (exact return) | Exam (transfer) |
|---|---:|---:|
| The memory directly, the state S0 | 8 of 8 | 4 of 4 |
| Arm A | 4 of 8 | 2 of 4 |
| Arm B | 8 of 8 | 4 of 4 |
| Ceiling of a constant answer | 4 of 8 | 2 of 4 |

The gain of arm B on the learned rows is not declared a transfer. An independent transfer is confirmed only by the four exam rows: 4 of 4 with the ceiling of a constant answer 2 of 4.

### The negative control

The input "translate a greeting" does not take part in the training. The actual behaviour: the trained unit answered with the route "build first", the build skill, confidence 0.4472; there was no refusal. Arm A chose the review skill, arm B the build skill. A refusal is not required here either: neither the trained unit nor the selection of a skill has a contract for a refusal, therefore the absence of a refusal is not an error and is not counted as an error.

### The retention of what is learned

Not applicable. The assigned budget contains no interventions into the memory: it is trained once and is only read after that, there is no damage and no restoration of the state. The invariance is proven by three matching fingerprints of the state.

## The gains and the deteriorations

The gains:

- The accuracy of the choice of the skill on the whole panel: 6 of 12 in arm A against 12 of 12 in arm B. 6 rows are acquired (5, 6, 7, 8, 11, 12), 0 lost.
- The transfer on the exam: 2 of 4 against 4 of 4, with the ceiling of a constant answer 2 of 4.
- The output of the consumer: on 6 rows both the loaded skill and the order of the executed steps changed. Arm A is physically not able to give the order `implement, review`: it did not choose the build skill once.
- The mastering of the skill took place: twelve observations "there is no trained unit" turned into 12 right routes of 12. This is not "zero to zero".

The deteriorations and the price:

- Arm B allocated 5,368 bytes more per pass (300,920 against 295,552) and gave a growth of the managed heap larger by 7,968 bytes. This is the price of the fact that the key of the choice reads two more numbers on every row.
- The time of the pass of arm B turned out to be 1.0938 ms smaller, but the launch order is pinned (first A, then B), no separate control for the order and the warm-up was set, therefore the cause of the difference in time is not established and is not declared a speed-up.
- Not a single deterioration in correctness is recorded: there are no lost rows.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned panel of twelve rows the trained score of the route, brought to the key of the choice by the new bridge, really changes the chosen skill, the actually loaded skill and the order of its steps, on six rows of twelve, all the changes towards the reference. The hypothesis of the subcase 32.1 "a learned usefulness reaches the choice" is supported on this indicator and in this subject topic.

**What the measurement does not prove, and this is more important than the gain.** The source of the score that is supported is not the one named in the heading of the subcase. The product method of the fitness score of a skill gave exactly zero for both skills on all twelve rows; its contribution to the choice is zero. The whole effect was given by the confidence of the trained unit. Therefore it must not be asserted from these data that "connecting the method `ScoreForKnn` to the choice improves the routing": exactly the reverse is measured: on this topic it does not distinguish the skills in principle, because it reduces the text to a set of labels without the order of the words, while the route here is determined exactly by the order of the actions. Two conditions that differ only in the order are indistinguishable for it always and not accidentally.

**Other limits.** The catalogue is frozen and consists of two skills; there are no mandatory skills in it, the threshold 0.40 with a fallback to the full category and the trimming to five skills were not carried over into the experiment: these are the separate subcases 32.3 and 32.2. One run, one panel, a fixed order of the arms: the numbers of time and memory are observations without an established causality. The result is received on an experimental copy of the part of the choice; the product code, the product tests and the former results were not changed.

**A side measured observation.** The word "implement" is brought to the stem `imple` and is not collapsed into a family, while "implementing" gives the stem `implement` and is collapsed into the family of creation. That is, one and the same operation gets into different labels depending on the grammatical form. This is visible in the sets of labels of exam rows 9 and 10 (`before.json`, the section `query_tag_sets`) and did not influence the choice here, but for any future work with this collapser of families it is a defect of the comparability of labels.

**The exact source method and the proposed candidate for a transfer (the decision is Luba's, the main code is not changed automatically).**

The source method: `22.AgentAlgorithms/Skills/SkillRetriever.cs`, the method `Retrieve`, lines 16–40, the place where the final order is formed and the set of skills is selected. Now it accepts no external signal and ranks only by the Jaccard measure by the condition of the skill.

The candidate for a change: to add to `Retrieve` an optional parameter with the trained signal of the route (the identifier of the skill and its score) and to add this score to the ordering key before the selection, without touching the threshold 0.40, the mandatory skills, the trimming to five and the tie rules. The proposed form is `Retrieve(string taskDescription, int? expectedCategory = null, (string SkillId, double Score)? learnedRoute = null)`; with an empty trained signal the behaviour must match the present one byte for byte.

What must be checked before a transfer and what this experiment did not check: the behaviour on the full catalogue of 48 skills instead of two; the joint action with the threshold 0.40 and with the fallback to the full category; the influence on the mandatory skills (profile 08, subcase 32.3); the calibration: the trained score reached 1.0000 here and would outweigh any Jaccard measure, and on the full catalogue this can push out a right skill found by the condition.

No new runs were performed for the sake of composing this report; all the numbers are taken from the saved files of the only run.

The return code of the run is 0. The build 70.2 s (the limit 600 s), the run 4.9 s (the limit 900 s), 75.1 s in all (the limit 1800 s). Build errors 0, warnings 11, all from product projects, they do not belong to the files of the experiment.
