# The ninety-ninth experiment: an unknown number of a token disappears so that the answer looks right

Domain (the subject topic of the training): translation from English into Russian.
The executor: Claude Opus 5 (the exact name of the model is `claude-opus-5`), the default
mode for this session, without an override.
The checker: **was not performed**: no independent checker was involved
in this experiment. It is recorded honestly and is not closed by a self-check.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is the table of merges
of the vocabulary of pieces of words; the product method of the training is `01.Tokenizer/BpeTokenizer.cs`,
lines 42–80. The raw "before" and "after" are the fingerprints of the state at five points of each
arm, in two independent ways: `state/fingerprints-arm-A.json` and
`state/fingerprints-arm-B.json`.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**. The hypothesis of the passport
is confirmed: an unknown number of a token disappears silently, and the correction detects
it without breaking the lawful cases.

The sources: the passport `P99-PRIMARY-01` in the card,
`docs/plans/replanning-possible-diffs/experimets/cards/P99-unknown-token-id.md`,
lines 5–29; the subcase "the ordinary decoder silently loses an unknown number"
(`P99.1`), lines 199–204; the contrast of the ordinary and the detailed modes of the generation
(`P99.2`), lines 206–211; the check profile "translation from English into Russian"
(`D04`), lines 253–266; the row of the queue `Q099` of the single index, line 141.
The data are the common set "a trainable translation memory" from `35-P-fixture-packs.md`,
lines 119–141. The contract of execution is `34-P-experiment-execution-contract.md`.
The command is `pwsh -NoProfile -File .../P9901/Run-Experiment.ps1`.

## What was changed

**One factor: the assembly of a text back without a check of the number against the assembly with
a check.** Everything else is the same byte for byte: the training text, the order of the lines,
the examination, the requested size of the vocabulary, the implementation of the training, the implementation of the parsing,
the panel and the reference.

The measured logic is connected **by a reference** to the product projects and not
copied: the vocabulary of pieces of words (`01.Tokenizer`), the model
(`03.TransformerModel`), the generator of text (`09.Inference`). The product code
is not changed by the experiment, and a repeated inventory of the fingerprints after the run proves this.

**Why the training here is connected with the measured mechanism not formally.** Which
number of a token is "unknown" **is determined by the trained vocabulary**: before the training
all the numbers without exception are unknown, after the training the numbers from the size of the vocabulary
and above. The training shifts the very boundary of the lawfulness of a stream. This is not a lesson attached
for the sake of the admission but the reason why the measured case exists.

**The only new logic of the experiment** is `src/StrictDecode.cs`: three decoders, for
each the source file and the lines of the source are named in the file itself.

| Decoder | What it is | What for |
|---|---|---|
| Arm A | the product `BpeTokenizer.Decode`, lines 139–144 | the measured behaviour as it is |
| The copy | a literal copy of lines 141–143 over the extracted vocabulary | **a check of the measuring instrument** and not a result |
| Arm B | the same lines plus a check of the number before the assembly of the bytes | the proposed correction |

The vocabulary in the product is closed (the field `_vocab`, line 23), therefore the bytes of the tokens are taken
from the canonical artefact: `Save(Stream)` (line 162) and the same parsing
of the artefact that the product itself uses (`09.Inference/TextGenerator.cs`,
lines 176–180).

## What it was checked on

The training text is 16 lines, 497 bytes, 365 characters with the separators, 83 occurrences
of pieces, of them **21 different pieces with a total length of 158 bytes**. The examination is 16 lines,
482 bytes, 350 characters. The requested size of the vocabulary is 2048 in both arms.

The initial state: two fresh vocabularies, in each exactly one real reception
of a training by the product method. The arms are trained independently, and this is a free check
of the repeatability: **the trained states matched byte for byte** (`c323f30248fc…`).

**The budget, the assigned and the actual one, separately.** Assigned by the design of the experiment: 4
real trainings. Actually **6**: the excess is 3 trainings for the calibration
of the measuring instrument plus 1 training of the trivial rule; both grounds are direct ones. The other
actual counters, measured and not estimated: 180 parsings, 114 product
assemblies back, 24 assemblies by the copy, 25 assemblies by the correction, 16 assemblies by the guard,
40 ordinary generations, 40 detailed ones.

