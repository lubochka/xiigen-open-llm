# P56-PRIMARY-01: the verifier stopped considering "already" a correct translation of the word "ready"

Domain: Translation (the profile of the check D05, Russian → English).
Executor: Claude Opus 5 (`claude-opus-5`), the reasoning effort is the maximum.
Checker: the check was not performed. No independent checker was involved in this experiment; everything below is a self-check of the test bench and my own observations.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the unit that verifies the quality of a translation (`QualityVerifierUnit`); the raw state before and after the training is in `after.json`, the field `состояние_после_обучения` (the state after the training), the fingerprints `f933d2be…` → `a47fa311…`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the correctness of the verdict on the assigned panel and for the axis of confidence.
Sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/P56-verifier-context.md`; the raw evidence `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json` in this same folder; the logs of the build and the run: `experiments-v2/_runners/P56-WHOLE-TOKEN-REQUIRED-attempt-0001/`; the fingerprints of the product sources are in the same place, `product-source-pins-attempt-03.txt`; the branch tip at the moment of the run `e1bc67a3cb5e90d6c0a82a133ab15bceb47dafd9`.

## What was changed

The unit that verifies the quality of a translation learns from the analysis of an error: it is given the example "the translation is wrong because the word `ready` was expected", and it remembers this word as obligatory for the given structural signature of a sentence. Later, when a new candidate of a translation comes, it checks whether this obligatory word is in it.

The whole trouble is in **how** it checks this. The product code searches for the obligatory word as **a piece of text inside the candidate**: the file `27.TranslationDomain/TranslationTrainedUnits.cs`, the method `QualityVerifierUnit.Verify`, line 1058:

```csharp
if (!candidateText.Contains(required, StringComparison.OrdinalIgnoreCase))
```

The word `already` contains the letters `ready` inside itself. So the candidate "already" passes the check as fully correct, and receives the highest score of confidence 1.00.

One changed factor: instead of a search for a piece of text, the obligatory word is compared with the **whole words** of the candidate. The text is cut into sequences of Unicode letters and digits (spaces and punctuation marks are separators), and every whole word is compared with the obligatory one without regard to case.

- **Arm A** is the whole product unit, connected by a reference to the project `27.TranslationDomain`. This is not a copy, this is the real product code.
- **Arm A-prime** is a copy of the product logic with the factor **switched off**. It is needed only to check the fidelity of the copy.
- **Arm B** is the same copy with the comparison of whole words **switched on**.

The training chain is entirely the product one: a lesson writes `QualityVerifierUnit.TrainOnExample` (line 1095) through the parser `TryParseRequiredTerm` (line 1249); the state is a dictionary of obligatory words by signature (`_requiredTermsBySignature`, line 1046); this state is read by the ordinary consumer `Verify` (line 1052). The product code was not changed by a single letter.

## What it was checked on

**The lesson (one and the same for all the arms).** The source text is «запусти процесс» ("start the process"), the candidate is "already", the chosen analysis is "did not pass, `ready` was expected", the score is 0.42, the signature is `IMPERATIVE_V|LAUNCH_OP`. The obligatory word is not substituted into the answer: the unit itself extracts it from the text of the analysis.

**The main panel, the reference is declared before the run** (it is recorded as constants in the source of the test bench and got into `before.json` before even one arm was executed):

| row | candidate | reference | why |
|---|---|---|---|
| R1 | `ready` | pass | the obligatory word is there as a whole |
| R2 | `already` | reject | **the distinguishing row**: the word is there only as a piece of another word |
| R3 | `not ready` | pass | the narrow rule of a whole word; the polarity is not checked by it: this is not a semantic reference |
| R4 | an empty string | reject | the obligatory word is not there |

**The edge panel, its reference is also declared before the run:** `READY` → pass (the case does not matter); `ready.` → pass (the full stop is a separator); `readyState` → reject (a compound identifier); `unready` → reject (a prefix).

**The initial state:** an empty memory, not a single learned rule.

**The budget.** The plan of the card: 1 lesson and 14 checks. The fact: **5 lessons and 42 checks**. I declare the excess explicitly, with a breakdown, below in a separate section.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Correct verdicts, main panel of 4 | 2 | 3 | 2 | 4 | B − A = **+1 row**; both arms are above the limit of a constant answer, B is above A |
| The limit of a constant answer, main panel of 4 | 2 | 2 | 2 | 2 | the best constant answer guesses 2; the cold run = 2, that is, it **did not exceed the limit** |
| Correct verdicts, edge panel of 4 | not measured | 2 | not measured | 4 | **on the edges A did not exceed the limit (2 of 4)**, B exceeded it |
| False admissions (a wrong candidate is accepted), main panel | 2 | 1 | 2 | **0** | the only false admission of A is row R2 |
| The greatest confidence on a false admission | 1.00 | **1.00** | 1.00 | there are no false admissions | A confidently accepts a wrong translation at the maximum of the scale |
| The confidence on the distinguishing row R2 | 1.00 | 1.00 | 1.00 | **0.85** | B does not simply reject but also lowers the confidence |
| Learned obligatory words in the memory | 0 | 1 | 0 | 1 | both arms were trained equally |
| Share of the rows that answered | 4 of 4 | 4 of 4 | 4 of 4 | 4 of 4 | **the coverage did not change**; only the correctness changed |

**Every actual answer of the panel (reference → A → B):**

| row | candidate | reference | A: verdict / confidence | B: verdict / confidence |
|---|---|---|---|---|
| R1 | `ready` | pass | passed / 1.00: correct | passed / 1.00: correct |
| R2 | `already` | reject | **passed / 1.00: ERROR** | rejected / 0.85: correct |
| R3 | `not ready` | pass | passed / 1.00: correct | passed / 1.00: correct |
| R4 | an empty string | reject | rejected / 0.85: correct | rejected / 0.85: correct |
| E1 | `READY` | pass | passed / 1.00: correct | passed / 1.00: correct |
| E2 | `ready.` | pass | passed / 1.00: correct | passed / 1.00: correct |
| E3 | `readyState` | reject | **passed / 1.00: ERROR** | rejected / 0.85: correct |
| E4 | `unready` | reject | **passed / 1.00: ERROR** | rejected / 0.85: correct |

**The obligatory controls: what was expected → what was observed.**

| Control | Expected | Observed | Outcome |
|---|---|---|---|
| The training took place | the fingerprint of the state changes, the memory is not empty | `f933d2be…` → `a47fa311…` in both arms; the memory has exactly 1 obligatory word `ready` under the signature `IMPERATIVE_V|LAUNCH_OP` | passed |
| Lessons assigned against performed | a match | 5 assigned, 5 performed | passed |
| The limit of a constant answer | to be named and compared | the limit is 2 of 4; the cold run 2 (**did not exceed it**), A 3 (exceeded), B 4 (exceeded); on the edges A 2 (**did not exceed it**), B 4 | passed |
| The cold run before the training | a unit without rules lets everything pass | the product 2 of 4, copy B 2 of 4, zero remarks on all the rows | passed |
| The fidelity of the copy | the copy with the factor switched off matches the product **on all** the rows | it matched on 8 of 8 by the verdict, the confidence, the route and the verbatim text of the remark | passed |
| Sensitivity, probe 1: an element of the memory is removed | the result falls | 4 of 4 → **2 of 4** | passed |
| Sensitivity, probe 2: a learned value is substituted (`zzqq` instead of `ready`) | the result falls, and the lawful `ready` stops passing: so the answer is assembled from the memory and not from the reference | 4 of 4 → **2 of 4**; `ready` is rejected with the remark "expected 'zzqq'" | passed |
| Sensitivity, probe 3: an empty memory | the result falls | 4 of 4 → **2 of 4** | passed |
| The reachability of the addressed path | the ordinary consumer gets to the studied line | it does: all the remarks of both arms are given out by the branch of the signature; the branch of the source label is empty and does not take part (see the limit of the conclusion) | passed with a reservation |
| A cold load | after the state is unloaded and loaded again the verdicts are the same | the state is byte for byte the same, `ready` is passed, `already` is rejected | passed |

**The cost of the training transition.** One and the same lesson: the product 121 789 µs and 41 808 bytes of allocations; the copy 4 094 µs and 39 416 bytes. The allocations are practically equal (a difference of 2.4 KB), therefore the difference in time is almost certainly a warm-up at the first call (the construction of the tokenizer and the just-in-time compilation), and **not** a difference in the work. I do not establish causality: there is one run, I made no repeats. The whole run is 11 660.8 ms, the peak of the working set of the process is 36 380 672 bytes.

**Layers and levels.** There are no layers of a neural model: what is trained is a discrete memory of rules, not weights. Neural updates: 0. There is one level: the trainable unit (`ILogicalUnit`); the flow and the orchestrator are not involved in the experiment. The executed depth is "trainer → state → ordinary reader" inside one unit.

## The gains and the deteriorations

**The gain in correctness.** On the main panel +1 correct verdict (3 → 4 of 4), on the edge one +2 (2 → 4 of 4). The only false admission is removed.

**The gain in confidence is a separate axis, and it is more important than the arithmetic.** In arm A a wrong candidate is accepted **with the maximum confidence 1.00 and without a single remark**. This is a defect in its own right: even if the accuracy had not changed, the system confidently asserts what is wrong. In arm B there are no false admissions at all, and on the distinguishing row the confidence goes down to 0.85 and an intelligible remark with the text of the expected word appears.

**The coverage did not change.** The reader answers all 4 rows in both arms. I do not claim a growth of coverage: only the correctness changed.

**No deteriorations were observed.** Not one row that was correct in A became wrong in B; the lawful candidates `ready`, `READY`, `ready.` passed in both arms. This is true **only for this panel of eight rows**: the panel is narrow, and the absence of deteriorations on it does not mean their absence in general.

## The limit of the conclusion and the candidate of a change

**What the experiment does NOT prove, honestly.**

1. **The main panel has only one distinguishing row of four (R2).** The gain "3 of 4 → 4 of 4" rests on exactly one candidate. This is an **arithmetical** gain on a narrow panel and not a proof of a general growth of the quality of the translation. On the edge panel there are two distinguishing rows of four (`readyState`, `unready`).
2. **The polarity is not corrected and is not passed off as a success.** The row `not ready` passes in both arms. The narrow rule of a whole word does not check negation: a translation that is opposite in meaning is not caught by this edit. This is recorded in the reference in advance and not explained retroactively.
3. **Only one of the three substring checks of the reader is corrected.** In the same method `Verify` there are two more places with the same `Contains`: the branch of the source label (line 1066) and the branch of the concepts (line 1078). In this experiment they are empty and did not take part: the training recorded not a single rule of a source label (`_requiredTermsBySourceMarker` is empty), not a single rule of a concept (`_conceptRules` is empty), and the source label of the controlled sequence is empty. So the correction is proven **only for the branch of the signature**.
4. **The signature of the panel is set in a controlled way, and it does not match the ordinary route.** I separately ran the real tokenizer on the text «запусти процесс» ("start the process"): it gives the signature `IMPERATIVE_V|RU:SUBJECT:MASC|RU:TENSE:PAST`, and both words receive the concept `UNKNOWN`. The card assigned the signature `IMPERATIVE_V|LAUNCH_OP`, and I used exactly that one, as prescribed. From this it follows (this is **a conclusion from the measured signature and from the code that was read, and not a separately run route**): on this source text the key under which the lesson is written and the key of the search during the check would not match, and in the ordinary route the learned rule would simply not be found. Moreover, writing a rule by signature requires the signature to contain the real name of a concept (`SignatureHasSpecificConcept`, line 1259), and the signature of the real tokenizer does not have it. This is a separate fault of the same chain, I **did not measure** it.
5. **The behaviour of one unit on eight rows is measured.** This is not a measurement of the quality of the translation, not a measurement of the whole product route and not a measurement of the ordinary consumer of a higher level (`TrainedTranslationAdapter`, `TranslationRoutingFlow`).
6. **The resources were taken by one run without repeats**: these are observations and not a proven causality.
7. **An independent check was not performed.**

## The log of the attempts, and why the field "problems" is empty

The measured result was given by the third attempt. The first two failed because of my own errors in the test bench; the product code, the data, the factor and the panel did not change even once. The raw logs of all three attempts are saved and not erased.

| attempt | what happened | reason | what I changed before the next attempt | evidence |
|---:|---|---|---|---|
| 01 | the build did not pass, code 6 | my typing error in the test bench: the report about the fidelity of the copy was returned as an unnamed type, and an access to its field did not compile (`error CS1061`) | I introduced the named records `FidelityRow` and `FidelityReport` | `build-attempt-01.log` |
| 02 | it was built, but the working process crashed, code `-532462766` (an unhandled .NET exception, `IndexOutOfRangeException`) | my error in the counter of the learned words: I parsed the text fingerprint of the state by splitting it at the "vertical bar" character, while the signature `IMPERATIVE_V|LAUNCH_OP` itself contains this character | I replaced the parsing of the text by a direct reading of the field through reflection (`CountNativeSignatureTerms`) | `run-attempt-02.err.log`, `run-attempt-02.exitcode.txt`, `build-attempt-02.log` |
| 03 | the run is completed, code 0 | — | — | `run-attempt-03.log`, `status.json` |

**Why these two crashes are not entered into the field "problems" of the raw measurements.** The field `проблемы` (problems) in `metrics.json` and `status.json` is filled by the working process itself, and it is a list of complaints **about a measurement that took place**: the training did not take place, the assigned and the performed lessons did not match, the copy diverged, a sensitivity probe did not fall, an arm did not exceed the limit of a constant answer. In attempts 01 and 02 there was no measurement at all: attempt 01 did not get as far as a launch, attempt 02 crashed before the arms were written, and `metrics.json` was not created in either case. Therefore the empty field "problems" of attempt 03 is read strictly as "there are no complaints about the performed measurement" and **does not mean** that there was only one attempt. Separately and directly: **these were my errors in the experimental test bench, and not the behaviour of the product and not a property of the data**; I did not edit the raw files of attempt 03 retroactively, the history of the attempts lives here and in the saved logs.

**The budget: the plan against the fact, with a breakdown.**

| | plan of the card | fact | excess |
|---|---:|---:|---:|
| Lessons | 1 | 5 | +4 |
| Checks (calls of `Verify`) | 14 | 42 | +28 |

**The breakdown of the excess by lessons (+4), line by line.** The content of the lesson is one and the same, while there are five operations of training, because every isolated instance of the unit must receive this lesson itself: the instances have no shared memory. These are **not five different lessons**.

| No. | to whom the lesson is given | content of the lesson | why it is obligatory | learned words in this instance |
|---:|---|---|---|---:|
| 1 | the product unit, arm A | the same: "`ready` was expected", the signature `IMPERATIVE_V|LAUNCH_OP` | without a lesson arm A has nothing to measure | 1 |
| 2 | the copy with the factor switched off, arm A-prime | **the same** | the obligatory control of the fidelity of the copy: only an equally trained copy can be compared with the product | 1 |
| 3 | the copy with the factor switched on, arm B | **the same** | the second arm of the comparison | 1 |
| 4 | a separate instance of copy B for probe 1 | **the same** | in the probe "an element of the memory is removed" the memory is spoiled; the measured arm B must not be spoiled | 1 |
| 5 | a separate instance of copy B for probe 2 | differs **only by the obligatory word**: `zzqq` instead of `ready` | the probe "a learned value is substituted" requires another word by design: otherwise it cannot be proven that the answer is assembled from the memory and not from the reference | 1 |

Rows 1–4 are literally one and the same lesson given to four isolated instances; row 5 is a deliberately changed obligatory word within the obligatory sensitivity probe. Therefore the memory of every instance has exactly 1 obligatory word, and the measurements show "learned obligatory words: the product 1, copy B 1".

The excess by checks (+28) is entirely the obligatory controls of the assignment:

- the cold run of copy B: 4 (the cold run of the second arm, it is also the probe of an empty memory);
- the copy with the factor switched off, the main panel: 4 (the fidelity of the copy);
- the copy with the factor switched off, the edge panel: 4 (the fidelity of the copy on the edges);
- the edge cases of arm A: 4;
- the edge cases of arm B: 4;
- sensitivity probe 1 (an element of the memory is removed): 4;
- sensitivity probe 2 (a learned value is substituted): 4.

The data, the factor and the panel did not change in the process; all the extra calls are controls and not a tailoring.

**The exact candidate for a transfer into the product (I did not change the product code itself).**

The file `27.TranslationDomain/TranslationTrainedUnits.cs`, the class `QualityVerifierUnit`, the method `Verify`, line 1058:

```csharp
// now:
if (!candidateText.Contains(required, StringComparison.OrdinalIgnoreCase))
    issues.Add($"expected '{required}' for signature {sourceTokens.Signature}");

// proposed:
if (!MatchesRequiredWholeToken(candidateText, required))
    issues.Add($"expected '{required}' for signature {sourceTokens.Signature}");
```

A new private method of the same class: the text of the candidate and the obligatory word are cut into sequences of Unicode letters and digits (`char.IsLetterOrDigit`, everything else is a separator); what counts as a match is a run of consecutive whole words of the candidate that equals the chain of words of the obligatory expression, the comparison is `OrdinalIgnoreCase`. The ready checked implementation is `CopiedQualityVerifierUnit.MatchesRequired` and `SplitWordTokens` in `experiments-v2/RP01-MICRO/P5601/Program.cs`.

The decision about the transfer is Luba's; the main code is not changed automatically. Lines 1066 (the branch of the source label) and 1078 (the branch of the concepts) contain the same substring comparison, but they were not measured in this experiment: their correction requires a separate experiment with its own panel.
