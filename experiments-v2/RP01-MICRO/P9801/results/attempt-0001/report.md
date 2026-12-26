# The ninety-eighth experiment: the capacity of the vocabulary of pieces of words is limited here by the corpus and not by the request

Domain (the subject topic of the training): translation from English into Russian.
The executor: Claude Opus 5 (the exact name of the model is `claude-opus-5`), the default
mode for this session, without an override.
The checker: **was not performed**: no independent checker was involved
in this experiment. This is recorded honestly and is not closed by a self-check.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is the table of merges
of the vocabulary of pieces of words, the product method of the training in the file
`01.Tokenizer/BpeTokenizer.cs`, lines 42–80. The raw "before" and "after" are the fingerprints
of the state at four points of each arm, in two independent ways:
`state/fingerprints-arm-A.json` and `state/fingerprints-arm-B.json`.
hypothesis_status: **NOT_SUPPORTED_IN_VALID_COMPARISON**. The comparison is valid,
the training is a real one, but the assigned factor distinguishes nothing on this material.

The sources: the passport `P98-PRIMARY-01` in the card,
`docs/plans/replanning-possible-diffs/experimets/cards/P98-tokenizer-capacity.md`,
lines 4–27; the subcase "a diagnostic of the multilingual fertility of tokens" (`P98.1`),
lines 198–200; the check profile "translation from English into Russian" (`D04`),
lines 249–261; the row of the queue `Q098` of the single index, line 140. The data are
the common set "a trainable translation memory" from `35-P-fixture-packs.md`, lines
119–141. The command is `pwsh -NoProfile -File .../P9801/Run-Experiment.ps1`.

## What was changed

**One factor, and it is the value of one argument.** Arm A trains the vocabulary with
a requested size of 629, arm B of 2048. Everything else is the same byte for byte:
the training text, the order of the lines, the examination, the control rows, the splitter,
the implementation of the training, the implementation of the parsing, the panel and the reference.

There is no copy of the measured mechanism in the experiment, and this is on purpose: since the factor is only
the value of an argument, the arms require no differences in the code. Both arms execute
the real product class connected by a reference to the project `01.Tokenizer`.
The product code is not changed by the experiment, the inventory before and after the run proves this.

**Where a lesson writes the skill and who reads it.** The training (lines 42–80) builds
the table of merges: it sets up 256 one-byte tokens, cuts the training text into
pieces-words by the splitter (`01.Tokenizer/RegexSplitter.cs`, line 17) and in a loop
glues together the most frequent adjacent pair, adding one token per round. This
table is read by the parsing of a text into tokens (lines 125–135 and 653–659) and by the assembly back
(lines 139–144).

**The only new logic of the experiment** is `src/BpeEncodeCostFix.cs`: a literal copy
of the sequence of the calls of the parsing with counters of the work, and a correction of the found
defect of the price. For each copy the file and the lines of the source are named.

## What it was checked on

The training text is 16 lines (the source and the translation of each of the eight lessons), 497
bytes, 365 characters, 83 occurrences of pieces, of them **21 different pieces with a total length
of 158 bytes**. The examination is 16 lines, 482 bytes, 350 characters, 68 pieces. The control is
four rows literally from the passport: `Identifier42`, `Борис` ("Boris"), `😀` and `е́` (the Russian
letter «е» plus a separate stress mark). The reference is the exact original bytes of each
line and the number of characters counted by an enumeration of runes; the comparison of the assembly back is
byte by byte and not by strings after a normalisation.

The initial state: two fresh vocabularies, in each exactly one real reception
of a training by the product method.