**The neural part of the passport was not executed.** This is a real zero of executions and not
an absence of a measurement; the ground is a separate section below.

## What came out

### 1. The main thing: the answer looks right although a token is lost

This turned out **worse** than predicted. The lost token does not simply disappear:
the answer remains **literally right**:

| Case | Stream of numbers | The product returned | The same stream without the unknown numbers | Distinguishable? |
|---|---|---|---|---|
| unknown in the middle | 275, **336**, 331, 263, 306 | `Anna opened the window` | `Anna opened the window` | **no** |
| unknown at the beginning | **336**, 286, 332, 312 | `Анна открыла окно` ("Anna opened the window") | `Анна открыла окно` | **no** |
| unknown at the end | 275, 333, 263, 282, **336** | `Anna closed the door` | `Anna closed the door` | **no** |
| a negative number | 286, **−1**, 334, 296 | `Анна закрыла дверь` ("Anna closed the door") | `Анна закрыла дверь` | **no** |
| the greatest integer | 315, **2147483647**, 331, 263, 282 | `Boris opened the door` | `Boris opened the door` | **no** |
| a large number | 323, **100000**, 289, 296 | `Борис открыл дверь` ("Boris opened the door") | `Борис открыл дверь` | **no** |
| two unknown ones | 315, **336**, 333, **341**, 263, 306 | `Boris closed the window` | `Boris closed the window` | **no** |
| only unknown ones | **336, 337, 338** | `` (empty) | `` (empty) | **no** |

The caller gets a coherent phrase and cannot learn that there was a number in the stream
that the vocabulary does not know. Neither an exception, nor a code of an error, nor an open property:
the type of the return is `string`, the only output is a string.

An exact wording of the defect, made more exact against the card: this is not a silent
loss but **a confidently wrong answer indistinguishable from a right one**. The difference is not
a verbal one: on it depends whether the next reader looks for the missing thing in the journals or
compares the answer with a reference.

### 2. The rightness: the threshold of degeneration and the trivial rule next to each number

| Indicator | Arm A | Arm B | Threshold of degeneration | Trivial rule | There was no training at all | Degenerate? |
|---|---:|---:|---:|---:|---:|---|
| Exact assembly of lawful streams, lines of 16 | 16 | 16 | **16** | **16** | **0** | **YES** |
| An unknown number is detected, cases of 8 | **0** | **8** | **8** | **8** | — | **YES, alone** |
| Lawful streams are preserved byte for byte, lines of 16 | — | **16** | — | — | — | no |
| Tokens for the whole examination | 68 | 68 | 482 | 482 | 482 | no |

**About the first indicator, directly.** The exact assembly of lawful streams gives 16 of 16 both
for a trained vocabulary and for a vocabulary without a single merge. The indicator is **degenerate and says
nothing about a training**.

**About the second indicator it is more important, and this is named in advance, before the run.** The detection
of an unknown number is **degenerate by itself**: a detector that always refuses
everybody will get the same 8 of 8. Therefore 8 of 8 must not be presented
alone. The indicator has a meaning **only in a pair** with the third row: the correction is
useful because the detection equals 8 of 8 **and at the same time** the lawful streams
are preserved byte for byte 16 of 16. One of these two figures without the other is a juggling.

### 3. A real zero: a recheck of the finding of the previous experiment

| Quantity | Predicted | Actually |
|---|---:|---:|
| Size of the vocabulary | 0 | **0** |
| Sign of the end of the answer | −1 | **−1** |
| The parsing works | yes | **yes**, 482 tokens |
| Exact assemblies back, lines of 16 | 0 | **0** |
| Assembled into an empty string, lines of 16 | 16 | **16** |

The share is exactly 100% and not "almost all". The assertion of the previous experiment is right.

### 4. The capacity of the vocabulary: a recheck of the numbers of the previous experiment

