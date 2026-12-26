# N60-E1: the admission of a negative lesson of Verifier

The domain: translation, the direction RU→EN. The executor: Claude Opus 5 (the default model of the session, without an override). The checker: the check was not performed.

execution_status: COMPLETED for both arms: the build with 0 errors, arm A with the exit code 0, arm B with the exit code 0 at its own stage and all eight files saved. A **late failure of the step of the summary** inside the bench is recorded separately: after both arms were saved, `Program.WritePairSummary` failed with `KeyNotFoundException`, because it looked for the names of the JSON fields in lower case, while the records of the bench are serialised with a capital letter. This did not annul the measurements; the summary is assembled by a separate reporting code `pair-summary-report.py` from the saved receipts, without starting the arms again.

learning_validity: VALID_FOR_NAMED_UNIT. The path was traversed completely and is visible in the raw data: `BuildGeneralBatch` → `TrainStructuredBatchAsync` → `QualityVerifierUnit.TrainOnExample` → `_requiredTermsBySourceMarker` → `QualityVerifierUnit.Verify`. Both arms start from identical empty tables (a state of 1 751 bytes, `state-before.json` equal byte for byte), after the training the state changed (A 6 695, B 6 544 bytes), and the recorded term is read by the reader: the remarks show "expected one of 'calmly' for source marker «спокойно» (calmly)" and "'loudly' … «громко» (loudly)". A reading does not mutate the state: `readMutationDetected=false` in both arms.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the indicator of false refusals (1 → 0) with a simultaneous regression of false acceptances (0 → 1); on the total number of right verdicts NOT_SUPPORTED_IN_VALID_COMPARISON (3 of 4 in both arms).

