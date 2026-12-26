# Additional check of consumers: the translator's word-requirement branch

Date: 16 November 2026. Pinned core: `2227b2c99215c0b198101f8387eb216acafa6ce4`.
Role: independent reading of the sources and the saved results, without changing the product and without a new native run.

## F-EXP-01. The transfer of P56 does not reach the branch that the ordinary structured builder trains

**Established from the source.** The accepted R24/P56 corrects the whole-word check only in the dictionary of requirements by signature. The ordinary `TranslationStructuredBatchBuilder` creates a different kind of lesson, `expected '{requiredTerm}' for translated quality marker`. The recipient recognises this form and deliberately does not write it into the signature dictionary, but writes it into the source-marker dictionary. The reader of this dictionary still uses the substring `Contains`.

This is not a new discovery that two neighbouring `Contains` exist: the original P56 honestly lists them as an unchecked area. The new useful result of the audit is the connection of this boundary with the current ordinary writer of Q60 and its published training acceptance. The accepted result of R24 must not be used instead of a check of exactly this branch in the next transfer of Q60/Q64.

### The exact chain on the pinned slice

| Role | File and lines | Fact |
|---|---|---|
| Product writer | `27.TranslationDomain/TranslationStructuredBatchBuilder.cs:199–215` | Creates a verifier lesson with `translated quality marker`. The guard against identical negative/right text already acts at 188–196. |
| Lesson recipient | `27.TranslationDomain/TranslationTrainedUnits.cs:1488–1513` | `qualityMarkerIssue` excludes this record from the signature dictionary; `markerRequiredTerms.Add(req)` writes it by the source marker. |
| Already corrected reader | the same file, `QualityVerifierUnit.Verify:1415–1422` | The signature branch calls `ContainsRequiredTermAsWholeWords`. |
| Ordinary marker reader | the same file, `1424–1431` | `markerRequiredTerms.Any(required => candidateText.Contains(required, OrdinalIgnoreCase))`. |
| Ready common matcher | the same file, `1597–1671` | Maximal runs of letters/digits; case is ignored; a sequence of whole words is required. No knowledge of polarity or synonyms. |
| Current product training check | `Tests/ExperimentFixes/Q60TranslationVerifierAdmissionTests.cs:128–150` | Real builder → `new TranslationMachine()` → `TrainStructuredBatchAsync`; 3 pairs, 8 unit lessons. |
| Observation of the current acceptance | the same test, `162–213`; TRX below | The link `спокойно → calmly, serenely` (the Russian word means calmly) is restored; the presence of **any** admissible word, not all at once. |

### What was really measured before this audit

The original P56 (`experiments-v2/RP01-MICRO/P5601/results/attempt-0001/report.md:33–44,67–74,109–111`) stores the literal `ready`, `already`, `not ready`, `readyState`, `unready`. The gain 3/4→4/4 of the main panel and 2/4→4/4 of the edge panel concerns only the signature dictionary. The marker and concept memories are empty then. `not ready` stays admissible under the narrow lexical contract; this is not a recognition of the semantic correctness of the translation.

The current Q60 was accepted by commit `39d79aa76a390b764b423721a294324e86f77a6a`. I read `artifacts/fbe/FIX-N60/attempt-0001/tests/clean-final/q60-clean-final.trx` and analysed two `UnitTestResult` (both Passed). The saved literal observations:

- source: `Она спокойно закрыла окно.` (She calmly closed the window.);
- `She closed the window.` → rejected, `expected one of 'calmly|serenely' for source marker спокойно` (the marker means calmly);
- `She serenely closed the window.` → accepted;
- learned marker terms: `calmly, serenely`.

These are saved results of someone else's run; there are no new runs here. They confirm the corrected admission of lessons and the preservation of two learned alternatives. They contain no case where the letters `calmly` stand inside another word.

### Minimal correction

