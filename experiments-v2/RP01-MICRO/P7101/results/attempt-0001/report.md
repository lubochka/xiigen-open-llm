# Experiment 71: two alphabets of events on one panel of laws: both alphabets remained at the ceiling of a constant answer, and the lower perplexity turned out to belong to the arm that lost the question altogether

Domain: a programming language, the recognition of the structure of code in C#: the next return or throw.
Passport: "two alphabets of events and a common reference of the next law" (`P71-PRIMARY-01`), subcase "perplexity of different alphabets of events" (`P71.1`), the profile of the check "sequence of the actions of a flow" (`D08`).
Executor: Opus 5 (`claude-opus-5`), the requested mode of effort is the maximum.
Checker: an independent check by a separate worker was not performed. The parent architect made a personal check of the readings and returned a bounded work order for correcting the record; both named defects of the record are removed, the measured numbers were not changed.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is the memory of pairs of events `BigramModelV2` from `12.SemanticCompiler/Prediction/NgramPredictor.cs`, one separate instance per arm. The raw "before": `before.json`, the section `состояние_до_обучения` (the state before the training): two named refusals `MODEL_NOT_TRAINED` ("Not trained"), 0 non-empty pairs, the vocabulary of the model 0. The raw "after": `after.json`: 2 non-empty pairs in arm A and 6 in arm B, the vocabulary of the model 3 and 5, both counts agreed with an independent count over the same stream.
hypothesis_status: **NOT_SUPPORTED_IN_VALID_COMPARISON** for the primary axis of the passport (correctness and coverage on one panel of laws). The comparison is valid: both arms were trained, but not one of the four decisions received a distinguishing signal, and the correctness of both arms equals the control of a constant answer.

Sources: the card of the passport `docs/plans/replanning-possible-diffs/experimets/cards/P71-perplexity-alphabet.md` (the fingerprint before and after the work matched: `8e78c35e…b14dc8`); the snapshot of the original design `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; the raw readings next to this file: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `step-journal.json`, `build.out.txt`, `run.out.txt`, and also the bytes of the readings before the restoration of the record, `metrics.json.до-восстановления` and `after.json.до-восстановления` (the suffix means "before the restoration"). The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7101/Run-Experiment.ps1"`, the code of the build 0, the code of the run 0, 33.387 s in total out of a limit of 1800 s. The updates that took place are recorded separately from the defect of saving (see the section "The defect of the record"); unknown quantities are marked by words, there are no arms that were not performed.

## What was changed

The only factor is **the alphabet of events** by which one and the same source code is marked up.

- **Arm A** is level 2: the words of the identifiers after throwing away the function words, cutting off the endings and gathering into synonym operations (`SemanticTokenizerPipeline.Level2Tokens`).
- **Arm B** is level 3: twelve logical predicates taken from the nodes of the parse tree of the code (`SemanticTokenizerPipeline.Level3Tokens`).

Everything else is the same: the sources and their order, the teacher, the panel of two exam laws, the reader of the law of the next event, the rule of cutting the probe, the rule of a tie in favour of the return.

A lesson is written into the memory of pairs of events: the source text → the markup into events of the chosen alphabet → the vocabulary over the training stream → `BigramModelV2.Train` → the table of counters of pairs. This memory is read by the same common reader through `BigramModelV2.Probability`: it compares the conditional probability of two candidates, "return" and "throw". The reference is obtained separately, by the kind of the node of the parse tree (the first `ReturnStatementSyntax` or `ThrowStatementSyntax`), and is not passed to the reader.

**A is the original code.** The teacher is called by a reference from the product project `12.SemanticCompiler`, without copying: `NgramPredictor.cs` (the fingerprint `0cef08e6…96415`). Only the tagger is copied into the host of the experiment, because the mapping of a node into a predicate (`ToLogicalPredicate`) is marked in the original as internal for its own assembly.