The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/N60-e1-verifier-admission.md`; the reference sources `35.ExperimentsV2/Experiments/Rp01Micro/N60E1VerifierAdmission/reference/`; the inputs `fixtures/N60-E1-TRAIN.jsonl`, `fixtures/N60-E1-EXAM.json`; the raw ones `A/arm-result.json`, `B/arm-result.json`, the snapshots of the states, `pair-summary.json`. The environment is .NET 9.0.18; the issuance of A 06:41:13+03:00, of B 06:41:34+03:00, one fresh process per arm, the order A→B without a reverse one.

## What was changed

In B only V1:verifier was skipped, if the computed candidate matched chosen. Writer → state → reader: `BuildGeneralBatch → TrainStructuredBatchAsync → QualityVerifierUnit.TrainOnExample → _requiredTermsBySourceMarker → QualityVerifierUnit.Verify`.

The only factor is a wrapper around one `examples.Add(...:verifier...)` in the copy of `TranslationStructuredBatchBuilder` (the original is 128–141). The text of `Add` itself is not changed; the diff of copies A/B is the line of the namespace plus three lines of the guard. The other five rows of B match the corresponding rows of A, including JSON, the signatures and `SourceId`. The bench itself records the cause of the exclusion by comparing the projected identifiers with the two original pairs: `V1:verifier`, `NO_DISTINCT_NEGATIVE`.

Why this is exactly a participation in the training: for V1 the rejected answer is set as `[WRONG:tense]` without an explicit negative text, therefore `BuildRejectedCandidate` returns chosen itself, and the original builder all the same creates a lesson "failure" with the right answer in the role of the wrong one. This lesson records the demand "«спокойно» → calmly" into the trainable memory of the checker.

## What it was checked on

Two fixed pairs RU→EN (V1 "«спокойно»/calmly", V2 "«громко»/loudly"), the order V1→V2, `signatureMode=Structural`, `heldOut=false`, the identifier of the batch is one and the same. Four held-out inputs Q1–Q4 are fed as the text of a candidate to the checker; the reference "passed/not passed" is joined only by the reporting code and does not get into the training.

The plan: A 6 / B 5 calls of a Unit inside two batches, of them 3 of the checker; 16 calls of Verify. The actual numbers matched completely: A has 6 attempts and 6 completed ones (the tokenizer 2, the executor RU→EN 2, the checker 2), B has 5 and 5 (the checker 1); Verify 8 + 8. There were no superfluous operations, no warm-up, no repetitions and no rearrangement of the order. This is an extracted consumer of a batch with real Units; a full flow and a translation were not performed.

## What came out

| Task | Gold | A0 | A1 | B0 | B1 | Issues / Score |
|---|---|---|---|---|---|---|
| Q1 paraphrase of «спокойно» (calmly) | Pass | Pass 1.00 | **Fail 0.85** | Pass 1.00 | Pass 1.00 | A1: expected one of 'calmly' for source marker «спокойно» |
| Q2 omission of «спокойно» (calmly) | Fail | Pass 1.00 | Fail 0.85 | Pass 1.00 | **Pass 1.00** | A1 rightly rejected; B1 falsely accepted |
| Q3 «громко» (loudly) preserved | Pass | Pass 1.00 | Pass 1.00 | Pass 1.00 | Pass 1.00 | there are no remarks |
| Q4 omission of «громко» (loudly) | Fail | Pass 1.00 | Fail 0.85 | Pass 1.00 | Fail 0.85 | expected one of 'loudly' for source marker «громко» |

| Indicator | A before → after | B before → after | Difference B−A |
|---|---|---|---|
| False refusals / false acceptances / right of 4 | 0 / 2 / 2 → **1 / 0 / 3** | 0 / 2 / 2 → **0 / 1 / 3** | −1 / +1 / 0 |
| Markers and terms in the memory of the checker | none → "«спокойно»→calmly", "«громко»→loudly" | none → only "«громко»→loudly" | −1 marker |
| Bytes of the trainable state | 1 751 → 6 695 | 1 751 → 6 544 | −151 |
| Training: wall / CPU / allocations | 106.24 ms / 78.13 ms / 334 920 B | 74.97 ms / 62.50 ms / 302 120 B | −31.27 ms / −15.63 ms / −32 800 B |
| Building of the batch: wall / CPU / allocations | 194.36 ms / 46.88 ms / 392 008 B | 91.40 ms / 93.75 ms / 326 664 B | −102.96 ms / +46.88 ms / −65 344 B |
| Panel before: wall / CPU / allocations | 124.46 ms / 62.50 ms / 89 056 B | 59.39 ms / 62.50 ms / 41 000 B | −65.07 ms / 0 / −48 056 B |
| Panel after: wall / CPU / allocations | 0.60 ms / 0 ms / 16 400 B | 0.81 ms / 0 ms / 24 600 B | +0.21 ms / 0 / +8 200 B |
| Garbage collections Gen0/1/2 in all the intervals | 0 / 0 / 0 | 0 / 0 / 0 | 0 |
| Live managed memory at the end | 2 841 744 B | 2 759 712 B | −82 032 B |
| Peak of the working set of **the whole process** | 38 309 888 B | 38 346 752 B | +36 864 B |
| Attempts/completed calls of a Unit; of them of the checker | 6 / 6; 2 | 5 / 5; 1 | −1 / −1; −1 |
| Layers of the model / levels of Unit-Flow | N/A / a pair → Unit lessons → tables → Verify; Flow 0 | N/A / the same | 0 |

The native result of the training is saved without renaming the fields: A `RowsTrained` 6, B 5; `AccuracyBefore` 0 → `AccuracyAfter` 1.0 in both (this is the coverage of three required Unit identifiers and not the quality of the answers); `CpuMs` 94 and 78 are a difference of TickCount, that is, elapsed and not the processor time; `PeakRamMb` 2 in both is an integer snapshot of the managed heap and not the peak of the process; `PromotedUnitIds` is three touched identifiers, there is no publication.

## The gains and the deteriorations

The success on false refusals: 1 → 0 is actually measured, the admissible paraphrase "in a composed manner" is no longer rejected. A growth of the accuracy is not required and not obtained: 3 of 4 right verdicts in both arms. At the same time, things got worse: the false acceptances 0 → 1, the omission of the manner of the action in Q2 passes as fit; there is one learned marker less in the memory. There is one Unit lesson less (5 against 6), of them 1 of the checker against 2.

About the resources honestly: the panel "before" performs identical work in both arms, it goes **before** the point of the edit, and all the same it showed a difference of the allocations of 48 056 bytes and of the wall time of 65 ms. This is a measured estimate of the noise of the bench and not a consequence of the factor. The differences of the training (−32 800 bytes, −31.27 ms) and of building the batch (−65 344 bytes, −102.96 ms) are of the same order, therefore they are kept as observations of this pair and not as a proved saving; the direction agrees with one row less but is not established causally. The difference of the CPU of the training of −15.625 ms equals one tick of the system timer, that is, the limit of the resolution. The allocations at the stage of the preparation matched byte for byte (285 720 in both arms): this confirms that the work before the edit is identical. Not measured: a full translation, a generalisation to other markers, mixed sets, the loading and the restoration of a state.

The expectation based on the source code was: A will record both markers and reject Q1 together with Q2; B will not record the false lesson V1, will accept Q1 but will let Q2 through as well; in total 3/4 against 3/4. Exactly this actually came out.

## The limit of the conclusion and the candidate of a transfer

One A/B, one fresh process per arm, without a warm-up, repetitions and a rearrangement of the order. We keep the observed difference; a stable speed-up and the quality of a full translation are not proved. Four inputs are four observations of two families of markers and not four laws.

The proposed product target: `27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, lines 128–141: wrap the only `examples.Add(BuildExample($"{pair.Id}:verifier", …))` in the condition `!string.Equals(rejectedCandidate, pair.Chosen, StringComparison.Ordinal)` without changing the call itself, the other two rows of the pair, the normalisation and the rule for choosing the rejected candidate. This removes the lesson where the right answer is presented as the wrong one, and takes away the false refusal on an admissible paraphrase; the price in this measurement was an omission let through, therefore before the transfer a separate experiment with an explicit negative example for the same marker is needed. Do not change `DecideOrDefer`. The original was not changed; the transfer is decided by Luba.