**The budget, the assigned and the actual one, separately.** Assigned by the passport: 2
trainings, 40 parsings, 40 assemblies. Actually within the budget: exactly as many, 2 / 40
/ 40, the counters are measured and not estimated. Beyond the budget, as a separate named
group: 4 trainings, 73 parsings, 40 assemblies; the ground is in direct instructions
of the owner (the threshold of degeneration and the trivial rule next to each number;
a correction of what was found and a repeated measurement; a check of the own check
in a second way on a standard). The explanation: 1 training is the trivial rule
(the requested size 256, not a single merge); 3 trainings are the calibration of the measuring instrument
on the standards; 20 parsings and 20 assemblies are a real zero without a training; 20 and 20 are
the trivial rule; 33 parsings are the probes for the second way of the fingerprint.

## What came out

### The capacity: the request was not an acting factor

| Indicator | Arm A | Arm B | Meaning |
|---|---:|---:|---|
| Requested size of the vocabulary | 629 | 2048 | the assigned factor |
| Actual size of the vocabulary | **336** | **336** | matched byte for byte |
| Merges learned | 80 | 80 | matched |
| Ceiling from the composition of the data | 393 | 393 | 256 + (158 bytes − 21 pieces) |
| Requested size reached | no | no | |
| Size of the saved state, bytes | 7134 | 7134 | matched |

The reason in both arms is one: the loop of the training exited **not by the requested size but
by the exhaustion of adjacent pairs** (line 72). When each piece of the training text
is compressed into one token, there is nothing more to glue, and the loop ends independently of whether
629 or 2048 were asked for.

The trained states of the two arms matched by **both** ways of the fingerprint and
in addition by a byte-by-byte comparison of the two saved files of the state. The contrast
of the capacity on this corpus is **honestly negative**: the passport directly foresaw such
a possibility (line 16 of the card).

### The rightness: next to each number the threshold of degeneration and the trivial rule

| Indicator of the rightness | Arm A | Arm B | Threshold of degeneration | Trivial rule | There was no training at all | Degenerate? |
|---|---:|---:|---:|---:|---:|---|
| Exact assembly back, lines of 20 | 20 | 20 | **20** | **20** | **0** | **YES** |
| Examination lines of the minimal length, of 16 | 16 | 16 | 0 | 0 | 0 | no |
| Control rows without a one-byte fallback, of 4 | 1 | 1 | 0 | 0 | 0 | no |
| One-byte fallback in the examination, tokens (fewer is better) | 0 | 0 | 482 | 482 | 512 | no |

**The main thing about the first indicator, and it is said directly.** The exact assembly back
gives 20 of 20 both for a trained vocabulary and for a vocabulary without a single merge. So
the indicator is **degenerate and says nothing about a training**; its
value cannot be a proof of a learned skill. This is the fifth experiment in a row where the trivial
rule gives as many as the training, on this axis.

**But here, unlike the four previous times, there is an axis where the trivial
rule really loses**, and this is not the accuracy but the fertility:

| Indicator of the price | Trained (both arms) | Trivial rule | Gain |
|---|---:|---:|---:|
| Tokens for the whole examination | 68 | 482 | 7.09 times fewer |
| Tokens per character, in all | 0.194 | 1.377 | |
| Tokens per character, the sources (the Latin script) | 0.202 | 1.000 | |
| Tokens per character, the translations (the Cyrillic script) | 0.184 | 1.868 | |
| One-byte fallback in the examination | 0 of 68 | 482 of 482 | |

The coverage of a window of 2048 tokens is 100% in both arms, and this indicator is also
**degenerate**: the longest translation takes 4 tokens after the training and 39 bytes
without a training, that is, orders of magnitude less than the window in any case.

### The four control rows, each actual answer

| Row | Bytes | Characters | Pieces | Tokens | One-byte fallback | Assembly back |
|---|---:|---:|---:|---:|---:|---|
| `Identifier42` | 12 | 12 | 2 | **12** | **12 of 12** | exact |
| `Борис` ("Boris") | 10 | 5 | 1 | **1** | 0 of 1 | exact |
| `😀` | 4 | 1 | 1 | **4** | 4 of 4 | exact |
| `е́` | 4 | 2 | 2 | **4** | 4 of 4 | exact |

