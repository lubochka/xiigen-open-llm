# 38. The training repeat of the panel 04–07: SAVED-STATE-PANEL-LEARNED-02

<!-- EXECUTOR-CONTEXT-120:START -->
## Mandatory entry before a new audit or assignment

[Contract 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

Before any action read the chosen card in full and its local section 120, source/raw and the actual route producer→ordinary caller→learner→consumer; local HEAD, published SHA and dirty bytes are distinguished. The lists of skills below are additional, not an exemption from the full fresh stack of 120. The historical Tier3/vocab/split/UI/Git/model rules do not extend the current passport and authorization.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.

**Preserving the setup:** do not repeat an exact recorded result; an old NOT_RUN does not rank above the current Q row. The full outer/nested budget and the independent gold stay with the card; a recount of raw data/a structural guard with Train0 does not replace the mandatory training cycle and does not get a fictitious Train. The executor must not invent commands, API and filters. The entry is mandatory also in the passed prompt of the chosen ID.
<!-- EXECUTOR-CONTEXT-120:END -->


Date: 27 October 2026. **DESIGNED / SHALL_IMPLEMENT, Q126.** Now there is only documentation; there was no implementation of the host and no launch. This is an assigned training repeat instead of a new zero programme PNL0407. The historical panel and its results are kept.

## What we check and why the old panel is not enough

In [PNL0407/Program.cs:1–19](../../../../experiments-v2/RP01-MICRO/PNL0407/Program.cs:1) training is explicitly absent: only SavedStatePanel.Run is called. It is useful as a reading of history, but it does not perform the new training goal. The new question: is the acquired right answer kept at the real original DPO steps of the four resource factors, and do A/B coincide by the result of training. This is not an attempt to prove retroactively the quality of the old cold launches.

The originals of the factors/data: [N62, four IDs](cards/N62-neural-update-costs.md), the original [plan of the panel](cards/SAVED-STATE-PANEL-0407-01.md). The existing qualified implementations [FBQ](cards/FROZEN-BASE-CHECK-QUALIFIED-01.md), [BWS](cards/BACKWARD-SCRATCH-QUALIFIED-01.md), [OPT](cards/OPTIMIZER-STEP-READ-QUALIFIED-01.md), [LFG](cards/INITIAL-GRADIENT-COPY-QUALIFIED-01.md) are the source for the native bridges and ablations, not commands to launch their long programmes anew. Their separate positive results are not substituted into the new table.

## The exact starts and data

The topic of all four slices is the C# documentation, the recipient is the project q/v-LoRA. The full model V629/C2048/H512/L4/Q8/KV2/FF1408, rank8/alpha16/dropout0; the configuration and the tokenizer are checked by the bundle, they are not chosen by the executor.

| Factor | S0 policy | TRAIN | Real updates A/B |
|---|---|---|---|
| N62-R1, frozen-base comparison | `_shared-learned-starts/h512-dt-segmented/v1` | Two original mirror pairs from `docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/train.jsonl`, in the order of the file |2/2, one StepVector each with one pair per step |
| N62-R2, backward scratch | The same DT S0 | The same two pairs, the same order |2/2 |
| E-OPT-STEP, reading step | The same DT S0 | The same two pairs, the same order |2/2 |
| LF-03, initialGradient copy | `_shared-learned-starts/h512-postfix-one/v1` | The only original `simulation-csharp-doc-f06-008` from `experiments-v2/RP01-MICRO/LF-03/train.jsonl` |1/1 |

The full root starts: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/` + the path of the table. DT weights SHA256 `a3cad45680c0953ffd03ca52a32d80f0afa5547015e493907af6811cf85cd9c5`; postfix weights `9da6b8ae5562481815f342b440e5adbee3942fd36a1c71aa68c37a2d9ff49496`. In both bundles COMPLETE, learning_qualified=true and SFT step1000 are recorded; DT acquired D-T1/D-T2, postfix acquired the original row. This is read provenance, not a new result.

Use the exact logical pairs of the original files, do not replace them with similar rows of the donor. The materialization is performed by the checked tokenizer: at a mismatch of the expected length/identity record the mismatch before the updates. The donor and the historical train.jsonl may differ by the representation of the segments; this is not a permission to merge tokens through a string heuristic. The source raw and the exact material are kept separately.

**Before the intervention it is mandatory:** on the assigned own TRAIN answers the reader shows a non-zero acquisition by the right token positions and whole exact; for DT take both mirror rows and the control of a constant answer. If a concrete original row in the given framing is not qualified, no resource claims close the goal. Finish `START_QUALIFICATION_FAILED`, keep the readings; do not train a new corpus until PASS and do not change the framing without a separate author recipe. This is a concrete check of compatibility, not a promise to get PASS in advance.

### The contract of the kind of coordinates and the policy of token boundaries that do not coincide with a character

Added on 29 October 2026 by the work "turn a byte position into an exact UTF-16 position" (the section R6 of the repair plan by the audit, the document 98). It is valid at the materialization of pairs, the reconciliation of the expected length/identity, the comparison of the segments of the donor and of the historical file of training rows, and also at any positional shift of the scorer.

**The kind of a coordinate is named explicitly.** A byte offset, an offset in UTF-16 units, the ordinal number of a token and the ordinal number of a visible sign are four different values; substituting one for another is forbidden, and in the recipe and the readings it is always said which one is meant. The check of the expected length compares values of one kind, otherwise a mismatch is either false or missed.

**The policy of a token boundary that does not coincide with a character.** A segment boundary in bytes that fell inside a multi-byte character is mapped into the start of the containing character in UTF-16 units. The end of the text equals the length of the whole text in UTF-16 units; an absence of a final line feed does not create an extra position — this is essential for the separate encoding of segments and the concatenation without a line feed. A combining sign is a separate character with its own position; a position on the low half of a surrogate pair is not the start of a character and receives a refusal. An invalid encoding gets an explicit diagnostic outcome with the number of the bad byte, and not an arbitrary replacement.

**The forbidden way.** "Decode the first `i` tokens and take the length" cannot be a universal map of positions: a fragment of a character turns into the replacement sign and shifts the count by one character. This is the same string heuristic that the paragraph above forbids, and the separate ban on merging tokens through a string does not cover it. The correspondence "a byte range → the start in UTF-16" is built by one pass over the whole original text, without a rebuild of the original split into tokens.

**Two checks, and not one.** The exact coordinate and the chosen segment (or node) are checked by separate columns: a coincidence of the segment hides a wrong coordinate. A measured case on the kept data of the twenty-sixth experiment — [the analysis of the coordinates](../../../../experiments-v2/RP01-MICRO/P2601/results/attempt-0001/utf16-offset-contract-2026-10-29-srcbef36c0b.md): the segment coincided 40 of 40, the exact offset — 36 of 40. This is a contract proof of the representation; it does not change the native representation of the coordinates, does not add updates and does not change the budget below.

## The native stage and one factor per arm

The reference implementation of the admitted call: [Fbq01Bridge.cs:68–110,175–208](../../../../experiments-v2/RP01-MICRO/FBQ01/Fbq01Bridge.cs:68) and the legal materialize/lease steps [36](36-diagnostic-learning-programmes.md). New claim/authority/lease are created for this experiment ID; the old salts/claims are not copied, the guard is not switched off. A public constructor without a capability is not the assigned path.

For this new setting the policy **and the frozen reference** get one and the same qualified S0, as LoadQualified in FBQ. This is an explicitly assigned difference of the start from the former cold experiments; the comparison is not called an exact historical replay of their numbers. The reference does not change after the step. A new DPO optimizer AdamW step0, LR1e-5, beta.1, decay.01, betas.9/.95, eps1e-8, native clipping and the response-sum objective; SFT moments1000 are not passed off as DPO moments. The RNG is imported/fixed from the bundle with a check of the topology. The full named parameter/optimizer/RNG state is kept before/after for each arm.

A/B of one pair start from identical bytes. The training pairs/order, the reference and the scorer are identical. A is an explicit original ablation of the chosen factor; B is its optimized branch. An already optimized HEAD under the name A is not admissible. The resource window covers the full call of the assigned native updates, **including the regular publication inside StepVector**, as in FBQ:190–208. Only the additional observer/export of the meter and the panel before/after are outside this window and are counted separately. One must not move the internal publication out of one arm or substitute the full StepVector by the cost of its numeric core.

Place the factor copies only inside the future H: frozen-base bridge by FBQ, softmax scratch by BWS, optimizer reader by OPT, initialGradient ownership by LFG. For LF keep the protective TensorStorage copy. Do not change the numeric operations, data/LoRA/rank or foreign factors. In the manifest record the source SHA and the concrete A/B diff before the launch.

## The full limited budget

**The independent check of the recipe:** `/root/repair_numerical_audit` reconciled the original JSONL with the `data.source` of the donors: prompt/chosen/rejected coincide for both DT rows and the postfix. In the kept `preparation.json` DT has 0/33 → 33/33 for each row, the postfix — 0/46 → 46/46. SavedStatePanel:228–230/284 and FBQ Panel:306–310/334 use the separate encoding of segments and the concatenation without LF. This is a check of the origin of the data and of the compatibility of the way of reading; the new Load/qualification was not launched. The remark of the review about the boundary of the resource window is fixed above; the counters below are checked arithmetically, and not measured in a new experiment.

- Eight arms; **14 successful DPO updates**, 14 pair presentations, ≤56 training/reference Forward and ≤28 Backward. At a guard the actual counts are smaller; attempted is not passed off as completed.
- The scorer as the original panel: one conditional Forward on the chosen and one on the rejected response, an exact positional shift. DT:3 factors×2arms×2states×2pairs×2sides=48 Forward. LF:2arms×2states×1pair×2sides=8. In total 56 diagnostic Forward.
- The common ceiling **112 model Forward**, 28 Backward, 14 updates; 0 Generate, 0 SFT bootstrap, 0 external teacher. Sampling from the logits is not needed. A/B snapshots and typed equality without additional model calls.
- After each before immediately perform the assigned updates, then after; do not restore S0 before after. Keep the checkpoints after the actual update, do not copy the original weights as after.
- One orchestration-run, arms sequentially R1-A,R1-B,R2-A,R2-B,OPT-A,OPT-B,LF-A,LF-B. Build in total ≤1200s; runtime≤3600s; the common deadline≤4800s. The limits are upper bounds of the future programme, not costs of the current session. There is no seed/rate sweep, no repeats for the sake of the timer and no topping up to PASS.

The minimal non-zero training section repeats the original number of steps of the four factors, and not the long 20/10-step cost repeats. Therefore the conclusion about timing is limited: one order/one pair per factor, without statistical stability. Any useful measured change is a success of the corresponding metric/domain, with all deteriorations next to it. 0→0 does not qualify training; keeping an already right answer at real updates allows a resource comparison. Do not promise a transfer to other domains.

## H/R/entry and the report

H=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PNL0407L2`; this is a **new, not yet implemented** host. The assigned files: `Experiment.csproj`, `Program.cs`, `Run-Experiment.ps1`, `src/` for the narrow native copies/bridges. The short build/output root `C:/x/pnl2`; R=`C:/x/pnl2/attempt-0001`. At an existing R first read its receipt; the next explicitly chosen free attempt does not erase the previous one. The runner must pin the number before the launch and must not choose the model/corpus.

```powershell
pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PNL0407L2/Run-Experiment.ps1 -OutputRoot C:/x/pnl2/attempt-0001
```

The command is a future one and is not checked by a launch now. The native bridge and the host are implemented only at a separate assignment of an execution. Keep the manifest/source hashes, the original train/material, before/after per-row logits-derived metrics, actual counters, the typed-state comparison, the resources separately per factor, the terminal status and the Russian `report.md`. State separately 0Generate: do not pass off teacher-forced correct as an independent full answer.

The executor uses the model of the current session and the skills from `C:/Projects/llm_mvp_core/docs/skills`: architect-behavior-classifier, plan-review, generated-code-review, prompt-patch-authoring, output-readability-gate, human-communication-GLOSSARY. For tools/wait — [31](31-tool-discovery-and-wait.md); for training — [30](30-failure-recovery-and-learning-validity.md). Do not ask the user about the given H/R/model/data.

The prompt: perform only SAVED-STATE-PANEL-LEARNED-02 by this recipe after a direct permission of the runtime. It is forbidden to replace 14updates by the old reading of 9checkpoints, to launch the former PNL0407 or the long cost loops of four hosts. Wait for the terminal of the same handle with bounded wait≤60s per call, do not end the turn instead of waiting, do not launch a duplicate or a polling service. Luba's STOP/NEXT are immediate; at NEXT do not continue the former experiment with reports or cleanup. Do not delete the old results. The next ID is by the live index, not automatically production fixes.
