# The fifty-second experiment, second attempt: a tense mark from the rejected side sends the lesson to a wrong address, but this does not reach the answer

Domain: the subject topic of training is translation; the task is Russian→English, the pair family "verb tense".
Executor: the model of the current session (requested `opus` / `xhigh`; the exact name of the mode is not disclosed by the platform).
Checker: the check was not performed, this attempt had no independent reviewer. This is a self-check, and that is what it is called.

execution_status: COMPLETED. learning_validity: VALID_FOR_NAMED_UNIT: the trainable units
`SemanticTokenizerUnit` and `ExecutorUnit` of the translation area; the raw readings before and after are
`before.json` and `arms.json` of this folder. hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the metric
"correct tense of the training address"; on the axis of the ordinary consumer's answer there is no contrast, and this is named
separately, not recorded as a confirmation.

Sources: the card passport, the section "The current experiment P52-PRIMARY-01"; the raw readings are
`before.json`, `arms.json`, `after.json`, `metrics.json`, `raw/run-train.stdout.txt`; the receipt is
`status.json`. The first attempt (`../attempt-0001`) was not changed by a single byte.

## Why the product needs this, in plain words

A training pair has two sides: the right translation and the rejected one, that is, a demonstratively wrong one. In a pair about
tense the rejected side is wrong precisely in the tense, so it carries the mark of the OPPOSITE
tense. The lesson is stored in memory at an address, and the tense mark is appended to this address. The question
of the experiment: if the mark is taken from the rejected side, will the lesson end up at a wrong address, and will
an ordinary user notice it in the answer.

## What was changed

The single factor is the source of the rule mark for the lesson. The arm "before the correction" extracts the mark from
the text of the rejected side of the pair; the arm "after the correction" takes the independently confirmed annotation
of the right side. Everything else is the same: the same two pairs, the same material on both sides, the same topic, the
same direction, the same order of rows. Both arms call one and the same real product builder
of training batches `27.TranslationDomain/TranslationStructuredBatchBuilder.cs` and train the real
product units from `27.TranslationDomain/TranslationTrainedUnits.cs` with their own training
method `TrainOnExample`.

Exactly one part was copied into the experiment: the extraction of the rule mark from the text of the rejected side
(`src/RejectedAnnotationAddressArms.cs`). It was copied because it no longer exists in the product: a search over
`TranslationStructuredBatchBuilder.cs` gives zero such places, and lines 112–138 say directly that
only the confirmed side serves as the source of the mark. The correction is already in the product, and the arm
"before" can be obtained only by reproducing the deleted logic. The product code was not changed by the experiment.

## What it was checked on

Two training pairs verbatim from the passport and a panel of four rows: the same two rows and the same ones with
a final full stop.

Budget. Matched the passport: 12 of 12 lessons (two arms,
two pairs each, at three records) and 12 of 12 calls to the ordinary consumer (four cold,
four in the arm "before", four in the arm "after"). **The overrun is named separately and not silently included in the main result:**
the number of reverse reads of the parse made was
8 instead of the 4 planned by the passport (2 per
arm). The reason: the passport planned two demonstration reads per arm, only for the two training
rows, while this run reads the parse on each of the four rows of the panel, because the same parse
serves as input to the executor. This is one and the same call, counted on both axes, not twice as much
work; the overrun does not affect the numbers of the answers and of the address.

Training is confirmed by numbers of change in the trained state: the parser's memory grew from 0 to
2 cells, the executor's exact translation memory from 0 to
2 cells, in each arm separately.

## What came out

| Metric, unit and area | cold panel | arm "before" | arm "after" | Change and meaning |
|---|---:|---:|---:|---|
| Correct tense of the training address, rows of 4 | 2 | 1 | 3 | +2 in favour of the correction; the factor reaches the address |
| Correct answer of the ordinary consumer, rows of 4 | 0 | 4 | 4 | 0; the factor does not reach the answer at all |
| Parser memory cells | 0 | 2 | 2 | training took place in both arms |
| Cells of the executor's exact memory | 0 | 2 | 2 | training took place in both arms |
| Lessons fed | 0 | 6 | 6 | 12 in total, as in the passport |

The limit of a constant answer on the axis of the tense is 2 of 4: the untrained rule-based parsing names
the past tense in ALL four rows, and two of them are really past. That is, 2 of
4 here is not knowledge but the luck of a constant answer. Against this background the arm "before" gives
1 of 4, BELOW the limit of a constant answer, that is, the wrong mark
made the address worse than if there had been no mark at all. The arm "after" gives
3 of 4, ABOVE the limit, and this is a real gain and not a coincidence.