The trivial rule on the same rows: 12, 10, 4, 4 tokens, that is, on `😀`, on
`е́` and on `Identifier42` the training gave **nothing**. The only control
row where the training helped is `Борис` ("Boris"), and it is literally present in the training
text.

### The expenses

| Quantity | Arm A | Arm B |
|---|---:|---:|
| The training, seconds | 0.00285 | 0.00300 |
| The training, bytes allocated | 339 272 | 339 272 |
| The training, growth of the held memory, bytes | 344 128 | 344 128 |
| Twenty parsings, seconds | 0.00128 | 0.00128 |
| Twenty assemblies back, seconds | 0.000139 | 0.000120 |
| Peak of the working set of the process, bytes | 44 261 376 (for the whole process) | — |
| Full time of the run, seconds | 0.451 | — |

The layers of a model, all and trainable: **not applicable**: a vocabulary of pieces of words
has no layers of a model. The levels of a unit and a flow: **not applicable**: the trainable
table of merges is not wrapped into the level of a unit or a flow. Neural updates:
**0**, and this is assigned by the passport and not missed.

## The proof of the boundary: the training of the vocabulary is a training, the parsing of a text is not

| Transition | Way 1: the fingerprint of the serialisation | Way 2: the fingerprint of the behaviour | Conclusion |
|---|---|---|---|
| Before the training → after the training | **changed** (`bde2ccb4` → `c323f302`) | **changed** (`f4b10ce5` → `f5fbad86`) | a training is a training |
| After the training → after 20 parsings | **did not change** | **did not change** | a parsing is not a training |
| After 20 parsings → after 20 assemblies | **did not change** | **did not change** | an assembly is not a training |

So it is in both arms; both ways agreed in all three transitions.

**Why two ways and not one.** The open calculation of the fingerprint and the open
saving of the state go through one and the same internal serialisation (lines
556–576), therefore one and the same wrong idiom applied in both
compared places would make the own check green falsely. The second
way does not use the serialisation at all: it takes the sequences of tokens on
a constant set of three probes plus a direct reading of the size of the vocabulary.

**The check of the check itself on a standard with a knowingly known answer.**

| Standard | The right answer is known in advance | Way of the serialisation | Way of the behaviour |
|---|---|---|---|
| Two vocabularies on one text, one size | the same | answered rightly | answered rightly |
| A vocabulary on the training text against a vocabulary on the control rows | different | answered rightly | answered rightly |

The verdict on the measuring instrument: **FIT**. Both ways can both confirm a match and
detect a difference. Therefore "the states of the two arms matched" is not a blind green
tick: the same measuring instrument said "different" on knowingly different states.

## The prediction: what came true and what missed

The prediction is recorded **before** the creation of the files of the host of the experiment, before the first build and
before the first access to the trained state (`prediction.md`, included in the inventory
of the fingerprints before the build).

**What came true exactly, without exceptions.** The composition of the data: 21 different pieces, 158 bytes in
them, a maximum of 137 rounds of the training, the ceiling of the vocabulary 393, 83 occurrences of pieces:
all five numbers exactly. The capacity: the actual sizes of the arms are equal, the ceiling is not
exceeded, the loop exited by the exhaustion of the pairs, the tables and the fingerprints matched. The examination: 68
tokens in all, zero one-byte fallback, 16 of 16 lines of the minimal length,
**all sixteen numbers of tokens line by line** (4, 3, 4, 3, 4, 3, 4, 3, 6, 4, 6,
4, 6, 4, 6, 4) exactly; 482 tokens without a training; 350 characters; the fertility 0.194
against 1.377, on the sources 0.202 against 1.000, on the translations 0.184 against 1.868;
the compression 7.09 times. The rightness: 20 of 20 in both arms, the threshold of degeneration also
20 of 20, the coverage of the window is degenerate. The real zero: the size of the vocabulary 0, the sign
of the end −1, the assembly back is empty on all twenty lines. The boundary of the training:
the training changes the state, the parsing and the assembly do not. The control: `Борис` ("Boris") is 1 token
without a fallback, `😀` is 4 tokens with a fallback of 100%, the letter and the stress mark get into
different pieces, and not one token can span them together. The correction: the output
of the corrected parsing matched the product one byte for byte, the formula of the price of the product
(pieces × merges) was confirmed exactly: 74 × 80 = 5920.