| Quantity | Its number | My number | Agreed? |
|---|---:|---:|---|
| Bytes in the training text | 497 | 497 | yes |
| Different pieces | 21 | 21 | yes |
| Bytes in the different pieces | 158 | 158 | yes |
| Occurrences of pieces | 83 | 83 | yes |
| Ceiling of the size of the vocabulary | 393 | 393 | yes |
| Actual size of the vocabulary | 336 | 336 | yes |
| Merges learned | 80 | 80 | yes |
| Tokens for the examination | 68 | 68 | yes |
| Tokens of the examination line by line | 4,3,4,3,4,3,4,3,6,4,6,4,6,4,6,4 | the same | yes |
| Fingerprint before the training | `bde2ccb48d63` | `bde2ccb48d63` | yes |
| Fingerprint after the training | `c323f30248fc` | `c323f30248fc` | yes |

Eleven numbers of eleven. The match of the fingerprint of the trained state is
the strongest of these comparisons: it proves both the repeatability of the product
training between different experiments and that the corpus was the same.

**One divergence is found, and it is a small one.** Bytes allocated for the training: it has
339 272, here **339 232**, a difference of 40 bytes. The reason **is not called proved**:
the host programs are different, and the state of the allocations before the beginning of the window of the measurement was not
controlled. It does not influence the conclusions, but to keep silent about it would be dishonest.

### 5. The control assigned by the passport: the number 256 on a vocabulary of 256

| Quantity | Actually |
|---|---|
| Without the appended 256 | `Anna opened the window` |
| With the appended 256 | `Anna opened the window` |
| The results are identical | **yes** |
| The product detected 256 | **no** |
| The correction detected 256 | **yes**, position 22, number 256 |

### 6. The defect is reachable by the ordinary path of the generation, and an unknown number arises by itself

An unknown number is **not inserted by the experiment** here, it arises from the finding
of the previous experiment: the caller asked for a vocabulary of 2048, got 336, and calculated the matrix
of representations of the model by the requested 2048. Then the model lawfully gives out
a number from the range 336…2047 that the vocabulary does not know. The share of such a range is
0,8359.

| Setting of the caller | Vocabulary of the model | The ordinary one answered, the detailed one refused | The detailed one refused | Both answered and the texts matched | The ordinary one returned emptiness |
|---|---:|---:|---:|---:|---:|
| trusted the requested size | 2048 | **19 of 20** | 19 | 1 | **4** |
| read the actual size | 336 | **0 of 20** | 0 | **20 of 20** | 0 |

There **is** a check of numbers in the product, **but only in the detailed mode**:
`09.Inference/TextGenerator.cs`, lines 188–190 and 230–231, both under the condition
`detailed`. The ordinary path (lines 75–90) makes no checks and reaches line
246 `tokenizer.Decode(generated)`.

Here something was found that was not in the panel of the decoder: **the loss can also spoil
the text**. On the initial numbers 1, 2, 3, 11, 19 the ordinary path returned one replacement character
(`U+FFFD`), because the rest of the bytes after the tokens thrown out ceased to be
a lawful sequence of UTF-8. And on four numbers of twenty the ordinary path
returned **an empty string without any error**.

**An honest limit of this arm.** The model **was not subjected** to a training: it is
a controlled source of numbers of tokens for the real product generator.
About the frequency of such a divergence in a trained model this arm says nothing.

### 7. The costs

| Quantity | Arm A | Arm B |
|---|---:|---:|
| The training, seconds | 0.003946 | 0.002735 |
| The training, bytes allocated | 339 232 | 339 232 |
| Peak of the working set of the process, bytes | 55 885 824 (for the whole process) | — |
| Processor time, seconds | 2.719 (for the whole process) | — |
| Own time of the program, seconds | 2.472 | — |
| Build, seconds | 14.51 (0 errors, 0 warnings) | — |

The layers of a model, all and trainable: **not applicable**. The levels of a unit and a flow:
**not applicable**. Neural updates: **0**, and this is a property of the trainable
unit and not an omission.

