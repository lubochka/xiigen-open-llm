# A new clarification: a positive training signal and a repetition of a launch

20 October 2026. Taken into account is [the new log](<C:/Users/usr01/.codex/attachments/9b5077e0-c496-44ad-991a-a0000bb5fb39/Pasted text.txt>): 38 372 bytes, 237 lines, SHA-256 `4f34188b3dee594d97831d81013d34c62614fc235ac13d204aab08037b3b1197`. This is an addition to [the previous comparison](2026-10-20-additional-conflicts.md). No new runtime order is derived from the quotes to the former executor. Edits only in `docs/plans/replanning-possible-diffs/`; the product, scripts, raw files, data and weights were not changed, build/test/inference/training were not started.

## First the obstacles for the training observation are removed

For **13 future neural cards** [a single exact protocol](experimets/24-neural-learning-signal-protocol.md) is applied: TRAIN examples, the places of the observer in the assigned bridge/Program/NativeLearner, the before/after state, teacher-forced token/response exact, NLL, the full gold rank and a separate cost of the diagnostic forwards. EXAM remains separate. In most cards 8 readout forwards are added; LF-03 has only 4 for the single postfix pair, without replacing it by the subtraction data. In ORDER 16, in replay 16 above the former 16; N63I/N63C use the already assigned 20/36 forwards without additional calls. Updates, backward, Generate, LR, objective, head, the data and the Student do not change. In RMS the total is 16 readouts: 8 TRAIN plus the 8 former EXAM.

The place, the commands and the model of the executor are not chosen by the executor itself: the host and the original CLI are kept, `Run-With-Learning-Signal.ps1` is assigned in the concrete host root of every card, the full command is written in the card. The observer is added into the same assigned C# file. The wrapper is described as a future implementation, and not an existing checked script. Its early claim does not allow a restart or a deletion of old data. For RMS exactly the former run.py is used without an external build; for the single N63 executables one process with the former stages is kept.

The completed No. 02/03 are not replayed. In the final reading also the existing N62-R1 A/B `arm-result.json` with the status COMPLETED and two step-completed records each are found. No. 04 is not replayed and does not get a new TRAIN panel retroactively. The queue keeps 32 rows, the next one not executed yet is No. 06 E-OPT-STEP. LEARN-SANITY is not turned into a new ID of the queue, a third candidate of a correction or a proof of the other profiles. In [the registry](required-changes.md) the two candidates discussed in the attachment are frozen transpose and MergeChunk; the decision about the product is separate. The completion status of R1 is not here a separate conclusion about its resource success.

## What in the log turned out to be stronger than the evidence

| Statement/gap | Corrected limit |
|---|---|
| "At four steps the training has not begun yet" | In the saved sanity record there are already 4 updates; TRAIN NLL 7.960885→7.865944 and rank 206.5→202, EXAM NLL 8.015334→7.974560 and rank 215→213. Exact remains 0/2. There is a weak probabilistic shift; mastery is not proven |
| "Four steps physically cannot teach; full-sequence/frozen head are proven causes" | These are separate hypotheses. The number of steps changed within one curve; the objective and the head were not controlled by separate A/B. In the sign source 22 bytes give 21 shifted targets, of them one answer target; not "one of 22 loss positions" |
| "The first four losses coincided — the state is exactly the same" | The scalar values coincided; there is no full comparison of policy/optimizer/RNG/loaded assemblies for sanity. This is a limited agreement, not an identity of the trajectory |
| "1/2 means that the conditional rule and the generalization work" | On TRAIN `+,+` is predicted, on EXAM `−,−`; the gold of both panels is `+,-`. Exact 1/2 does not exceed the constant-sign baseline. NLL/rank improve, but the distinction of both signs is not proven |
| "The TRAIN readout costs nothing" | Sanity contains 20 separate forwards: 5 checkpoints × (2 TRAIN + 2 EXAM). The future cards now have an explicit price of the panel; they do not add calls under the guise of formalities |
| "An empty log/JSON/CreateNew prove one successful launch" | The log contains start/terminate tool sessions 37 and 38. FileMode.CreateNew stands after 400 updates/20 readouts. It protects the output from an overwrite, but does not forbid a second process to train first. The number of operations in one receipt is known; the total over both launches is not attested |
| "The indicators have to be made positive" | A fixed diagnostic contract is assigned, without an increase of the steps/a change of the examples until a PASS. `NO_POSITIVE_SIGNAL_AT_ASSIGNED_BUDGET` is an admissible result. The equality 0→0 by itself is not a certificate of integrity, but also not a proof of a breakage |

The primary sources and the addressed check of worker `/root/rp01_primary_evidence` are in [evidence](2026-10-20-learning-signal-conflicts-evidence.md). The historical sanity report outside the allowed folder is read and left unchanged; its strong wordings are not a current work order. The old raw files and reports are not deleted.

## The correction of the launch and of the conflicts inside the cards

In all reference and concrete cards it is fixed: to write/close the script fully → one sequential launch, not Promise/parallel for dependent actions. The early protection acts before build/Train. At an unknown outcome observe the same process/session ID; do not start a second copy, do not delete partial/raw/claim, do not choose a third folder. A found output does not replace an exit receipt. The terminal IDs are not passed off as an OS PID.

The document review corrected concrete errors of the initial new protocol: RMS uses `UTF8(Prompt+Answer)` without LF; N63I evaluates T1/T2/Three/Four/Pos, and Long gets NOT_SCORED_OVER_CONTEXT without Forward; the RMS wrapper does not make an external build. For the existing scorers the original sign and precision are kept: N63I double loss, N63C native float mean logP with the former NLL=-logP. The new rank/exact are computed from the same logits, and not by a second call of the model. These are substantive corrections of the document, not executed native checks.

## Coverage and limits

[The registry of the files read](2026-10-20-card-reconciliation/learning-signal-file-coverage.json) includes the new attachment, the repeated reading of the former inputs and of the active cards, sanity Program/Runner/script/report/build.log/run.log/result.json and the primary sources. The file reading/JSON parsing is not a full semantic review of every file. [The static readback](2026-10-20-card-reconciliation/learning-signal-document-validation.json) checks the chosen rules, the current links and the transitions of the queue, and not the runtime ability of the future hosts.

New wrapper/observer/claim files were not created. Their compilation, ABI and actual launch are not checked. The total budget sessions37/38, complete fit 2/2, the causal role of separate hypotheses and B-cache400 remain open, with exact limits. This is not a blocking of the whole queue and not an order to the executor to research/correct the protocol on its own.