### Miss 1. The actual size of the vocabulary

The range 330–393 was predicted with the refinement "most probably 350–385". Actually
**336**: inside the wide range but below the narrow band.

The underestimated mechanism: **a Russian letter takes two bytes in UTF-8, and one
merge that glues these two bytes together works at once in all the words where this
letter is.** There are 46 occurrences of Russian letters in 9 different Russian
pieces in the training text, and only 17 different Russian letters. So about 17 rounds of the training
take off 46 reductions, 34% of the whole needed work in 21% of the rounds. Beyond this
the merges build common stems: the token «крыл» ("kryl") serves at once «открыла», «открыл»,
«закрыла», «закрыл» ("opened" and "closed", of a woman and of a man). In total 137 reductions fitted into 80 rounds, on average 1.71
of a reduction per round. The effect was taken into account as a correction of the second order, and for
a Russian corpus it is of the first. Had I decomposed the 46 occurrences into 17 different letters before
the run and added the common stems, it would have given about 80 rounds and a size of 336, that
is, the exact number.

### Miss 2, and it is more important than the first. The control row `Identifier42`

6–12 tokens were predicted with an estimate of 7–9 and "not less than 3 of a one-byte fallback".
Actually **12 tokens and 12 of 12 of a one-byte fallback**: the training did not help
this row **by a single token**. Formally 12 got into the edge of the range, but
the reasoning was wrong, and this is worse than a miss in the number.

It was supposed that free two-letter pairs like "di" or "ed" had been learned inside
English words. It is checked by the learned table: **not one of the nine
adjacent pairs of the word "Identifier" is learned in the table**: neither "Id", nor "de", nor
"en", nor "nt", nor "ti", nor "if", nor "fi", nor "ie", nor "er".

The mechanism: the greedy training of a vocabulary on a small corpus spends almost all the merges
on tokens **bound to the beginning of a piece**. Of the 80 learned tokens 50 begin
with a space, 6 more with a capital Latin letter, and the chains «Анна» ("Anna") and «Борис» ("Boris") also
begin at the beginning of a piece. There are exactly **two** free Latin tokens inside words in the whole
table: "or" (it is both in " door" and in "Boris") and "ed" (it is both in
" opened" and in " closed"). Neither the one nor the other is in the word "Identifier". The reason
of the binding is a direct one: the pair "a space plus the first letter" occurs more often than any
pair inside a word, because all the lines begin words in the same way, therefore the greedy
choice takes it first and further grows the token to the right of the already glued beginning.

A practical consequence for the product, which would not have been seen without this miss:
**a vocabulary learned on a small corpus is transferred to a new word only if this
word begins with an already learned beginning.** For an unfamiliar word it gives exactly
as many tokens as a complete absence of a training.

### Miss 3. The control row `е́`

3 or 4 tokens were predicted with an inclination to 3, that is, it was supposed that
a separate token for the Russian letter «е» is learned. Actually **4 tokens**:
there is no separate token for «е» in the table at all, the letter entered only inside longer
stems. The mechanism is the same as in miss 2.

**The estimates of the price that shifted after the size of the vocabulary.** Of the order of
9–11 thousand calls of the gluing were predicted for the product and a gain of 20–25 times; actually 5920
calls and a gain of 14.2 times. The formula was right, the number of merges missed
(80 instead of the predicted 110–137), and both numbers shifted together with it.

## The correction of what was found and a repeated measurement

**What is found.** The application of the merges (lines 653–659) passes for **each** piece
over **the whole** table of merges. A piece of one byte will cause all the same
as many passes as there are merges in the table. So the price of the parsing grows together with
the size of the learned vocabulary, and uselessly.