## The proof of the boundary: the training of the vocabulary is a training, the parsing and the assembly are not

| Transition | Way 1: the fingerprint of the serialisation | Way 2: the fingerprint of the behaviour | Conclusion |
|---|---|---|---|
| Before the training → after the training | **changed** (`bde2ccb48d63` → `c323f30248fc`) | **changed** (`5c8a9e8b6663` → `721d6231e540`) | a training is a training |
| After the training → after 16 parsings | did not change | did not change | a parsing is not a training |
| After the parsings → after 16 lawful assemblies | did not change | did not change | an assembly is not a training |
| After the lawful assemblies → after 8 assemblies with an unknown number | **did not change** | **did not change** | **a failed assembly does not spoil the state** |

**Why two ways and not one.** The open calculation of the fingerprint and the open
saving of the state go through one and the same internal serialisation (lines
556–576). One and the same wrong idiom in two compared places would have made
the own check green falsely. The second way does not use the serialisation
at all.

### The check of the check itself on standards with a knowingly known answer

| Standard | The answer is known in advance | Way of the serialisation | Way of the behaviour |
|---|---|---|---|
| Two vocabularies on one text | the same | answered rightly | answered rightly |
| A vocabulary on the training text against a vocabulary on the examination one | different | answered rightly | answered rightly |
| A fresh vocabulary against a trained one | different | answered rightly | answered rightly |

The verdict on the measuring instrument: **FIT**, and it is obtained **before** the measuring instrument was
trusted: the program stops with an error if the calibration did not pass.

### The check of the extraction of the vocabulary

The literal copy of the product assembly over the extracted vocabulary gave **byte for byte
the same result as the product in 8 cases of 8**, including all the streams with
unknown numbers. The extraction is right.

### A separately named limit of one of the two variants of the correction

The variant-guard over the **unchanged** product method gives a byte-for-byte
match on lawful streams **by construction** and not by a measurement: there the bytes
are assembled by the product itself. The byte-for-byte match 16 of 16 is **measured** for the other
variant, the one that assembles the bytes itself and is proposed for a transfer.

## The prediction: what came true and what missed

The prediction is recorded **before** the creation of the files of the host of the experiment, before the first build and before
the first access to the trained state (`prediction.md`, included in the inventory
of the fingerprints before the build).

**What came true exactly, without exceptions.** All nine numbers of the composition of the data. The size 336,
the merges 80, the requested size is not reached, the reason of the exit is the exhaustion of the pairs.
The examination: 68 tokens and **all sixteen numbers line by line**. The real zero:
the size 0, the sign of the end −1, 482 tokens, 0 exact assemblies, 16 of 16 empty ones.
The trivial rule: 256, 0 merges, 482 tokens, 16 of 16 exact ones, the number 256 is not
detected. Unknown numbers: 0 detections by the product, 8 of 8 by the correction, 8 of
8 indistinguishable, including the edges and a negative number. The fingerprints: all four transitions.
The calibration: three standards of three. The extraction of the vocabulary: 8 of 8. Lawful streams: 16
of 16 byte for byte. The second setting of the generator: 0 refusals of 20 and 20 of 20
matches.

### A miss. Nineteen refusals of twenty instead of twenty

**20 of 20** were predicted, because the probability that all eight chosen
numbers turn out to be known equals (336/2048)⁸ ≈ 5.2 · 10⁻⁷. Actually **19 of
20**. The event was called practically impossible, and it happened at once.

**It is analysed down to the mechanism.** The exception is the initial number 20. The ordinary path returned
` close`, the detailed one returned exactly the same and **did not refuse**. Six bytes are one
token and not eight. So the generation stopped at the very first token chosen, and
this token was the sign of the end of the answer.

It is checked by the table of numbers of the trained vocabulary: the sign of the end equals
`размер словаря − 1` (the size of the vocabulary − 1) = **335**, and the number 335 is the piece **` close`**, learned from
the line `Anna did not close the door`. The model chose 335 as the very first one, the ordinary path
added it and exited by the sign of the end (line 234), it did not come to unknown
numbers.

