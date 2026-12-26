# Check of the numerical accuracy of the experiments — 12 November 2026

**Conclusion:** in the checked saved rows the arithmetic of the main results agrees. At the same time, the training result, the influence of the factor, the limit of the constant answer and the price of the full run remain different quantities. The current P52 generator still passes off the cold score as the limit of the constant answer; P49 wrongly describes part of the familiar inputs as not presented. The corrections of P58 are already in the current generator, and they must not be declared missing again because of an old saved receipt.

This is an independent numerical fragment of the current audit, not a new run of experiments in C#. **41 exact input Git blobs** were checked, **264 checks of consistency of identities and rows** were performed. The numbers of successful checks do not mean that the scientific and product remarks below are closed.

Source slice of core: `dcb931773147267c8864a532351d22b4c351265b`. Checker: internal agent `/root/evidence_review`; the actual model is inherited from the current GPT-6 session; model `gpt-5.5` is not claimed. This checker created no subagents; commit/push is performed by the parent after the check. No changes of the product, C# tests, frozen raw, cards or branches were made by this package.

## 1. What is reproduced from the actual rows

| Experiment and attempt | Independent recount | Admissible conclusion |
|---|---|---|
| P48 / 0003 | Both arms 12/16; EXAM 3/4; TRAIN-control 9/12; constant ceiling 6/16; input-only ceiling 12/16 | On this panel the maximum of a function of the actual input is reached. This is a limitation of the panel. In the third attempt the assigned arm of increased weight was not run; instead, a control of the mechanism is designated separately. |
| P49 / 0003 | Cold 6/16, warm 11/16. On the group NEW_PROJECT_B cold 6/8, warm 7/8. On the old TRAIN, warm 6/6 after preparation → 3/6 after new training | There is a measured gain on the named group and a loss on the conflicting old rows. This is not proof of an overall improvement or of acceleration at an equal full price. |
| P50 / 0002 | Cold consumer 2/4; name/overlap 2/4; learned edges 4/4; constant journal ceiling 2/4 | The narrow positive result is reproduced from the saved journals/edges/gold. In the saved restore 16/16 answers, train calls=0; a new restoration process was not run here. |
| P52 / 0002 | Answers 0/4 → 4/4 and 4/4; correct tense-address 2/4 cold, 1/4 A, 3/4 B. Both mathematical constant ceilings equal 2/4 | The factor improves the address but does not change the answers between the arms. The metrics field with ceiling=0 is wrong and stays so in the current writer. |
| P58 / 0002 | TRAIN 0/8 → 8/8; EXAM after setup 0/8; after correction A/B/C 1/8 each. True constant ceiling 1/8; usable counterexample 0→1 | There is acquisition of the presented lessons; the usefulness of the rejected content differs; an EXAM improvement from the choice of rejected is not shown. The A/B answers coincide; the recorded state hashes after correction are equal. |
| Wiki WC01 / 001 | Updates by epoch: 2,2,2,1, then 14 zeros; 7 updates, 144 presentations; 3 975 double parameters of the replay matched the saved snapshot bit for bit | For this specific fixture four epochs are active. Neither the speed of the native product nor a universal number of epochs is measured by this. |

The table was recounted from [the pinned inputs](codex-experiment-inputs.json) with a new [script](codex-experiment-recompute.py); the full result is [codex-experiment-recomputed.json](codex-experiment-recomputed.json). In the script the correctness of rows is computed anew from answer/gold or journal/gold, and the saved flag `Correct` is reconciled with the result. It is not the only oracle.

### Two important limits of the numbers