**What is corrected.** In the copy inside the host of the experiment (`src/BpeEncodeCostFix.cs`,
the class `FixedEncode`) the parsing takes only the merge with the smallest number of those really
present in the present piece and repeats this while there are such ones. A pass over the whole
table is not performed even once.

**The check for a deception.** The correction is accepted only if it gives byte for byte the same
sequences of tokens as the real product parsing. It is checked on all
20 lines in both arms: **matched completely**. In addition it is checked that
the literal copy of the product parsing with counters also matched the real
product parsing; otherwise the counters would have been invalid. The assembly back
after the corrected parsing is exact on all the lines.

| Quantity | Before the correction | After the correction | Change |
|---|---:|---:|---|
| Calls of the gluing | 5 920 | 417 | **14.2 times** fewer |
| Comparisons of adjacent pairs (a cheap operation) | 15 414 | 2 672 | **5.77 times** fewer |
| Accesses to the table of merges (an expensive operation) | 0 | 1 872 | **there became more** |
| Useful gluings | 423 | 423 | the same |
| Time of twenty parsings, arm A, seconds | 0.00195 | 0.00209 | **became worse** |
| Time of twenty parsings, arm B, seconds | 0.00103 | 0.00070 | became better |

**An honest conclusion on the time, which does not improve.** The gain is proved **in
operations** and not in time. In time the two arms gave **an opposite sign**:
in arm A the corrected parsing turned out slower, in arm B faster. So with
such a length of the lines and such a size of the vocabulary the time of the measurement drowned completely in
the noise: the resolution of the timer is 0.0000001 of a second, but the order of the execution and the warm-up were not
controlled, and the whole measurement is of the order of two thousandths of a second. The reason of the difference
in time **is not called proved**, the correction **is not called**
a physical speed-up. What is trustworthy here are the counters of the operations: they are deterministic and
reproducible.

A deterioration is separately stipulated: the correction removes the passes over the whole table but
adds 1 872 accesses to the table of merges, which the product did not have at all.
An access to the table is more expensive than a comparison of two integers, therefore to add the three
counters up into one number would be a juggling, and they are not added up. On a small
vocabulary the gain may not pay for this replacement, and this is exactly what is visible in the time.
The benefit of the correction must grow with the size of the vocabulary, and on a vocabulary of 80 merges
it is not visible yet.

## The gains and the deteriorations

**The gains, measured.**
1. The fertility of the tokens: the examination takes 68 tokens instead of 482, 7.09 times
   fewer. On the translations 0.184 of a token per character against 1.868 without a training.
2. The one-byte fallback in the examination is removed completely: 0 of 68 against 482 of 482.
3. The price of the parsing after the correction: 14.2 times fewer calls of the gluing, 5.77 times fewer comparisons
   of pairs, with byte for byte the same output.
4. The trustworthiness of the measurement: the fingerprint of the state is checked in two independent
   ways and is calibrated on standards with a knowingly known answer. This is
   a gain of trustworthiness and not a physical speed-up, and it is called so.

**The deteriorations and the negative results, next to it.**
1. The assigned factor gave nothing: the request 629 against 2048 led to a trained
   state that is the same byte for byte. The hypothesis of the passport is not
   supported on this material.
2. The correction of the price added 1 872 accesses to the table that were not there, and in
   time it turned out worse in one of the two arms.
3. The training did not help three control rows of four at all.
4. The journal of the standard output of the run is recorded unreadably: the host of the experiment printed
   a Russian text without setting the encoding of the output of the console. This is a defect of the shell
   of the executor, not of the product and not of the data. The original journal is saved as it is,
   a readable copy with the same numbers is `runtime.stdout.readable.md`.
5. The first build fell: a collision of the names of variables in the program of the executor.
   It was corrected and built again by a repeated build of the same claim, without a second claim and
   without issuing the attempt again. Both journals of the build are saved.