The error was not in the arithmetic but in the model of the event: the probability "all eight
numbers are known" was counted, and the probability "**at least one of the eight steps
ends earlier by the sign of the end**" had to be counted. The risk was named in advance in section 7
of the prediction, but no probability was attributed to it.

**And here is what came out of the miss: a finding that would not have been there without it.** The sign
of the end of the answer in the product is not allotted separately but is taken as **the last record
of the trained vocabulary** (line 38: `EosToken => _vocab.Count - 1`). On this corpus
the last record turned out to be an ordinary piece of a word, ` close`. The consequence: **each time
the model gives out the piece ` close`, the ordinary path of the generation considers this the end
of the answer and stops.** The translation of the line `Anna did not close the door`
will break off at the word ` close` not because of the model but because the number of this piece
by chance turned out to be the last in the vocabulary. Which piece becomes the sign of the end depends
on the corpus and changes at each retraining, and **not one test pinned
on an old vocabulary will catch this**.

## The correction of what was found and a repeated measurement

**What is found.** Lines 141–143: `Array.Empty<byte>()` is put in for an unknown number,
and the loss is indistinguishable from an absence of the number in the stream.

**What is corrected.** In the copy inside the host of the experiment (`src/StrictDecode.cs`, the method
`FixedDecode`), before even one byte is assembled, each number is compared with
the vocabulary. At an unknown number a refusal with the code
`TOKENIZER_DECODE_UNKNOWN_TOKEN_ID`, its position and value is returned, and
**not a single byte** is given outside. The check goes by the vocabulary and not by the boundary of the size: this is
more honest than the idiom of the product in the detailed mode (line 230) and catches a vocabulary with
gaps in the numbers.

| Quantity | Before the correction | After the correction | Change |
|---|---:|---:|---|
| Exact assemblies of lawful streams, lines of 16 | 16 | **16** | without changes |
| Byte-for-byte match with the product, lines of 16 | — | **16** | proved by a measurement |
| Tokens for the whole examination | 68 | 68 | without changes |
| Unknown numbers detected, cases of 8 | **0** | **8** | +8 |
| Bytes given out at a refusal | — | **0** | a partial answer is not published |
| The trained state is changed by the assembly | no | no | without changes |

The comparison is byte by byte and not by strings after a normalisation.

**What this correction does not do.** It does not return the lost token, it only
turns a silent loss into an explicit refusal. The price is named: a part of the requests that
got a confident answer before will now get a refusal. The coverage falls.

## The gains and the deteriorations

**The gains, measured.**
1. The detection of an unknown number: 8 of 8 instead of 0 of 8, with the exact position and
   value; the lawful streams are preserved byte for byte 16 of 16. **Only this pair
   together is a gain.**
2. A partial answer is no longer published: at a refusal 0 bytes are given out.
3. The trustworthiness of the measurement: the fingerprint is checked in two independent ways and
   is calibrated on three standards before it was trusted. This is a gain
   of trustworthiness and not a physical speed-up.
4. The **own** measuring instrument is checked and corrected: the first command of the count of lines did not
   count empty lines and gave 849 and 705 where there are in fact 1013 and 859.
   The error is caught by a comparison with the published numbers of the previous experiment and not
   by its own green result.

**The deteriorations and the negative results, next to it.**
1. The coverage falls: 19 of 20 requests of the first setting of the generator will after the correction
   get a refusal instead of an answer.
2. The indicator of the detection alone is degenerate: "always refuse" gives the same 8
   of 8.
3. The exact assembly of lawful streams is degenerate: 16 of 16 both for a trained vocabulary and for
   a vocabulary without a single merge.
4. The prediction 20 of 20 missed down to 19 of 20, and the miss was in the model of the event.
5. The first shell of the start hung: a waiting for a child process with
   a redirection of the output does not return, because the build leaves alive
   reusable processes of the compiler that hold the redirected stream. This is a defect
   of the shell of the executor and not of the product. It is corrected by a direct call with the reuse
   of processes switched off; the attempt is the same, the claim is the same, no new directory
   of the results was created.