In the source-marker branch replace only the inner check `Contains` by the already existing `ContainsRequiredTermAsWholeWords`. Keep `Any`: both learned ways of expressing the meaning are lawful under the accepted Q60; turning the list into `All` would break `serenely` again.

Do not rewrite the builder, the tokenizer, the signature matcher, the concept branch, the thresholds or the list of synonyms. Do not assign a repetition of P56 or a repetition of the historical N60 A/B.

**Minimal check of the transfer:** reuse one existing Q60 fit of three rows; on its state keep the two present readings (omission fail / serenely pass) and add one distinguishing candidate with the required letters only inside another word, for example `She uncalmly closed the window.`. This is a **proposed new contract input**, not a saved observation, and not a new experiment on model generalisation. Before the correction the source `Contains` admits such a substring; after the correction no whole admissible word must match. If a new additional fit has to be avoided, add the reading to the existing case; separate matrices/50 repeats are not needed.

The check goes through the same product-trained verifier as the accepted Q60. Do not declare the full translation proven: in the current Q60 the verifier is read through a reflection accessor after real training. The reachability of `TrainedTranslationAdapter` and the phrase-map bypass are a separate boundary of the final output.

### Which current cards to strengthen

1. `11-translation-verifier-admission.md`: keep the accepted guard and the three rows of Q60; note the current source-marker reader and the limited next transfer of the matcher. Do not bring back the status "the whole guard is not implemented".
2. `111-post-p55-transfer-plan-2026-11-01.md`, P56/P60: P56 is closed in the signature scope. For the composite control of Q64 name where the requirement came from; a reference to R24 does not by itself prove the marker path.
3. `03-test-and-execution-contract.md`: for a transfer of a common helper record not only the method but also the actual branch/store where the ordinary writer puts the lesson. Check one distinguishing input of this branch.
4. `01-registry.md`: do not extend the scope of R24 retroactively; label the remainder of the marker reader as a new narrow consumer of the proven mechanism, keeping the existing work IDs.

## F-EXP-02. The card of Q60 lags behind the already published minimal solution

**Established from the documents and the source.** At the top of `11-translation-verifier-admission.md:8–10` stands "The common switch-on is held", then the missing old `TranslationVerifierAdmissionLearningTests.cs` and the non-assignment of new tests. The history of the card still proposes a repetition of four observations and a fresh-process programme. Meanwhile the current registry:189 contains a note of 15 November about the already accepted `39d79aa76a3`, the real file `Tests/ExperimentFixes/Q60TranslationVerifierAdmissionTests.cs` exists, and two named checks passed in the saved final TRX.

This does not mean that the historical N60 got 4/4: the published repair is explicitly limited to one marker and three rows. But an executor who opens the owning card gets the old assignment instead of the already working minimal solution.

**Minimal repair of the description:** add a current entry paragraph to the card: the guard is accepted; the negative example and the second learned alternative are accepted in the named 2/2, the historical 3/4 and its limits are kept; the next step is only the specific open consumer gap. Refer to the real existing test and the final TRX. Do not repeat the missing old suite and do not require the old large A/B as the entry into the transfer.

## Checks and limitations of this slice

- Done: reading of the current sources by SHA, comparison of the writer/reader branches, analysis of the saved TRX XML with the names and output of the two cases.
- Not done: a new `dotnet` build, native Train/Predict, runtime mutation or speed measurement.
- The original P56 and the current Q60 are not mixed into one experiment.
- Live-model/index drift was considered, but an ordinary mutation caller that changes the weights after the index is built is not confirmed. This hypothesis is **not included** in the detected defects.
- Q23/Q40 were considered: their already documented limits are not passed off here as new findings.

Applied: `test-integrity-SKILL.md` (check the branch that ran, not the number of assertions), `systematic-debugging-SKILL.md` (trace writer→memory→reader before proposing an edit), `score-interpretation-SKILL.md` (separate false accept/false reject, a narrow result), `experiment-design-SKILL.md` (do not mix the whole-word factor with polarity/generalisation; keep the original results).