**B is a concrete edit only of the experimental copy.** In the copy of the tagger (`src/SemanticTokenizerPipeline.cs`, 327 lines, the fingerprint `d9e0c6ae…a69e14`; the original `35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs`, the fingerprint `32cfe314…ec200`) there are exactly two differences, and both are named:

1. a mechanical one: the line of the namespace is changed for the isolation of the host, it does not change the behaviour;
2. **the only change of behaviour**: in `Level3Tokens` the silent fallback of level 3 to level 2 is switched off. The original, line 55: `return result.Count >= 4 ? result : Level2Tokens(csharpSource);`. The exam probe has exactly one event, therefore the original would silently have given out the alphabet of level 2, and arm B would have turned into a second arm A without a trace in the readings. The visibility of this fallback is a separate subcase "the fall of level 3 must be visible" (`P71.2`), the rule of one factor forbids mixing it with the current one.

The new adapter of the probe (`src/ProbeAdapter.cs`, 130 lines, the fingerprint `f6b9e37f…155b50`) is assigned by the passport as something to be implemented. It cuts the source text of the exam before the first keyword token `return` or `throw`, **in the same way for both arms**. This is how a leak of the label that was found before the launch is solved: if the probe had been cut by the list of events of level 2, the words `system` and `excep` from `new System.Exception()` would have got into it, that is, the answer itself in disguise. The condition of refutation is checked by machine and did not fire: the events of the probes of arm A are empty, there are no words `System`/`Exception` in the texts of the probes (`arms.json`, the section `условие_опровержения` (the condition of refutation)).

## What it was checked on

The training stream is a concatenation of four sources separated by a line feed, in this order (the fingerprint of the concatenation is `0a97aff9…1a735b7`):

| No. | Source | Fingerprint |
|---|---|---|
| 1 | `class R_1{int M(int x){if(x<1)return 1;return x;}}` | `9bdb1ccb…f45c5a` |
| 2 | `class T_1{int M(int x){if(x<1)throw new System.Exception();return x;}}` | `ade77f94…c87e715` |
| 3 | `class R_2{int M(int x){if(x<2)return 2;return x;}}` | `8bdd9dbe…f53b256` |
| 4 | `class T_2{int M(int x){if(x<2)throw new System.Exception();return x;}}` | `6d64b67c…4c63554` |

The exam is two laws: `class R_3{…return 3;…}` (the fingerprint `c6cff3ca…6539d6`, the reference is a return) and `class T_3{…throw new System.Exception();…}` (the fingerprint `6adf04f0…0d4e772f`, the reference is a throw). The negative control is `class C_0{int M(int x){return x;}}` (the fingerprint `b1ddf696…fa5a0875`), one and the same text for both arms.

The probes after the cutting, verbatim:

| Law | Probe | What it is bounded by | Fingerprint |
|---|---|---|---|
| R_3 | `class R_3{int M(int x){if(x<3)` | the token `return` (`ReturnKeyword`), character 30 | `ac5c1a8c…cd288f` |
| T_3 | `class T_3{int M(int x){if(x<3)` | the token `throw` (`ThrowKeyword`), character 30 | `33634820…2d32e4c5` |
| control C_0 | `class C_0{int M(int x){` | the token `return` (`ReturnKeyword`), character 23 | `bca1071a…cc1be70` |

The initial state: two fresh instances of the memory of pairs of events, without saved weights. Before the training both returned **a named refusal** `MODEL_NOT_TRAINED` ("Not trained") to the request of measuring the perplexity: exactly a refusal is recorded and not a zero accuracy. The fingerprints are taken before the first call to the model, the order is proven by timestamps (`05:32:39` against `05:32:40`, the field `отпечатки_раньше_первого_вызова: true` (the fingerprints are earlier than the first call)).

What came out of the data in each alphabet:

| Quantity | Arm A (level 2) | Arm B (level 3) |
|---|---|---|
| Training stream of events | `system, excep, system, excep` (4) | `BRANCH, RETURN, RETURN, BRANCH, THROW, CREATE, RETURN, BRANCH, RETURN, RETURN, BRANCH, THROW, CREATE, RETURN` (14) |
| Vocabulary over the training stream | `system=0, excep=1` (2) | `BRANCH=0, RETURN=1, THROW=2, CREATE=3` (4) |
| Exam stream | `system, excep` (2) | `BRANCH, RETURN, RETURN, BRANCH, THROW, CREATE, RETURN` (7) |
| Events of the candidate "return" | **empty** | `RETURN` |
| Events of the candidate "throw" | **empty** | `THROW` |
| Events of the probe R_3 and T_3 | **empty** and **empty** | `BRANCH` and `BRANCH` |

The budget, planned and actual, matched completely: 2 calls of the training: 2; one full pass of the training stream per arm: one; 4 decisions of the reader: 4; 4 final measurements of the perplexity: 4; 0 neural calls: 0.

The operations beyond the passport are listed separately and not included in the main result:

1. **the negative control** (the obligatory control of the parent architect): an input without distinguishing features, one and the same for both arms: 2 additional decisions of the reader, 0 additional trainings, 0 additional measurements of the perplexity;
2. **a measurement of the perplexity on untrained instances** for the sake of recording the named refusal (the parent's work order): 2 additional calls of the measurement; they did not become a measurement: both returned the refusal `MODEL_NOT_TRAINED`.

The control of a constant representation remained analytical, as the passport prescribed: with an alphabet of one event the smoothed probability equals (n+1)/(n+1)=1, the logarithm is 0, the perplexity is 2⁰=1: zero calls of the model. It proves that a perplexity of about one is compatible with a complete loss of the distinction between a return and a throw.

## What came out

The main table. Every actual answer and the reference are given line by line; the call for arm A differs from that for arm B only by the alphabet.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| A measurement of the perplexity is possible at all | the refusal `MODEL_NOT_TRAINED` | yes | the refusal `MODEL_NOT_TRAINED` | yes | the training took place in both arms: before the lessons the mechanism refuses to measure, after them it answers |
| Non-empty pairs in the table of counters, count | 0 | 2 | 0 | 6 | the memory was filled; an independent count over the same stream gave the same 2 and 6 |
| Size of the vocabulary of the model, count | 0 | 3 | 0 | 5 | the alphabet of level 3 is three times richer on this corpus |
| Perplexity on its own training stream | not measured (a refusal) | 1.771098 | not measured (a refusal) | 2.705860 | **lower in A, but this is not quality**, see below |
| Perplexity on its own exam stream | not measured (a refusal) | 1.666667 | not measured (a refusal) | 2.723762 | the same; the units of different alphabets are not comparable |
| Right predictions inside its own stream (training), share | not measured | 1.000000 | not measured | 0.692308 | in A the stream degenerated to two alternating events |
| Right predictions inside its own stream (exam), share | not measured | 1.000000 | not measured | 0.666667 | the same |
| **Correctness on the panel of laws** | not measured | **1/2 (0.5)** | not measured | **1/2 (0.5)** | **both arms are exactly at the ceiling of a constant answer; neither has a gain in correctness** |
| Decisions with a distinguishing signal, out of 2 | not measured | **0** | not measured | **0** | the coverage by a signal is 0 in both arms |
| Right ones among the decisions with a signal | not measured | not measured | not measured | not measured | not one decision had a signal, therefore the quantity is not defined |
| Events of the probe, count | not applicable | **0** | not applicable | **1** | the only measured advantage of B: its alphabet represents the probe at least somehow |
| Layers of the model, all and trainable | not applicable | not applicable | not applicable | not applicable | the memory of pairs of events is a table of counters and not a neural network; 0 neural updates |
| Levels Unit/Flow and the executed depth | not applicable | not applicable | not applicable | not applicable | the isolated host calls the memory of pairs of events directly |

Every actual answer and the reference (the four assigned decisions):

| Arm | Law | Events of the probe | Predicates | Candidates | Quantities compared | Answer | Reference | Right |
|---|---|---|---:|---|---|---|---|---|
| A | R_3 | empty | 0 | empty and empty | there are no quantities: the prescribed encoding of the candidates gave an empty sequence, the conditional probability was not requested a single time | RETURN | RETURN | **right** |
| A | T_3 | empty | 0 | empty and empty | the same | RETURN | THROW | **wrong** |
| B | R_3 | `BRANCH` | 1 | `RETURN` and `THROW` | P(BRANCH→RETURN)=1/3 against P(BRANCH→THROW)=1/3: **equal** | RETURN | RETURN | **right** |
| B | T_3 | `BRANCH` | 1 | `RETURN` and `THROW` | the same, equal | RETURN | THROW | **wrong** |

The negative control, an input without distinguishing features, the same text for both arms:

| Arm | Events of the probe | Quantities compared | Answer | Reference | Right |
|---|---|---|---|---|---|
| A | empty | there are no quantities: the candidates are empty | RETURN | RETURN | right, but **only by the tie rule** |
| B | empty | there are no quantities: the context is empty, there is nothing to condition the first event of a candidate by | RETURN | RETURN | right, but **only by the tie rule** |

The control worked as intended: on an input without features both arms gave exactly the same answer as on the real probes. So the answer of the arms did not depend on the input at all, and the match with the reference on two rows of four is not a sign of a skill.

Why arm B came out with an exact tie. The counters after the training: `BRANCH → RETURN = 2`, `BRANCH → THROW = 2`, the sum over the row `BRANCH` = 4, the vocabulary of the model = 5. By the mechanism's own formula (`NgramPredictor.cs:163`, `(count + 1.0) / (rowTotal + vocabSize)`) both probabilities equal (2+1)/(4+5) = 1/3 exactly. The training set is balanced by construction, two laws with a return and two with a throw, and the probes of both exam laws come down to one and the same single event `BRANCH`. The passport directly allowed this outcome: "identical visible prefixes can make the task ambiguous: this is an admissible negative result".

Why arm A turned out to have neither a probe nor candidates. Level 1 throws out everything shorter than two characters (`Where(w => w.Length >= 2)`, the original of the tagger, line 36). After the splitting of the identifiers of this corpus only one-letter pieces remain: `R_3` → `r`, `3`; `M` → `m`; `x` → `x`. Therefore level 2 kept exactly two words of the training stream, `system` and `excep` from `new System.Exception()`. The candidates are empty for another reason: level 0 collects only identifier tokens, and `return` and `throw` are keywords, therefore `Level2Tokens("return")` and `Level2Tokens("throw")` give empty sequences. I did **not improve** the encoding of the candidates prescribed by the passport: this is a measured property of the arm and not a reason to change it, otherwise a second factor would have appeared.

The cost and the observations, without an established causality:

| Observation | Value |
|---|---|
| Time of the training of arm A | 19.413 ms |
| Time of the training of arm B | 1.500 ms |
| Bytes allocated for a separate training | not measured: the difference of the counter is below its resolution (the raw difference is 0 in both arms) |
| Bytes allocated for both trainings, the wide section | 8 200 |
| Peak of the working set of the process | 44 580 864 bytes |
| Time of the whole experiment | 33.387 s out of a limit of 1800 s |

**An obligatory reservation about time.** 19.413 ms against 1.5 ms must not be attributed to the factor under study: arm A went first and paid for the warm-up of the runtime: the first parse of code, the first loading of the assemblies, the first just-in-time compilation. There is no separate control for the warm-up in the budget of the experiment. The experiment lasts a few milliseconds and was performed once, therefore the difference in time between the arms is here an observation and not a result.

**About the record of the allocated bytes.** The instrument is one and the same, `GC.GetTotalAllocatedBytes()` in the inexact mode by default; it is updated not at every allocation but at a change of the allocation buffer. Therefore on the narrow section of one training the difference came out as zero, and on the wide section, from the point before both trainings to the point after them, including the count of the pairs, the building of the vocabularies and the log lines, the counter gave 8 200 bytes. A zero with a non-empty common total is not a measurement, therefore in the readings it is replaced by the words "not measured", and the raw reading is kept in a separate field. The common total of 8 200 bytes was not changed.

## The defect of the record and how it is removed

This is a defect of saving and not of the measurement, and it was found by the personal check of the parent architect.

**What there was.** In `metrics.json` the field `решения_на_панели` (the decisions on the panel) contained four empty objects `{}`, and `отрицательный_контроль.решения` (the decisions of the negative control) contained two empty ones. There was no line-by-line machine table "actual answer against the reference" in the readings, although both the passport and the work order require it.

**The cause, proven by an experiment and not by an assumption.** The standard .NET serializer by default writes properties and **ignores fields**: `JsonSerializerOptions.IncludeFields` equals `False`. The record of a decision in the program of the experiment is declared through public fields, and this is why it was saved as an empty object. Checked by a direct experiment in a separate shell: an object with public fields gives `{}` with the default settings; the same object through properties gives a full record; with `IncludeFields = true` the fields are written. All the other readings survived exactly because they were assembled with dictionaries and lists and not with fields.

**What survived.** The run log of 16 lines is in `metrics.json` (`журнал_опыта`, the experiment log) and in `run.out.txt`. It was printed by the program itself from the live record of a decision, and it contains for all six decisions: the arm, the law, the events of the probe, the number of predicates, the answer, the signal flag, the reference and right/wrong. The text and the fingerprint of every probe, the events of the candidates and the references are in `arms.json`. The counters of pairs and the sizes of the vocabularies are in `after.json`.

**What was lost as a measurement and how it is restored.** The numerical values of the conditional probability. They are restored by a computation from the saved counters of pairs from `after.json` by the mechanism's own formula (`NgramPredictor.cs:163`) and are marked in the readings as **computed from the raw data and not read from the model**. For every field of the restored table its source is named (the field `источник_полей`, the source of the fields).

**Why the run is not repeated.** The trained state of the memory of pairs of events is not saved anywhere: the class has neither an export nor a load. A repeated run of the reader would have required a repeated training, and the card directly forbids repeating a training because of a late error of saving or serialization. Therefore the run, the training, the data, the factor and the budget are not touched; not one measured number is changed. The comparison confirmed this by machine: the perplexities, the shares of right predictions, the non-empty pairs, the sizes of the vocabularies, the counters of pairs, the time of the training and the common total of bytes match the bytes before the restoration. The bytes before the edit are saved next to it: `metrics.json.до-восстановления`, `after.json.до-восстановления`. The restoration is performed by the script `Rebuild-Readings.ps1` (the fingerprint `dcc05afa…770bcb`), it makes not a single call of the model.

**The correction in the code.** In `Program.cs`, `IncludeFields = true` was added to the write settings. The run went **without** this line, therefore the fingerprint of `Program.cs` in `before.json` and `step-journal.json`, which is `c3bda4d4…65fa4`, 1268 lines, belongs to the bytes before the correction; after the correction the fingerprint is `7e1cf6b7…8efd4e`, 1279 lines. Both values are named here so that the divergence of the fingerprint from the recorded one is visible at once and does not look like a substitution.

## The gains and the deteriorations

**The measured gain of arm B is the representability of the input.** The alphabet of level 3 represented the exam probe by one real predicate (`BRANCH`), the alphabet of level 2 by zero events. On the exam stream 7 events against 2, the vocabulary of the model 5 against 3. This is a success on the axis "coverage of the representation" for this domain: level 3 keeps the control skeleton of the code, level 2 keeps nothing on this corpus except the name of the type of the exception.

**The measured deterioration of arm B next to it is a higher perplexity.** 2.705860 against 1.771098 on the training stream and 2.723762 against 1.666667 on the exam one. And exactly this deterioration is the main useful result of the experiment, because it confirms by a number the warning of the passport itself: a percentage decrease of the perplexity between different alphabets is not a quality of the representation. Arm A received a perplexity 35 % lower **because it lost the question altogether**: its alphabet on this corpus came down to two alternating words, predictable by heart (right predictions inside the stream 1.000000), and at the same time it could represent neither the probe nor the candidates. The analytical control of a constant representation sets the limit of this same scale: an alphabet of one event gives a perplexity of exactly 1 with a complete loss of distinctions. Arm A with its perplexity of 1.67–1.77 stands noticeably closer to this degenerate limit than arm B.

**What nobody won.** Correctness on the panel of laws: 1/2 in both arms, exactly as much is given by the constant answer "return" without any model and without a single call. The coverage by a distinguishing signal: 0 of 2 in both arms. The passport does not require a growth of correctness, but there is nothing here to declare a success either: on this panel not one alphabet gave the model a distinguishing signal.

**What the experiment did not worsen.** The product code is not changed by a single line; only the experimental copy of the tagger is changed, and only in one named place. The card of the passport was not changed: the fingerprint before and after the work matched.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** That on this corpus and this panel the alphabet of level 2 is physically unable to represent either the probe or the candidates, while the alphabet of level 3 represents the probe by one predicate but gets an exact tie from it. That the perplexities of two alphabets are not comparable by percentages and that the lower perplexity here belongs to the arm that lost the distinction. That the training took place in both arms: before the lessons the mechanism refuses to measure with a named refusal, after them the tables of counters are not empty, and this is confirmed by two independent counts.

**What the measurement did not measure.** Generalisation on other corpora: the panel consists of two laws, the conclusion concerns only it. The quality of the alphabet of level 3 on inputs where the distinguishing feature gets into the prefix: there are no such inputs in the assigned set. The reason of the difference in time between the arms: the warm-up of the runtime was not controlled. The behaviour of the product code: the only product mechanism called by a reference is the memory of pairs of events, and it did not once behave unexpectedly.

**Why the panel turned out to be undecidable: a limitation of the composition of the data and not of the model.** The two exam laws differ in exactly one thing: the name of the class (`R_3` against `T_3`). Their condition of the branch is the same (`x<3`), and neither of the two alphabets turns the name of the class into an event: level 3 does not encode it at all, level 2 throws it out as too short. So the answer on this panel cannot be derived from the prefix in **either** alphabet, and both arms were bound to land on the ceiling of a constant answer. This is the assigned composition of the data, and the executor is forbidden to change it; the exact corrected recipe is assigned by the author of the card. A substantive proposal to the author: to take a composition where the distinguishing feature lies exactly in the prefix, as in the very profile of the check "the structure and classification of C#", where `if(x==null)` requires a guard return and the neighbouring law with the same marker requires a throw. Then arm B will get a distinguishing event (`NULL_GUARD` against `BRANCH`), and the correctness will become a measurable quantity and not a ceiling.

**An exact candidate for a change of the product code, for Luba's decision.** The source method: `35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs`, the method `Level3Tokens`, line 55:

    return result.Count >= 4 ? result : Level2Tokens(csharpSource);

A measured ground and not a reasoning: having switched this fallback off in the copy, I recorded the number of found predicates for every probe, and the fallback **would have fired for all three probes**: 1 predicate for R_3, 1 for T_3, 0 for the control, with the threshold 4. That is, in the product, on short inputs the metric of level 3 silently measures the alphabet of level 2, and there is not a trace of this in the report. The proposed edit: to return, together with the list of predicates, an indicator of the representation that was applied and the reason for the fallback, and to exclude the examples that fell back from the denominator of the quality "only level 3", preserving the common count of the answered ones. This is a correction of the attribution and not an improvement of the model, and it coincides exactly with the separate subcase "the fall of level 3 must be visible" (`P71.2`), therefore here it is exactly a candidate for a decision and not performed work. The main code is not changed automatically; no new runs were made for the sake of writing the report.

**A second candidate, a smaller one.** The record of a decision in the host of the experiment is declared through public fields, and the standard serializer lost it. If such a technique occurs in the product readings, the same loss will happen silently. A safe edit for the future is to declare the records of readings through properties or to set `IncludeFields = true` in the write settings; in the host of the experiment this is already done.