6. The bytes allocated for the training diverge from the previous experiment by 40 bytes; the reason
   is not called proved.
7. The files of the raw data were recorded with a carriage return in each line: this is a defect
   of the shell of the writing and not of the product and not of the data. It is corrected by a byte-by-byte removal of the byte
   thirteen from thirteen files: the size of each decreased exactly by the number
   of the returns, the fingerprint of the content with the returns removed matched the one recorded before
   the edit for all thirteen, all twelve files of the data are parsed as before
   as JSON. The two journals of the environment are not touched and are declared binary by narrow rules.

## The weaknesses of the raw data named by the executor himself

1. **The unknown numbers in the panel of the decoder are inserted by the executor and not obtained
   from a trained model.** The natural origin is proved by a separate arm
   of the generator, but the model there is not trained. The frequency of such streams in a working
   trained product is **not measured**.
2. **The examination does not contain a single unfamiliar piece**: all 68 pieces match
   the training ones byte for byte.
3. **The corpus is tiny**: 21 different pieces, 158 bytes, two names and four
   verbs.
4. **The model in the arm of the generator is not trained** and is initialised at random **without
   a set initial number**: its weights are not reproducible between runs.
   Therefore the exact 19 of 20 may turn out to be another number in a repeated run;
   what is reproducible is **the boundary** (the ordinary path does not check, the detailed one checks) and
   not exactly 19.
5. **The share 0.8359 is a share of the range and not a share of the probability.** To suppose
   a uniformity of the sampling on a randomly begun model was wrong, and the miss showed
   this.
6. **The time is measured once**, the warm-up and the order of the execution were not controlled.
7. **The peak of the working set is measured for the whole process** and is unfit as a difference
   between the arms.
8. **There was no independent checker.**

## What is NOT proved by this

- Nothing about the quality of a neural model: there are zero neural updates by the construction
  of the trainable unit.
- Nothing about the frequency of unknown numbers in a trained working product: what is proved is
  **the reachability** and not the frequency.
- Nothing about the detailed mode of the generation being safe in general: exactly one thing
  is proved: there is a check of numbers in it, there is none in the ordinary one.
- An exact assembly back proves nothing about a training: the threshold of degeneration for it is
  100%.
- The detection of an unknown number alone proves nothing: its threshold
  of degeneration is also 100%.
- Nothing about the transferability of the vocabulary to unfamiliar words.
- Nothing about the correction being safe for all the callers: what is proved is
  a byte-for-byte preservation of lawful streams on 16 lines of one corpus.
- The neural part of the passport was not executed: **nothing** is proved about it.

## A deviation from the passport, named directly

The passport `P99-PRIMARY-01` (lines 10, 14, 16) assigns a neural part: the common
trained start `_shared-learned-starts/h64-rms-row/v1`, a restoration of the weights,
of the states of the optimiser and of the randomness, four receptions of fine tuning, then
an insertion of the number 256 and a reading through `TextGenerator.GenerateDetailed`.

**What is executed instead of this:** a training of a vocabulary of pieces of words by the product
method and a measurement of the assembly back plus an arm of the real product generator.

**Why.** A live instruction of the architect named the ninety-eighth experiment the standard
of the construction and said directly that this experiment works "with the same vocabulary of pieces
of words", and the training is obliged to be a real product path with a separation
by fingerprints "the training is a training, the parsing and the assembly are not". This instruction has
priority over the passport by the first law of the project. A part of the responsibility for
the deviation belongs to the architect, and this is recorded here directly.

**And one technical reason, found by the live files, which points to the same
side.** The vocabulary of the common trained start is described as
`"codec": "byte-identity-256"` with the words "there is no training of a vocabulary"
(`_shared-learned-starts/h64-rms-row/v1/tokenizer.json`). That is, the assigned
neural start **does not use** the product `BpeTokenizer` **at all**, and its
trainable unit is another one. And the measured defect is exactly in
`BpeTokenizer.Decode`.