**P48:** identical final 12/16 do not mean identical answers. **6 of 16 answers** differ between the arms. Therefore the equality of the score must not be carried over to an identity of behaviour. In the current test source, before the two arms there is one more genuine `TrainStep` for the gradient oracle: 4 800 arm steps + 1 oracle step = **4 801 steps of the selected main Fact**. This is a conclusion from the execution of the source, not a new runtime counter. [Source](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs#L461-L518).

**P49:** 7/8 versus 6/8 is the group of rows of project B, while 11/16 versus 6/16 is the whole panel. On the group `NEW_ONLY` both arms have **3/4**, and the constant ceiling of this same group is also **3/4**. The name of the group means novelty relative to the warm set; it does not prove the absence of these inputs in the new training. For the actual EXAM, the cold arm has input overlap **3/4**, pair overlap **2/4**; warm+new has **4/4** for both. These denominators and ratios must not be merged into «new examples».

## 2. Current remarks and the specific acceptance of the repair

### E01 / former F06: P52 keeps writing a wrong limit

Now the writer uses `cold.Count(row => row.AnswerCorrect)` inside `предел_постоянного_ответа` (limit of the constant answer). On the actual panel cold=0, while the two variants of the correct answer occur twice each, so the best unchanging answer gives 2/4. The code and the saved error coincide; this is a **confirmation of an open remark**, not a new finding. [Writer lines](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L488-L518).

Repair: derive the answer ceiling from the same panel and the same OrdinalIgnoreCase comparison with which the answers are scored; compute the tense ceiling separately from the gold tense. Leave the cold score as an independent observation. Link the new summary to the historical input hash, without overwriting the frozen attempt-0002 and without repeating training for the sake of renaming.

Acceptance: fixture cold=0/4, answer ceiling=2/4; the variant gold histogram 3+1 gives 3/4; the same answer for all gold gives 4/4; an empty panel gives an explicit refusal, not an accidental zero. A change of cold answers with unchanged gold does not change the ceiling.

### E02 / former F07: P49 confuses a new input and a new pair

In `ComputeOverlap` both numerical measures are computed, but the text classification is chosen only by the coincidence of the pair. The branch `inputAndTarget == 0` calls the inputs unfamiliar, although they may fully coincide with TRAIN and differ only in target. In the current corpus the row e-t1=(0,1) has the familiar cold input 0, which was trained with target 3. [Current helper](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/experiments-v2/RP01-MICRO/P4901/src/FinitenessGovernedVerdict.cs#L239-L268).

Repair: three mutually exclusive groups — exact pair seen; input seen/target new; input unseen. State the TRAIN set of the specific arm. Separately keep the old figures and the date of the correction of the verbal conclusion.

Acceptance on the current EXAM: cold **2+1+1**, warm **4+0+0**. Control: changing only the target of a seen input does not increase the number of unseen inputs. Full accuracy, recall and novel-input score are published as separate rows. No new training is required for this arithmetic edit.

### E03 / former F10: the returned loss and the used gradient describe different functions

In `ProbeNeuralNetwork.TrainStep` the reported loss is bounded from below by the probability 1e-7; the gradient remains the unclipped softmax cross-entropy. At logits [0,-20] and target=1 one gets probability 2.0611536181902033e-9, reported loss **16.11809565095832**, stable CE **20.000000002061153**. The derivative of the clipped loss in this area equals zero; the used target component of the gradient is approximately **−0.99999999794**. This is an independent scalar counterexample; C# was not run here. [Source](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs#L71-L110).

Repair: compute the loss with the stable log-sum-exp formula from the logits, consistent with the gradient; a diagnostic cap, if the display needs it, does not replace the training objective. Acceptance must include saturated logits, the ordinary area and finite differences over all trainable blocks, with a named dtype/tolerance. The P48 oracle, which checks W2 of one step in the ordinary area, does not close this saturation boundary.

### E04 / former F11: WC01 performs 14 full epochs without updates

The source goes through 18 epochs every time; a zero-update epoch does not stop the loop. A new replay that repeats the method of the former audit reproduced the snapshot: 4 active, **14 completely empty** epochs. This corrects the applicability of the phrase «11 of 18» from the user's list: here it is about another precisely named fixture, not a universal result of all runs. [Train](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L58-L99).

In the current deterministic algorithm, after a full epoch without updates the state stays the same; a repetition of the same order of inputs will again change nothing. The repair may stop the next loop by the counter of real updates while keeping the maximal cap. «Four epochs» must not be assigned globally on the basis of one fixture.

Acceptance: exact preservation of weights/predictions on this fixture, a set that reaches zero-update later, a set without zero-update before the cap and an empty TRAIN with an explicit contract. Count presentations/updates/epochs separately. Measure an additional native saving of time/allocations separately; it is not estimated here.

### E05 / former F13: P58 needs a full count of the main Fact

The current main Fact trains setup-probe once, then each of the three arms repeats the setup and submits a correction. The statically reachable price of main: **24 + 3×24 + 3×3 = 105 TrainOnExample**. Read path: cold/setup 16, TRAIN-control 16, three EXAM 24, in total **56**. «24 setup and 3 corrective per arm» is admissible as a local budget, but not as the full price of the experiment. [Setup and TRAIN-control](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L610-L652).

Repair: run-local counters of main setup, arm setup, corrections, model reads and instrument controls. Obtain all final numbers from the actual operations. Separate Facts and the full test class have their own totals, not attributed to main. Acceptance must detect an added hidden setup call and a zero correction when there is no erroneous row; the outer terminal must keep the failure if an early assert interrupts the path. The last problem belongs to F04 and is analysed by the root.

## 3. What is already corrected and must not return to the list of new defects

In the current P48 the numeric verdict takes non-finite state/loss into account; in P49 the finite validator distinguishes the recorded negative controls from clean arms. This package does not make a new native proof of all their branches.

The current P58 has a separate `ComputeConstantAnswerCeiling` and serializer/receipt path; the ceiling is computed independently of cold. The saved `attempt-0002/metrics.json` and `before.json` have the old scheme. They are the history of the former execution. Their mismatch with the new source does not prove that the correction is absent and does not permit rewriting the historical files. A new published attempt must state the source/dll/run identity and a comparable actual output. [Current ceiling](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L252-L324).

In the checked P50 saved rows no arithmetic reason was found to cancel the narrow gain 2/4→4/4. The restore history with 16 rows is consistent inside the saved file. A check of the actual model bytes, import by the current product and the completeness of the negative guards remain separate questions; this table does not close them.

## 4. Requirements that must be carried over to the other cards

1. **Name the measured object and the denominator.** Separately the answer, the lesson address, the usability of rejected, TRAIN recall, novel input, whole-product cost and helper cost. Do not put the cold score in place of the ceiling.
2. **Record the relation to the TRAIN of the specific arm.** A change of the label, sourceId or project name does not make the actual input new.
3. **Count all calls.** Preparation, numeric oracle, controls and the repetition of setup are part of the full expense. Local counts are kept as separate fields.
4. **Distinguish a source fix from an observation.** A corrected writer, an old frozen output and a new native run are three different states.
5. **Do not replace the limitations of a metric with an overall score.** A useful address gain is kept even with a zero answer delta. Recall is not called generalization, and an identical score is not called identical answers.
6. **Tie a transfer to the current caller.** An old portable script checks its own pin; a match of 8 of 9 blobs does not make the whole calculation current.

The last item was checked here directly: the old `recompute_product_measurements.py` is pinned at 55cfd9d; the current `TranslationPhraseCompositionPlanner.cs` has blob **8e4485b** instead of **44398e8**. Its former common manifest must not be silently declared current. P54/current helper/wiring is checked by the parent separately; the present package does not replace this check with the old Python model of the planner.

## 5. Reproduction and limitations

    python <audit-dir>/codex-experiment-recompute.py --core <pinned-core-root> --output <new-output.json>

Python 3 with the standard library and the exact inputs from the manifest are needed. The script does not download files, does not start a subprocess, does not call Train/Predict/Flow/Load of the product, does not depend on Python `assert` and refuses on an existing output or a mismatching blob. At the end it checks that all inputs are unchanged.

The materialisation from GitHub initially revealed a change of line endings by the apply_patch tool. Before the recount, all 41 inputs were restored from the exact GitHub content and checked by Git blob SHA. The historical remote files were not changed. This is a correction of our reading, not a defect of the repository.

Read: experiment-design in full; debug-session in full; the main five steps of code-examination; test-integrity §§ «learning test», freshness and core principle; qa-session-type §§ inputs/protocol/severity; architecture classifier §§ authority/freshness/route; plan-review §§ deterministic-evidence firewall and audit sufficiency. A full reading of all the huge AGENTS/CLAUDE/plan-review and of all skills is not claimed. The exact source sections and the saved observations listed in the manifest were used.

**Not performed:** native C#/PowerShell, training or restoration of models in the product; a re-check of all 131 experiments; measurement of speed/memory; an independent reproduction of the binary corruption of ROW124; all-block gradient verification. WC01 uses the former source-equivalent replay method and a new run of the calculation, so it is not called a second independent implementation of the algorithm.

**Status of the package:** the numerical audit of the named sample is done, the open defects are confirmed; product acceptance remains open within the named limits. None of E01–E05 is passed off as an already performed repair or as a new, previously unknown finding.

