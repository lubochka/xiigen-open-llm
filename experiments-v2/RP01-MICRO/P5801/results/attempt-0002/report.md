# The fifty-eighth experiment, the second attempt: a real wrong answer makes the lesson meaningful, but by the construction of the product it does not reach the trained memory

Domain: the subject topic of the training is translation; the task is English→Russian, the family of pairs "feedback as a lesson".
Executor: the model of the current session (requested `opus` / `xhigh`; the exact name of the mode is not disclosed by the platform).
Checker: the check was not performed, this attempt had no independent reviewer. This is a self-check, and that is what it is called.

execution_status: COMPLETED. learning_validity: VALID_FOR_NAMED_UNIT: the trainable units
`SemanticTokenizerUnit` and `ExecutorUnit` of the translation area. hypothesis_status:
SUPPORTED_FOR_NAMED_METRIC by the indicator "fitness of the counterexample in the correcting lesson";
on the axis of the answer of the ordinary consumer the factor does not arrive, and this is named separately and not recorded
as a confirmation.

Sources: the passport of the card, the section "The active experiment P58-PRIMARY-01" and the subcase
"the lesson is built from the actual wrong answer"; the set is frozen and taken word for word from the reference
of the first attempt. The raw readings are `setup-probe.json`, `train-control.json`, `before.json`,
`arms.json`, `metrics.json`, `raw/run-train.stdout.txt`; the receipt is `status.json`.
The first attempt (`../attempt-0001`) was not changed by a single byte.

## The main thing that has to be understood from the first reading

A negative result on the second axis is **a real measured result, and not a shortcoming
of the set and not a failure of the experiment**. The degeneracy of the second axis is **a property of the construction of the product**:
the unit that learns physically does not read the side of the lesson where "this is how it is
wrong" lies. Therefore any choice of the content of this side is invisible for it. The experiment answered
the question of the card completely; the answer turned out to be "the factor does not get as far as this axis, and this is why".
Such an answer is more valuable than a green number obtained by fitting the set: a green number could
have been obtained here only by substituting the question.

## Why the product needs this, in plain words

A machine is taught to translate, it answers at an exam, and on one row it answers wrongly. From this
error a correcting lesson is composed, where the correct answer and an example of a wrong one stand side by side.
The question: what must lie in the place of the wrong example, a prepared string of the corpus or
the real wrong answer of the machine itself, and does this choice change anything at all.

## What was changed