| Panel row | Reference tense | Address tense "before" | Address tense "after" | Answer "before" | Answer "after" |
|---|---|---|---|---|---|
| «Он проверил файл» (He checked the file) | past | present (wrong) | past (right) | He checked the file | He checked the file |
| «Он проверяет файл» (He checks the file) | present | past (wrong) | present (right) | He checks the file | He checks the file |
| «Он проверил файл.» (He checked the file.) | past | past (right) | past (right) | He checked the file | He checked the file |
| «Он проверяет файл.» (He checks the file.) | present | past (wrong) | past (wrong) | He checks the file | He checks the file |

The lesson key of the past-tense training row is visible in full. In the arm "before" it came out as
`SVO|DATA_ENTITY|RU:SUBJECT:MASC|RU:TENSE:PRESENT|RULE:TENSE=PRESENT`, in the arm "after" as `SVO|DATA_ENTITY|RU:SUBJECT:MASC|RU:TENSE:PAST|RU:VERB_GENDER:MASC|RU:AGREEMENT:SUBJECT_MASC_PAST_MASC|RULE:TENSE=PAST`.

## The gains and the deteriorations

Gain on the named metric: correct tense of the training address 1 of 4 →
3 of 4. This is a success on this axis and on the subject topic "translation, verb tense".

The finding is broader than the card's design, and it is a deterioration. The wrong mark does not simply swap the tense.
Making the set of marks consistent removes those features that make sense only with the past tense,
so in the arm "before" TWO correct grammatical facts disappeared from the address of the past-tense row: the gender of the verb
and the agreement of the subject with the verb. They are visible in the cold panel and in the arm "after" and not in the arm
"before". The damage from the other side's mark is broader than a swap of the tense: together with it, the correct
grammar is washed out of the address.

The deteriorations are not hidden. The row «Он проверяет файл.» (He checks the file.) is wrong in tense in BOTH arms. The cause is not in
the factor of the experiment: the untrained rule-based parse calls the present tense «проверяет» (checks) past, and the variant
with the full stop did not get into the trained memory, so it is precisely the rule-based parse that is read. This is a separate
product defect of the parse, which this experiment does not correct.

A zero change is called zero: the ordinary consumer's answer is 4 of 4 in both
arms, change 0.

## The limit of the conclusion and the candidate of a change

What the measurement proves. The source of the rule mark reaches the address of the training cell and changes it:
the annotation of the rejected side sets a WRONG address, the confirmed annotation of the right side
the right one. The card's hypothesis is confirmed on this axis, and confirmed above the limit of a constant answer.

What the measurement does NOT prove, and this is the main honest limitation. It does not prove an improvement
of the translation. The verdict of the first attempt "no contrast on the answers" is reproduced fully, and now it has
a measured cause: on EVERY row of both trained panels the answer comes from the exact translation
memory (adapter `executor-ru_en-exact-source`), and that memory is addressed by the pair "source text and topic", in
which there is no rule mark at all. The tense mark affects the answer only in the branch of dictionary
correspondences, which the execution does not reach, because the exact memory answers earlier. Therefore the answer
axis is blind to the factor not by chance but by the design of the reading order.

The measurement did not degenerate. The factor is applied asymmetrically, the signatures of the arms differ, and the easy side had something
to gain: the cold panel answers 0 of 4, training raises the answers to
4 of 4. Both arms gain equally precisely because the winning path
does not read the factor.

The measurer is checked separately. The negative control within the experiment shows: the same source
of the mark always gives the same address, a different source a different one; a pair without a confirmed mark
leaves the address without a tense and does not invent a tense; a rule mark with an empty body gets a clear
refusal and is not written as an empty fact into the trained state.

A change candidate for the owner's decision: the product code is not changed automatically. The exact place:
`27.TranslationDomain/TranslationTrainedUnits.cs`, method `ExecutorUnit.Execute`, the first reading branch
through the exact translation memory (`_exactTopicSourceMap`). Now the address of this memory is made of the words
of the source and the topic. The proposed edit for discussion: add to the address of the exact memory the consistent set
of training marks of the same lesson, with the same shared key calculator
`TranslationSemanticTokenizer.ComposeSignatures` that already assembles the full, the prefix and
the structural keys. Then a wrong tense mark will stop being invisible to the answer: a lesson with
a wrong tense will not be found by a query with the right one, and the labelling defect will become visible on the answer axis,
not only on the address axis.

The entry of the candidate into the shared registry `required-changes.md` was deliberately NOT made by this attempt: the work order
of the executor limited the write scope to the experiment folder and its tests. The entry is left to the owner-architect.

## How this is started

A direct launch as a program is forbidden in this environment, so the experiment is executed by the test project, like
the earlier experiments: the second, fifth, tenth, eleventh, hundred-and-fifteenth and hundred-and-seventeenth.

```
dotnet build Tests\LlmFromScratch.Tests.csproj -c Debug
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --list-tests
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~P5201RejectedAnnotationAddressArmsTests"
```

The build: 0 errors; the discovery: the experiment is visible; the run: 2 of 2 passed, the return code 0.