## The weaknesses of the raw data named by the executor himself

1. **The examination does not contain a single unfamiliar piece.** All 68 pieces of the examination
   match the training ones byte for byte; the examination lines are new rearrangements
   of training pieces. This is **the main limiter of the conclusion of the whole experiment**: the low
   fertility on the examination proves that the vocabulary learned the pieces it had seen and
   says nothing about unfamiliar words. The miss on the row `Identifier42` is a measure
   of how serious the limiter is: on a really unfamiliar word
   the gain of the training turned out to be exactly zero.
2. **The corpus is tiny**: 21 different pieces, 158 bytes. The conclusion "the capacity
   is limited by the corpus" is obtained exactly on this size and is not transferred
   to others. About a corpus where 2048 are reachable the experiment says nothing.
3. **One direction of the translation and two names.** The whole vocabulary is learned on two
   names and four verbs; the conclusion about the binding of the tokens to the beginning of a piece is obtained
   on this material.
4. **The time is measured once**, the noise and the warm-up were not controlled; nothing is declared
   on the time.
5. **There was no independent checker.** All the checks are own ones, even if with
   a calibration on standards; this is not a replacement of an independent check.
6. **The peak of the working set is measured for the whole process**, includes the start of the runtime and is unfit
   as a difference between the arms.

## What is NOT proved by this

- Nothing about the quality of a neural model: there are zero neural updates by the construction
  of the trainable unit, and a smaller number of tokens by itself does not promise accuracy.
- Nothing about the fertility on unfamiliar words, except one observation on the row
  `Identifier42`, where the gain turned out to be zero. One row is not a measurement.
- Nothing about 2048 being useless in principle: exactly one thing is proved: on a corpus
  of 158 different bytes neither 629 nor 2048 are reachable, and therefore they do not distinguish.
- Nothing about a speed-up of the parsing in time: a reduction of the operations is proved, the time
  gave an opposite sign in the two arms.
- Nothing about the coverage of the window of attention: the indicator is degenerate, 100% both with a training and
  without it.
- An exact assembly back proves nothing about a training: the threshold of degeneration for it is
  100%.

## The candidates of a transfer for a decision of the owner

**Candidate 1: an unreachable requested size of the vocabulary is silently not reported.**
Lines 69–72. The loop exits by the exhaustion of the pairs without any sign: a caller
who calculated the size of the matrix of representations by the requested 2048 will get 336 and
will learn about this only if he reads the actual size himself. The edit: to return from
the training the size reached and the reason of the exit, or to expose an open property
"the requested size is reached". The executor considers this candidate
**the only obligatory one**: it is exactly this one that turns the negative result
of the experiment into a silent trap for the next caller.

**Candidate 2: the price of the parsing grows together with the size of the vocabulary.** Lines 653–659.
The correction is written and checked, the output matches byte for byte. A reservation: on
a vocabulary of 80 merges the gain in time is not visible, it is only in operations.

**Candidate 3: an untrained vocabulary silently loses the text.** The assembly back, line
142. A fresh instance has an empty vocabulary, the parsing on it works and gives out
the numbers of bytes, and the assembly back returns an empty string on all 20 lines of
20, without an exception and without a sign of an error. The edit: at an unknown number of a token
to return a refusal and not zero bytes.

**Candidate 4: a letter and its stress mark cannot get into one token.**
`RegexSplitter.cs` line 17: a modifying mark does not belong to the branch of letters, therefore
«е» and the stress mark get into different pieces, and the merges do not cross the boundary
of a piece. At no size of the vocabulary and with no corpus will one token
span them. An edit of the splitter changes all the learned vocabularies of the project, therefore the price
is great, and the executor does not recommend it without a separate assessment.

