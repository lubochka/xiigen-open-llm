# Transfer into the product: the current call, the check of a mandatory word and evidence ownership

Slice of the sources: `dcb931773147267c8864a532351d22b4c351265b`. This is a fresh analysis of the code and a recount of saved observations, performed on 12 November 2026. A native build and C# tests were not run here: the environment has no dotnet and PowerShell. The checks below do not turn a historical run into a current runtime PASS.

## 1. B01 is really not completed yet

`PlanAdmissible` appeared in `TranslationPhraseCompositionPlanner`. It keeps the best suffix for each exact number of spans and checks the admitting predicate on finished plans. This is a real completed repair of the helper; its creation must not be assigned again. But `TranslationTrainedUnits.TryComposeFromPhraseMappings` on line 1050 still calls `Plan`, after which it may reject the single chosen plan. An alternative that passes the restrictions of the ordinary consumer is not considered.

Source: [the helper](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs), [the real calling method](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/27.TranslationDomain/TranslationTrainedUnits.cs#L1020-L1096), [the existing acceptance tests](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/TranslationPhraseAdmissionAlignmentTests.cs).

**Status:** the open F01/B01 is confirmed, not a new finding. The historical 27 passed / 2 failed of 29 agree with this remainder; a new run of the 29 was not performed here.

**Addressed repair:** in the existing limited EN→RU branch, up to and including eight source tokens, without accepted word mappings, connect the ready helper with the same admission predicate. Keep the final check of direction compatibility, the fallback and the path beyond eight tokens. Do not replace the already written dynamic programming with an alternative algorithm only because the early plan proposed a different representation of the state.

The assumption of state compression is essential: at an equal number of spans the predicate must depend on coverage/count/non-emptiness and be monotone in coverage. Adding semantic target compatibility or an arbitrary address restriction to it requires a new check of the sufficiency of the state. Otherwise the suffix that is «best by coverage» can again push out the only admissible one. Such an extension is not proposed by this audit.

**Acceptance:** both already written ordinary-path counterexamples, positive simple cases, deterministic equal plans, the 8/9 tokens boundary, enabled word maps, an inapplicable direction; returning the call to `Plan` must again bring down exactly the ordinary-path assertions. A helper-only PASS does not close this item.

## 2. FIX-P56: the narrow ordinary path is confirmed by saved evidence

19 exact input blobs were checked. The new [recount](codex-product-evidence-recheck.py) matches TestDefinitions, unique test IDs, result names, outcomes and Counters of four TRX files. The full result is [codex-product-rechecked.json](codex-product-rechecked.json), the inputs are in [the manifest](codex-product-inputs.json).

| Saved file | Passed | Failed | What the recount confirms |
|---|---:|---:|---|
| `trx-run-01-before.trx` | 2 | 0 | Both checks of the new ordinary path are recorded as executed |
| `trx-run-02-mutant.trx` | 3 | 2 | The ordinary consumer and the direct candidate-arm assertion failed; three expected controls stayed green |
| `trx-run-03-after.trx` | 5 | 0 | All five names after restoration |
| `trx-run-04-after-repair.trx` | 5 | 0 | All five names after the repair of the evidence write |

These are 17 executions of five different tests in four historical runs, not 17 different tests and not a new run by this audit.

The test really calls `TrainStructuredBatchAsync`, `GetOrchestratorAsync().RunAsync`, `SaveCheckpointAsync` and `LoadCheckpointAsync`. In each of the three saved receipts, four RowIds × three stages give exactly 12 rows. The cold object returns bootstrap for all four queries; after training and loading, S1/S3 are accepted through `executor-ru_en-exact-source`, while S2/S4 go to bootstrap. The literal outputs and adapter IDs were checked, not only the saved bool. 6 submitted and 6 trained rows were recorded. The sizes of the three runs' own snapshots match their receipts: **6239, 6239, 6241 bytes**; the sizes of different runs must not be compared as if they were one unchanged checkpoint.

The old expected-value field of the cold stage in the root frozen receipt has already been explicitly acknowledged by the author as wrong. In the two later `runs/…` it is corrected. This is not a new finding; the historical files were not edited.

### The limit of the mutation

The saved mutant removes the whole word-comparison loop. It admits any sufficiently long candidate and is therefore coarser than the former `Contains`. The recorded SHA-256 values before and after the restoration coincide; the mutant differs. This is a check of the consistency of the saved fingerprints, not proof of the identity of the current DLL or of the line endings of the working file.

On S2, `ready` is contained in `already`, so the example distinguishes a substring from a whole word. On S4, `is ready` is **not** contained in `null is already`; the former `Contains` would have rejected S4 too. The author has already corrected this description in `mutation-sensitivity.md`. Two red checks of the coarse mutant must not be presented as two reproductions of the former defect. In the future, one ordinary-path run of the exact old expression, if it is needed for the claimed coverage, must have a separate identity and an expected concrete red; repeating the whole scientific experiment is not needed for this.

### The limit of the product conclusion

What was checked is the requirement memory **by signature**. There is not a single `-phrase-map` answer: the test deliberately excludes this branch. In `TrainedTranslationAdapter.TranslateAsync`, a phrase-map candidate with confidence ≥0.85 can still be accepted independently of `verification.Pass`; this package does not claim that it changed this contract. Nor does it check the independence of a new process: the fresh machine is loaded from disk **in the same process**. Translation quality on new inputs and the overall false-accept rate are not measured by this set.

Therefore, on the data reviewed there are no grounds to revoke the narrow acceptance of FIX-P56. It must not be extended to all admission branches or to the negative training of N60. [Current adapter](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/27.TranslationDomain/TranslationDirectionAdapters.cs), [ordinary test](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/TranslationRequiredWholeTermOrdinaryPathTests.cs).

## 3. F03/B05 has one more concrete writer: FIX-P56

The move from one shared directory to `runs/{UTC-milliseconds}-pid{PID}` eliminated the ordinary overwriting of the root by subsequent separate processes in the reviewed receipts. However, the absolute phrase «two runs cannot collide» is stronger than the code:

- the path is stored in `static Lazy<string>` — a repeated execution in the same loaded type gets the same directory;
- `Directory.CreateDirectory` accepts an already existing directory;
- `WriteReceipt` uses `File.WriteAllText`, which overwrites an existing name;
- there is no capture of the sole-owner right before training.

This is a new address of the already known class F03/B05, not a new disease. A collision of the current two published later runs was not observed and is not claimed. PID and timestamp reduce the probability of a match but are not an operation of exclusive capture. [Writer lines](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/Tests/ExperimentFixes/TranslationRequiredWholeTermOrdinaryPathTests.cs#L538-L585).

**Repair:** use a shared run-local evidence owner obtained before the side effects of training; create the marker atomically with a refusal if it already exists, and do not accept a non-empty or unfinished foreign attempt. The identity belongs to one invocation, not to the static type. Independent writers and the external final write receive the same handle. Final artifacts are published with a check of the expected owner and with protection against overwriting. Where replacing a temporary progress file is allowed, separately name the sole owner and the atomic replace; this does not permit replacing the final receipt.

**Repair checks without new training:** two invocations in one process get different directories; two concurrent claimants for one predefined directory yield one owner; a non-empty untracked directory is rejected; the claim error occurs before the fake training callback is called; a completed foreign receipt does not change by a single byte. Then the already assigned ordinary regression uses this same harness. A repeat of the scientific P48–P58 is not needed to check the file owner.

## 4. The resource threshold B13 remains unproven

In the existing component panel of the planner, 7232→9864 bytes were published for six calls and 3792→13552 for the dense eight-token fixture. These are values of the helper; dividing their difference by the expense of a different full path does not measure the overhead of the product. Seven identical repeats do not create the missing matched A/B.

The caps are also not equal to a strict 5%: 10400 relative to 9864 admits approximately 5.43%, 14300 relative to 13552 admits 5.52%. Even with a strict `<`, the admissible 10368 and 14240 exceed the baseline by more than 5%. These numbers are already described in the later audit; here they are not declared a new discovery.

**Next step:** after the wiring, measure the old/new variant of one ordinary caller on identical queries, build, warmup and counter boundaries. Separately give the helper allocation, the whole-path allocation, the latency and the difference for each repeat. If only the median is accepted, explicitly limit the guarantee to the median; it does not protect against a rare deterioration. For integer bytes, derive the exact limit from the baseline and the declared rounding formula. Growth of helper memory may be justified by correctness, but then it is an explicit trade-off, not a fictitious compliance with 5%.

## 5. How to reproduce this check

```sh
python codex-product-evidence-recheck.py --core /path/to/pinned/core --output /path/to/new-result.json
```

The exact 19 inputs of the manifest are needed. The script checks the Git blob SHA before reading, refuses when the output already exists, does not use `assert`, does not start a subprocess, and at the end checks that the inputs are unchanged. The recomputation completed successfully: 4 TRX, 36 rows of three receipts. The fact that the script ran successfully certifies the consistency of the named set of evidence, not the completeness of the acceptance of the whole product.