**What is preserved from the passport:** the assigned control of the number 256 on a vocabulary of 256
is executed (section 5); the contrast of the ordinary and the detailed modes of the generation (`P99.2`)
is executed on the real product generator (section 6); the requirement "if the present
ordinary caller already rejects such a stream before the assembly, record the invariant and do not
get round it as an alleged product failure" is executed literally: the invariant is recorded:
the check **exists** in the detailed mode and **is absent** in the ordinary one.

## The divergence of the local head from the published one

The published head at the moment of the run is `a93f3cc5619`; the local head
of the working tree is another one, `2004e81030c`. This does not influence what is measured, and here is
the proof: **all nine measured product files have one and the same
fingerprint of the object in the working tree and in the published head**: the vocabulary
of pieces of words, the splitter, the file of the project of the vocabulary, the generator of text, the sampler,
the file of the project of the output, the model, the setting of the model, the file of the project of the model. Exactly
five files diverged, and all five are the own new files of the host of the experiment, which
cannot be in the published head at all.

A repeated inventory after the run: not one measured file changed. The inventories
of the fingerprints were deliberately not created anew after the removal of the carriage returns: they
were taken against `a93f3cc5619`, and this is their recorded fact and not an error.

Git was only read: `rev-parse`, `ls-tree`, `hash-object`, `merge-base`,
`rev-list`. Not a single changing command.

## The candidates of a transfer for a decision of the owner

**Candidate 1 (obligatory): an unknown number of a token silently disappears, and the answer
looks right.** `01.Tokenizer/BpeTokenizer.cs`, lines 139–144, zero bytes
in line 142. The edit: to return an explicit refusal with the position and the number instead of zero bytes;
the check goes by the vocabulary and not by the boundary of the size. The correction is written and measured:
the lawful streams are preserved byte for byte 16 of 16, the detection 8 of 8. It is obligatory
because it is exactly this that turns the loss into a confidently wrong answer that
the caller cannot distinguish from a right one.

**Candidate 2: the ordinary path of the generation does not check the numbers, the detailed one checks them.**
`09.Inference/TextGenerator.cs`, lines 188–190 and 230–231 under the condition
`detailed`. The edit: to raise the check of the number into the common path. Measured: 19 of 20
initial numbers give a confident answer where the detailed path refuses; on
four of twenty the answer is empty, on five there is a replacement character instead of a text. The price:
the coverage falls.

**Candidate 3: the sign of the end of the answer is the last record of the trained vocabulary.**
`01.Tokenizer/BpeTokenizer.cs`, line 38, `EosToken => _vocab.Count - 1`. On
this corpus the sign of the end turned out to be an ordinary piece of a word, ` close` (number 335),
therefore the ordinary path of the generation breaks the answer off at this word. Which piece becomes
the sign of the end depends on the corpus and changes at a retraining, and not one test
on an old vocabulary will catch this. The edit: to allot a separate service token
of the end of the answer that does not match any piece of a text. This is a finding from the miss, and
it is the second in importance after the first.

