# P01: the missing state before continuing the DPO

28.10.2026. The executor `/root/p01_executor`, the assignment `gpt-6-astra`, `xhigh`.
This is an intermediate result of reading the saved data, **not a completed experiment**.
New starts of the host, builds, Forward/Backward, SFT/DPO updates: **0**.
`execution_status=NOT_STARTED`, `learning_validity=NOT_EVALUATED`, `hypothesis_status=OPEN`, a transfer into the product is not admitted.

## The confirmed gap

Both saved `state-S400-arm-*/weights.bin` are parsed according to the real format `LlmModel.WriteKeyedCheckpoint` to the exact EOF. Each has 16 records: 12 parameters of the base and 4 q/v LoRA. A: 320620 bytes; B: 324204 bytes; version=2, artifactKind=1, fingerprintLength=32; the unread tail in both is 0. **There are no arrays of the AdamW moments, no optimizer step and no RNG in the payload.** There are no separate files of the state in these directories either. This is a check of the content and not a conclusion from the size or the hash.

`Program.cs:302–328` returns a real AdamW after 400 steps of each arm, but `:371–378` saves only `model.SaveCheckpoint`. There is no call of `ExportPortableState` or `CaptureRandomState` in this host. `LlmModel.cs:1360–1375,1449–1476` writes only the names, shapes and values of the parameters. `AdamW.cs:188–226` has a separate portable export; it was not called.

The counter 400 is known from the original loop and the saved `arms.json`; this does not replace the missing first/second moments. The final weights do not allow the history of the gradients and these arrays to be extracted unambiguously. The donor `S0.optimizer.bin` refers to other adapters and is not a state of these arms' own S400.

## The minimal restoration: a separate limited decision is required

The RNG can be determined from the source without training: dropout=0; `Dropout.Forward` returns the input before the access to the generator, `CaptureDeterministicState` returns cursor 0. The seeds are restored by the standard `LoraAdapterRandomSeedDerivation.Derive`: root 62002 for A, 62003 for B, block0, q/v, domain `rms-row-reduce-probe-v1`. The transfer of the first four rows of matrix A does not change the seed metadata of B. This is a conclusion from the code read and not an already saved historical snapshot. The runtime capture/restore was not performed.

For the moments only a candidate of the restoration is known: a separately permitted reproduction of exactly 400 SFT for each rank from the same base, the same initial adapters and `(T1,T2)×200`, LR.001, beta.9/.95, eps1e-8, decay0, clip1, full-sequence loss. Do not repeat this automatically: the current PRIMARY directly forbids curing the admission by a repetition of 800 SFT. Before the restored moments are used an agreed comparison of the obtained tensor values with the saved S400 is necessary; the match was not checked. If they diverge, the new moments must not be silently glued to the old weights. A drift of the version kernels/runtime is not excluded.

Zero moments/step0 are another setup and not a continuation. After a compatible optimizer400 has been obtained with permission the future bridge must import the named moments/step into the native DPO with **decay.01, without clipping**, LR1e-5, beta.1, keep its own frozen reference S400 and perform the assigned 4 updates per arm. Save the state after it completely. The bridge is not implemented yet.

## The saved answers and the limits

This is the historical `attempt-0001/arms.json` and not a new panel after the restore:

| RowId | Kind | Gold | Rank4 S400 | Rank8 S400 |
|---|---|---|---|---|
| T1 | TRAIN/retention | + | + | + |
| T2 | TRAIN/retention | - | + | - |
| E1 | EXAM | + | - | * |
| E2 | EXAM | - | - | * |

Rank8 won T2 but lost E2 relative to rank4. The old statement of the report about the absence of deteriorations contradicts this panel. `status.json` of this saved attempt reports 800 SFT, 0 DPO, 32 scoring, 24 generation; this is not a checked total budget of the whole history with `before-dpo-correction`. A new full panel, DPO loss/margin, the price of the restoration and the final states are not measured.

Read personally and completely are the card P01 (62527 characters), Program/Experiment.csproj/Run-Experiment.ps1, the report attempt-0001, documents 87/88/89, Trainer, AdamW, LoraLinear, Dropout, LoraAdapterRandomSeeds. LlmModel is read in targeted sections checkpoint/RNG and not as a whole. A full fresh reading of the common AGENTS/CLAUDE/skills was performed by the team before my assignment, according to the parent's message; it is not my personal reading. The code, the previous data, the cards, AGENTS/skills are not changed; git add/commit/push were not performed. There were no nested agents and no independent review.

After these facts were passed the parent issued the next limited work order: restore the missing moments by a reproduction of the original 400 SFT per rank (the new 800 separately from the historical 800), save the full state, measure the numerical difference from the previous S400 and, if compatible, continue with 8 real DPO updates. The cause of the restoration is the missing obligatory optimizer payload. Do not change the recipe, the seed, the dose and the card. This next step is accepted but not executed yet; the bridge, the runner and the whole program have to be prepared before the only launch. This is not a move to the next experiment and not a completion of P01.
