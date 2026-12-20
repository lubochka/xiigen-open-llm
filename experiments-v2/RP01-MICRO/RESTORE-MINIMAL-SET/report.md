# A minimal set on a restored training: a real training is measurable both before and after

The purpose: two corrections of Luba of 20.10.2026: "by the idea, a mechanism of the restoration of an old training should work here" and "I did not set limits on the budget, I asked for a minimal set that will show a measurement of a real training".
The executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session). The checker: not performed.
The status: completed. This is a diagnostic tool, not an experiment of the queue and not a repetition. The raw data are [restore-minimal-set.json](results/restore-minimal-set.json).

## Why this was needed

In the canonical tree `training-artifacts/models` **not one checkpoint contains a completed training**: all have `step: 1` and `parentCheckpoint: null`. The only real one is `rp01-csharp-small/v1` with the scheme `v2-initial-baseline` and the sign `InitialBaselineNoUpdate`, that is, an untrained base. The other `s0304-*` are test blanks: the reason `test parent before route recovery`, the date of the creation is the year 1970, the stub hashes of compatibility are `2222…`/`3333…`, the weight is 20 940 bytes.

A trained state with this exists, but only as private candidates inside the folders of the experiments: for example, `N62-R1-01/B/checkpoints` has `dpo_policy_step_000001.bin` and `..._000002.bin` together with the state of the optimiser and RNG. They are never adopted as parents.

Hence the root of the repeated zeros: each experiment starts from an untrained base and makes 1–4 updates. Therefore "before" is always 0 right ones and "after" also 0, and the test is invalid by your rule. This tool checks the second half of the mechanism and builds "before" from an already trained state.

## What was changed

Nothing in the logic of the training and nothing in the product code. Real mechanisms are used: `LlmModel.SaveCheckpoint` / `LoadCheckpoint` for the weights of the base and of the adapters and `AdamW.ExportPortableState` / `TryImportPortableState` for the accumulated estimates of the gradients and the number of the step. The teacher is the same one, `Trainer.TrainSupervisedNextTokenStep`.

The minimal set is taken from the fixture N63I without changes: two short rows, `One.cs` and `Two.cs`, are trained, the same ones plus two examination files and a control of another construction are measured.

Four stages: to accumulate a training (1000 updates) → to save → to restore into a **new** object of the model → to continue the training on the same set (200 more updates). The new object is deliberately created with another seed of the base: if the restoration did not work, the hash after the loading would not match.

## What came out

**The mechanism of the restoration works completely.**

| Check | Value |
|---|---|
| Hash of the state after 1000 updates | `db44f1a4…` |
| Hash of the new object before the loading | `3fab12b3…`: it differs, the check is meaningful |
| Hash after the loading | `db44f1a4…`: **matched bit for bit** |
| State of the optimiser imported | yes |
| Number of the step of the optimiser | 1000 → 1000, preserved |
| Panel after the restoration | identical to the panel before the saving |
| Error at the first step of the continuation | 4.8934 right after 4.9733: the moments are really restored and not reset |

**The training is measurable both before and after.**

| Stage | Error of the answer on the training ones | Place of the right token | Training rows with a right token |
|---|---:|---:|---:|
| After 1000 updates | 4.766696 | 51.825 | **2 of 2** |
| After the restoration | 4.766696 | 51.825 | **2 of 2** |
| After 200 more updates | **4.711598** | **50.050** | 2 of 2 |

The shift of the continuation: the error −0.055098, the place −1.775. The number of the step 1200. The error of the training: 6.6477337 → 4.9733405 at the first stage, then 4.8934336 → 4.889018 with the least 4.784124.

By rows at 1200 updates: the examination ones `Three.cs` 5.499204 (the place 76.64) and `Four.cs` 5.677867 (the place 90.57) both improved against 5.527751 and 5.769119 after the first stage, there are no right tokens. The control `Pos.cs` 5.857194 (the place 100.50) **deteriorated** against 5.807963 and the place 95.86.

## The gains and the deteriorations

The main thing: "before" here is a real trained state with right tokens on both training rows and not a random base. Therefore the comparison "before and after" is meaningful, and the test is valid by your rule. The continuation on the same minimal set gave a further measurable improvement.

The restoration preserved the training exactly: the weights bit for bit, the number of the step of the optimiser, the whole panel. The continuity is also confirmed by the error of the first step of the continuation: it continued the curve and did not begin anew.

A deterioration, and it is important to show it: the control of another construction became worse on the continuation: the error grew by 0.049, the place of the right token went from 95.86 to 100.50. That is, a further training on two rows begins to specialise the model at the expense of a construction that was not taught. The examination rows with this improved slightly, but there are no right tokens there as before: a generalisation is not proved.

A completely exact answer is not obtained at any stage.

## The limit of the conclusion

The tool proves: the saving and the restoration of a trained state work byte for byte together with the moments of the optimiser, and on a minimal set of two short rows a real training is measurable both before and after, on condition that "before" is taken from a restored training.

The tool does not prove: a generalisation to new files, the fitness of 1000 and 200 as the "right" numbers, the workability of the product path of the adoption of a candidate as a parent and anything about the production profile. The model here is a research one from the fixture N63I. The time and the processor time were not measured.

**The main conclusion for the product, the decision is with Luba.** The half of the mechanism that saves and opens again works: this is confirmed both here and by four experiments of the queue. What does not work is the adoption: a trained candidate remains private in the folder of the experiment and does not become the parent of the next run, therefore there is no accumulation of a training in the canonical tree at all. While this is so, any experiment with 1–4 updates from an untrained base will give 0 before and 0 after and by your rule will be invalid. The product code is not changed by this tool, nothing is adopted into the canonical tree.