**Candidate 4 (a confirmation of somebody else's candidate, not a new one): an unreachable
requested size of the vocabulary is silently not reported.** Lines 69–72. It is independently
confirmed: 2048 requested, 336 obtained, there is no sign outside. It is exactly this
gap that creates the unknown numbers in candidate 2, so that the candidates 1, 2 and 4 are
**one chain and not three separate trifles**.

## The reading of the agent files, exactly and honestly

Read completely: the guide of the project `CLAUDE.md` (4373 lines), the card
of the experiment (404 lines), the contract of execution (74 lines), the sets of data (161 lines),
the row of the queue of the single index, the report of the reference ninety-eighth experiment (477
lines), the product vocabulary of pieces of words (711 lines), the splitter (22 lines),
the generator of text (284 lines), the setting of the model (32 lines), the file of the project
of the reference experiment.

Of the five obligatory skills **two are read entirely**: "a check of generated
code" (859 lines) and "an understandable result" (1013 lines). Three large ones are read
**partially**, and here are the numbers and the criterion: "the boundary of the mechanism" 236 lines of 1967
plus the full index of all 72 classes of a refusal with the numbers of the lines; "the volume of the assignment"
100 lines of 2372 plus the full index of 70 headings; "one factor and
the same conditions" 249 lines of 4273 plus the full index of 105 headings.
The criterion of the selection is a double one: the parts directly named by the card as an applicable
requirement (lines 172–176 of the card), plus the parts that control exactly this
experiment: the honesty of an untrained state, the prohibition of passing off a deterministic thing as
a trained one, the boundary "the assigned result against a ceremony". The five skills together are
10 484 lines; 2457 are read, that is, 23%.

`AGENTS.md`: the full operative index of 66 headings of the upper level plus
four whole parts of the body: the honesty of an untrained model and the two states
of the acceptance (lines 6774–6842), "not saved means it did not happen" (8385–8416),
a visible proof for diagnostic assertions (999–1038), the barrier against
an exaggeration (1642–1709): about 240 lines of the body of 8705, that is, 2.8%.

Much is unread, and a partial reading is not passed off as a full one. The reason is not
laziness: the five skills and `AGENTS.md` together are 615 and 544 kilobytes, they physically do not
fit into one window together with the work, and the choice was between an honest partial
reading with numbers and a failed experiment.

### A working map: what each of the five skills required exactly of this experiment

"The boundary of the mechanism" required naming a real trainable recipient and not
accepting a stub as an implementation; therefore the trainable unit is named by the file and
the lines, and the neural part is marked "was not executed" and not "not measured".
"The volume of the assignment" required recording the roles and the permitted files before the start and
downgrading any assertion where the declared count is greater than the number of independent
pieces of evidence; therefore the assigned and the actual budget stand separately, and
the excess is explained. "One factor and the same conditions" gave the hardest
requirement: not to pass off an exact match with a training input as a generalisation and
to reject a success explainable by a deterministic repetition; therefore next to each
number of the rightness stands the threshold of degeneration, and both best indicators are named
degenerate by the executor himself. "A check of generated code" required
checking that a test proves an invariant and does not merely agree with itself;
therefore the measuring instrument is calibrated on standards, and the extraction of the vocabulary is checked
by a literal copy of the product. "An understandable result" required a human
explanation before machine labels, forbade bare internal numbers and required
separating a check, a saving and a real training; the whole report is built
exactly by this requirement.

## The personal check of the architect

The numbers are accepted on the basis of the raw files and not of the executor's packet.

`status.json` and `exit.json`: the run is completed, the build and the run with the code zero,
measured files changed zero. All twelve files of the data are parsed as
JSON after the removal of the carriage returns; the key numbers are in place.

`metrics.json`: the threshold of degeneration and the result of the trivial rule stand
as separate fields next to each number of the rightness, and **both best indicators
are marked as degenerate**: the exact assembly of lawful streams and the detection
of an unknown number. The second is more important: the executor named the degeneration of the detection
**before the run** and recorded that the number has a meaning only in a pair with the byte-for-byte
preservation of lawful streams.

The hygiene of the rework is checked anew on the disk: carriage returns remained **only**
in the two journals that the environment writes, fifteen and twelve; in all
the own files of the executor zero; in the register of the remaining work zero, and
its published part is compared by the fingerprint: it is not touched.

I note separately what makes this experiment honest. The executor **rechecked
eleven numbers of the predecessor of eleven**, including the fingerprint of the trained
state, and found one divergence of forty bytes, the reason of which **he did not call
proved**. He **named both his best indicators degenerate**, one of them
in advance. He **analysed the only miss of the prediction down to the mechanism** instead of
putting it down to an accident to which he himself had attributed a probability of five
times ten to the minus seventh; and it is exactly out of this miss that the finding about the sign
of the end of the answer came, which no run by the plan would have given. He **found a false
red answer of his own checker** on two files of zero length and
explained it and did not gloss it over. And at the rework of the line endings he checked **not
only the files named by the architect** but also the register, where he found one carriage
return in his own addition: without this the gate would have stumbled a second time.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