The only factor is the source of the "rejected" side of the correcting lesson. Arm A takes
the prepared string of the corpus `[WRONG: missing translation]`. Arm B takes the actual
wrong answer of the same row. Everything else is the same: the same frozen set, the same
correct answer, the same number of the pair, the same way of constructing the signature, the same eight
setup lessons. Both arms call the real product builder of training batches
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs` and train the real product
units from `27.TranslationDomain/TranslationTrainedUnits.cs` by their own training method.
There are no copies of the product logic in the experiment at all: nothing that is needed has been removed from the product.

## What it was checked on

The frozen set: eight training rows and eight exam ones, word for word from the reference of the first
attempt. The budget: 24 setup lessons per arm (eight training pairs with three records
per pair), 3 correcting ones per arm (one pair with three records). There are three arms: two by the card and one
control arm for the measuring instrument.

**The equal start is proven:** after the setup lessons the trained state of all three arms
matched byte for byte, therefore the arms began from one and the same.

**The training is real, and it is proven by the control of the training:** on the training rows themselves the ordinary
consumer answered correctly 0 of 8 before the training and 8 of 8 after it.
This is exactly the proof that the lesson reached the memory and is read by the ordinary path. A growth of the accuracy on
an exam of OTHER sentences is not required and is not a proof of the training: the first
measurement corrected me in this, and I corrected not the data but my own check.

## What came out

| Indicator, unit and area | cold | after the setup | arm A | arm B | Meaning |
|---|---:|---:|---:|---:|---|
| Fit counterexamples in the lesson, of 1 | — | — | 0 | 1 | axis 1: the factor arrives, the arms are different |
| Correct answers on the training rows, of 8 | 0 | 8 | — | — | the training took place |
| Correct answers of the exam, of 8 | 0 | 0 | 1 | 1 | axis 2: the arms are equal |
| The trained state is changed by the lesson | — | — | yes | yes | the lesson is learned in both |
| The states of the two arms match byte for byte | — | — | — | — | yes: there is no trace of the factor |

The row chosen for the correction is the first wrong one in the pinned order: the request
"Anna opened the window", the reference «Анна открыла окно» (the same in Russian), the actual answer of the machine «Анна открыла дверь» ("Anna opened the door").

**The first axis, not degenerate, is the content of the lesson.** In arm A the builder put into the
"rejected" side the text «Анна открыла окно» ("Anna opened the window"), that is, **the very same correct answer**:
the lesson presents the correct answer as an example of a wrong one, and there is no counterexample in it at all.
In arm B there stands «Анна открыла дверь» ("Anna opened the door"), a real wrong answer of the machine. Fit
counterexamples: zero against one. The hypothesis of the card is confirmed on this axis.

Why arm A degenerates is seen in the code: the string of the corpus begins with a bracket, therefore an explicit
rejected answer is not extracted from it; then the rejection type "missing"
is compared with the list of the signs of an omission in `IsOmissionLikeRejectedType`, where there are `omission`,
`missed`, `lost`, `drop`, `marker`, but **the word `missing` is not there**: "missing" is not equal to "missed".
Not finding a sign, the builder returns the correct translation.

**The second axis, degenerate by construction, is the answer of the ordinary consumer.** The correcting lesson
DOES CHANGE the state in both arms: the correct answer is remembered, and the exam rises from
0 to 1 of 8. But the change in the two arms is **byte for byte
the same**, and the answers match line by line. In the trained state the factor of the experiment leaves
no trace whatever.

| Exam row | Reference | Answer of arm A | Answer of arm B | Comparison |
|---|---|---|---|---|
| e1 Anna opened the window | «Анна открыла окно» ("Anna opened the window") | «Анна открыла окно» | «Анна открыла окно» | matched |
| e2 Anna closed the door | «Анна закрыла дверь» ("Anna closed the door") | «Анна открыла дверь» ("Anna opened the door") | «Анна открыла дверь» | matched |
| e3 Boris opened the door | «Борис открыл дверь» ("Boris opened the door") | «Анна открыла дверь» ("Anna opened the door") | «Анна открыла дверь» | matched |
| e4 Boris closed the window | «Борис закрыл окно» ("Boris closed the window") | «Анна закрыла окно» ("Anna closed the window") | «Анна закрыла окно» | matched |
| e5 Anna did not open the window | «Анна не открыла окно» ("Anna did not open the window") | «Анна не открыла дверь» ("Anna did not open the door") | «Анна не открыла дверь» | matched |
| e6 Anna did not close the door | «Анна не закрыла дверь» ("Anna did not close the door") | «Анна не открыла дверь» ("Anna did not open the door") | «Анна не открыла дверь» | matched |
| e7 Boris did not open the door | «Борис не открыл дверь» ("Boris did not open the door") | «Анна не открыла дверь» ("Anna did not open the door") | «Анна не открыла дверь» | matched |
| e8 Boris did not close the window | «Борис не закрыл окно» ("Boris did not close the window") | «Анна не закрыла окно» ("Anna did not close the window") | «Анна не закрыла окно» | matched |

## The controls

**The control of a constant answer.** The cold panel answers 0 of 8: without training
there was something to win, and the green numbers could not have appeared from the luck of a constant answer.

**The control of the measuring instrument, and it fired.** The third arm feeds in the "rejected" side with an explicit
phrase mark, which by the construction of the product gets into the "chosen" side, and that side the unit
does read. Its trained state differs from the states of arms A and B. So the measuring instrument sees
a real difference of the state when there is one, and the equality of the states in arms A and B is a property
of the product and not blindness of the experiment. Without this control the conclusion of the second axis would have been invalid.

**The negative control of the measuring instrument by a separate trial.** The same source of the
"rejected" side always gives the same lesson and the same state; a different source gives a different
content of the lesson. An empty actual answer receives an intelligible refusal: inventing it is forbidden.
A batch without a lesson for the executor also receives a refusal and not a zero indicator.

## The limit of the conclusion

The experiment proves: the choice of the source of the "rejected" side completely determines whether there is
a counterexample in the correcting lesson at all, and the prepared string of the corpus leaves the lesson without
a counterexample. The experiment does NOT prove an improvement of the translation: on the axis of the answer the factor is invisible, therefore
there is no gain of quality here and there cannot be any until the construction changes.

## The findings passed to the owner; the product code was not changed by the experiment

**The first, narrow one is a logical error in the list of signs.**
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, the method
`IsOmissionLikeRejectedType`, lines 466–482. The list contains `omission`, `missed`, `lost`,
`drop`, `marker` but does not contain `missing`, although the standard string of its own corpus is
`[WRONG: missing translation]`. Because of this the product does not recognize its own mark and builds
a degenerate lesson. The measured ground for a transfer is the numbers of this attempt.

**The second, structural one is a decision about the construction, not an edit.**
`27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.TrainOnExample`,
lines 570–631. It parses only the "chosen" side; the "rejected" side is not read
at all. This is checked by a reading of the code before the run and confirmed by the measurement: the states of the arms are equal
byte for byte. A unit that learns on preferences but never looks at the rejected
side cannot learn from preferences in principle. This is recorded as a finding; the decision
is brought up separately.

## How this is started

A direct start as a program is forbidden in this environment, therefore the experiment is executed by a test project.

```
dotnet build Tests\LlmFromScratch.Tests.csproj -c Debug
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --list-tests
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~P5801CorrectiveLessonCounterExampleArmsTests"
```

The build: 0 errors; the discovery: the experiment is visible; the run: 2 of 2 passed, the return code 0.