**Candidate 5 is an observation and not an edit.** A vocabulary learned on a small corpus
consists almost entirely of tokens bound to the beginning of a piece: 56 of 80
begin with a space or a capital letter, there are only two free Latin
tokens inside words. If a benefit on unfamiliar words is expected from the vocabulary,
the training corpus must be large enough for the pairs inside words to become
frequent. The experiment does not give the numbers of the threshold.

## The reading of the agent files, exactly and honestly

Read completely: the guide of the project, "an understandable result" (1013 lines),
"a check of generated code" (859 lines), the card of the experiment, the contract of execution,
the sets, the product tokenizer and the splitter, the entry point of the reference ninety-seventh
experiment. Partially: "the boundary of the mechanism" (lines 270–309 of 1967 plus
the full index of 81 classes of a refusal), "the volume of the assignment" (lines 1605–1649 of
2372), "one factor and the same conditions" (lines 2110–2149 of 4273 plus the full
index of 56 checks); the criterion of the selection: the sections directly named by the card as
an applicable requirement. `AGENTS.md`: the full operative index of 140
headings plus five whole parts of the body (the protocol of the priority of the word of the owner,
the barrier of the proofs of execution, the gate of the honesty of an untrained model, the gate
of the proofs of a trained model, the rule "not saved means it did not happen"):
about 230 lines of the body of 8705. Much is unread, and a partial reading is not passed
off as a full one.

## The divergence of the local head from the published one

The head named by the architect, `cf84528f452`, is the head of the published branch;
the local head of the working tree is another one, `2004e81030c`, they diverged (the common
ancestor is `70a1c25311`, 104 commits only in the published one, 5 only in the local one).
This does not influence what is measured, and here is the proof: all four measured files
have one and the same fingerprint of the object in the published head, in the local
head, in the index and in the working tree (the tokenizer `9d4ba8141c9e`, the splitter
`ad3eed613fb9`, the record of the vocabulary `396257edb67b`, the file of the project `125f4c93bc98`).
A repeated inventory after the run: not one source changed.

## The personal check of the architect

The numbers are accepted on the basis of the raw files and not of the executor's packet.

`status.json`: the run is completed, the trainable unit is named with the file and the lines,
the hypothesis is marked as not supported in a lawful comparison, neural updates
zero with a reason, the assigned and the actual budget are recorded **separately** with
the ground of the groups beyond the budget.

`state/fingerprints-arm-A.json` and `-arm-B.json`: **both arms match at all
four points and with each other**: before the training `bde2ccb48d63` and `f4b10ce5d93f`,
after the training `c323f30248fc` and `f5fbad866282`, and the same two fingerprints after
twenty parsings and after twenty assemblies. This proves three things at the same time:
the training changes the state, the parsing and the assembly do not, and the requested size did not
influence the result at all.

`metrics.json`: the threshold of degeneration and the result of the trivial rule stand
**in separate fields next to each number of the rightness**, together with the field
"the indicator is degenerate" and a human conclusion. For the exact assembly back this field
equals true, and the conclusion is recorded directly: the indicator says nothing about a training.
**The main limiter of the conclusion** is also recorded in a separate field: there is not a single
unfamiliar piece in the examination. The correction of the price: 5920 against 417 calls
of the gluing with 423 useful gluings in both variants, plus a field of the honesty
of the cost, which says that the three kinds of operations are counted separately and are not
added up, and that the reason of the difference in time is not called proved.

I note separately what makes this experiment honest. The executor **checked its
measuring instrument on standards with a knowingly known answer before trusting its
green result**, and explained why a second independent way is needed: both
open paths go through one internal serialisation, and one wrong idiom in
two places would have made the check falsely green. He **called his own best
indicator degenerate**, twenty of twenty, instead of
presenting it as a proof of a training. And he **analysed the miss on the row
`Identifier42` down to the mechanism**, having checked by the learned table that not one of
the nine pairs of this word is learned, and derived from this a consequence for the product
that he would not have seen without the miss: a vocabulary learned on a small corpus
is transferred only to words that begin with an already learned beginning. This analysis
is more useful than all the hits of the prediction together.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
