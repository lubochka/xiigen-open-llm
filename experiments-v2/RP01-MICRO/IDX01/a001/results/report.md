# Experiment 44: an index of the learned rows inside a real training

The card: "an index of identities inside a real training" (IDENTITY-TRAIN-INDEX-01,
number 44 in the program of the experiments). The subject of the training is translation from English into
Russian. The trainable unit is the executor of the direction "English → Russian"
(executor-en_ru) inside the translation machine: this is a memory of matches and nearest
neighbours, not a neural network.

## What was checked and why

When the system finishes learning one row, it writes its identifier into
the journal of what is learned, so that the same row does not get into the journal twice. Now, before
each write, the system looks through the whole journal sequentially. The experiment replaces this
look-through with an auxiliary index and checks two things: whether anything at all changed
in the training, and whether the restoration and the training became cheaper.

The identifier is still recorded **after** the real training of the row,
therefore the replacement does not turn into an admission and does not skip a repeated training.

## How it is arranged, without code

1. **The warm-up.** An empty machine gets 128 training packages of the first four
   lessons each: «проверь файл» (check the file), «удали кэш» (delete the cache), «скопируй отчёт» (copy the report),
   «перемести конфигурацию» (move the configuration). These are 512 presentations, but only four different contents.
   The state is saved into one checkpoint.
2. **Two arms.** Each arm is a separate process. It restores the same
   checkpoint, answers 24 questions of the panel, gets one training package
   of four new lessons («загрузи изображение» (load the image), «скачай пакет» (download the package),
   «сохрани черновик» (save the draft), «архивируй журнал» (archive the log)) and again answers the same 24 questions.
3. **The only difference.** Arm A looks through the journal sequentially, arm B
   asks the index. Everything else, the inputs, the order, the panel, the assessment, is
   identical.

The warm-up is performed by the original arm A and counted separately: it is not part of the
comparison of the arms.

## The statuses

| Field | Value |
|---|---|
| execution_status | COMPLETED: all seven steps exited with code zero, without repetitions and without missed deadlines |
| learning_validity | VALID_FOR_NAMED_UNIT: the trainable unit is executor-en_ru; before the intervention a skill is shown, after the intervention a new one is acquired |
| hypothesis_status | NOT_SUPPORTED_IN_VALID_COMPARISON: the comparison is valid, but there is no expected benefit in the price at the assigned size |

## The training part: the setup is valid, the training is real

The check "before" must show an already learned skill, otherwise the comparison makes no
sense. It did show it: four old exact questions (x01–x04) are right before
the intervention in both arms. Nobody knows the new lessons before the training: the system
returns the original stub of the form `[EN_RU:BOOTSTRAP] upload the image`.

| Group of questions | Before the training | After the training |
|---|---|---|
| All 24 | 11 right | 19 right |
| Exact repetitions of the lessons (8) | 4 | 8 |
| Close rephrasings (3) | 3 | 3 |
| Composite ones of learned parts (8) | 4 | 8 |
| Edge cases (5) | 0 | 0 |

Eight answers are acquired, zero are lost, there are zero new accepted wrong ones.
Samples: "upload the image" was `[EN_RU:BOOTSTRAP] upload the image`, became
«загрузи изображение» (load the image); "download the image" (a combination of the verb of one new
lesson and the object of another) was a stub, became «скачай изображение» (download the image); the old
lesson "validate the file" remained «проверь файл» (check the file).

The proofs that this is exactly training and not a coincidence:

- the memory of the unit changed **from the training** and did not change from either of the two
  checks by answers: the fingerprints of the state before and after each check match;
- exactly one unit, executor-en_ru, is promoted;
- the untouched parts (the tokenizer, the quality checker, five other directions)
  remained with the same fingerprint;
- the counters after the training matched the ones expected by the card: 129 records of the history,
  516 identifiers, 8 exact matches, 16 phrases, 1548 neighbours.

The counter of the trained rows was not considered a proof by itself: the card explicitly
warns that it can count a row that was not actually trained.

## The comparison of the arms: the training matched bit for bit

| What was compared | Result |
|---|---|
| The canonical state at four points (after the restoration, after the first check, after the training, after the second check) | matches completely |
| The memory of the unit and the common store of neighbours | matches |
| The untouched parts | match |
| All 96 answers | the text of the answers matches pair by pair |
| The quality over all groups | matches in all cells |

The factor provably does not influence the training and the answers.

## The price: there is no benefit, the memory expense grew slightly

| Measurement | Arm A | Arm B | Difference |
|---|---|---|---|
| Restoration, time | 81.56 ms | 73.83 ms | −7.73 ms |
| Restoration, bytes allocated | 4 149 032 | 4 187 984 | **+38 952 (+0.94 %)** |
| Training, time | 22.23 ms | 19.26 ms | −2.97 ms |
| Training, bytes allocated | 483 816 | 492 016 | **+8 200 (+1.69 %)** |
| Training, allocated in the same thread | 486 488 | 492 760 | **+6 272 (+1.29 %)** |
| The whole phase, time | 710.41 ms | 735.45 ms | +25.04 ms |
| The whole phase, processor time | 484.38 ms | 437.50 ms | −46.88 ms |
| Peak of the working set | 59 891 712 | 60 420 096 | separate processes, the peaks are not added up |

What of this can be claimed and what cannot:

- **The processor time is not evidence.** Its resolution here is
  15.625 ms, that is, the restoration differs by 5 against 6 ticks, and
  the training by 2 against 1. This is noise of the counter and not a measurement.
- **Wall-clock time is weak evidence too.** There is one run, it was not repeated, and
  a difference of a few milliseconds against the background of the start of the process and the first compilation
  of the code cannot be separated from the spread.
- **The only measurement with a clear direction is the allocated bytes, and it is against
  the hypothesis.** Arm B allocates more both in the restoration and in the training.

The cause is clear from the construction. At the assigned size arm A makes only
four look-throughs of a journal of 512–515 records, that is, about 2 054 comparisons
of strings. Arm B has to build an index of 512 keys in the restoration, and
then, when adding four new ones, to cause its rebuilding. Here the index costs
more than it saves.

The order of the phases is pinned (warm-up → A → B), therefore the differences of the price are described as
observations and not as a proved cause.

## Where the factor could have shown itself but was not measured

The look-through becomes expensive in the warm-up: 512 insertions into a growing journal give
about 130 816 comparisons of strings against 512 accesses to the index. But the card
assigns the warm-up to the original arm A for both arms, therefore exactly this stretch
is not covered by the comparison. This is a remark on the setup and not a refusal to execute:
the measured stretch is chosen where the factor decides almost nothing.

An observation for context, not a comparison: the training block in the warm-up took 305.66 ms
of wall-clock time, 265.63 ms of processor time and 42 051 272 allocated bytes for 128
packages.

## The expense

The assigned and the observed budget matched completely: 130 calls of the training
(128 of the warm-up + one per arm), 520 updates of the rows (512 + 4 + 4), 96
accesses to the ordinary flow of answers, 2 restorations, 1 saving of the checkpoint,
zero calls of an external teacher, zero generations, zero repetitions.

The times of the steps: the preparation 4.2 s, the build of arm A 7.7 s, the build of arm B 2.6 s,
the warm-up 1.2 s, arm A 0.9 s, arm B 1.1 s, the assembly of the results 0.5 s. All
the assigned deadlines (30/120/120/120/60/60/30 s) are met with a large margin.

## What is prepared and how it is checked

Nine pinned sources are compared in two ways: the name of the object of the working
file against the name from the card, and a byte-for-byte comparison with the content of the pinned
state. All nine matched, there is no divergence of the sources. Four frozen
inputs are compared by the names of the objects and copied byte for byte. The binary boundary
is closed during the preparation: 20 assemblies are copied with a full list and fingerprints,
the translation domain's own assembly is excluded, because its owner is the copy
of the sources of the arm. The product was not rebuilt.

The only factor is applied in exactly three places of the copy of arm B; the difference of the arms
is saved and contains only these three places.

Before the only external command was issued, two checks of readiness were performed outside
the root of the results, so that the only attempt would not fail on a trifle:
a trial build of both arms and a check of the connectedness of the inputs and of the round trip of the checkpoint.
The check of connectedness had not one training and not one access to the flow
of answers; it parsed the frozen inputs, created an empty machine, wrote and
read back a checkpoint. These checks were performed in the scratch directory of
the session, wrote nothing into the root of the results of the experiment and are not part of the budget.

## Problems and honest limits

1. **The check before the commit demanded a rule of storage.** Five files
   must stay exact byte for byte and cannot be normalised: two frozen
   inputs and their copy for the assessor (they have Windows line endings), the checkpoint
   of the warm-up (the product itself writes it, with a byte order mark) and the ready
   difference of the arms (a space at the beginning of empty lines is the format of a difference).
   Normalising any of them would break either the comparison by the name of the object, or
   the recorded fingerprint, or the format. Therefore a narrow rule is added to the common
   attributes file: these five paths are stored as they are and are not compared line by line.
   The check covers the other 60 text artefacts of the experiment, and it passes
   without a single remark.
2. **An unanchored rule almost hid the summary of the comparison.** The common attributes
   file has a line that sends any file with the name of a comparison summary to
   the store of large files. My summary fell under it and was indexed
   as a pointer instead of the text. An exception for this path is added, the file
   is indexed again and is now readable by a human.
3. **The edge cases did not improve and remained with a mistake.** To the question "do not
   delete the file" the system answers «удали файл» (delete the file), losing the negation; to "delete
   two files" and "delete the database" it honestly refuses. This is a property of
   the donor setup and of the product, identical in both arms before and after; this
   experiment did not create it and did not mend it.
4. **Causality for the time is not proved.** The order of the phases is fixed, there is one run,
   the processor counter is coarse. What is claimed is only the equality of the training and
   the direction in the allocated bytes.
5. **The build output is not published.** The build directories are excluded by the rules
   of the repository on a par with the others; the 20 copied dependencies (6.3 MB)
   are published, because the card demands a closed binary boundary.

## What lies in the root of the results

The passport of the attempt, the difference of the only factor, the claims and receipts of three phases,
the checkpoint of the warm-up, 96 raw answers, the scores and their summary, the summary
of the comparison, the completion marker, the receipt of the assessor, the logs of all seven steps and
this report.

## The conclusion

Replacing the sequential look-through of the journal of learned rows with an index **does not change
the training**: the state, the answers and the quality matched bit for bit at all points
of the comparison. The expected benefit in the price at the assigned size **is not there**:
the index allocates more memory both in the restoration and in the training, because
the measured stretch makes only four checks of membership. The training goal
of the experiment (to prove that the recording of the identifier after a real training remains
correct with a change of the way of checking) is closed; the goal on the price remains
open and requires a measurement where the journal really grows.
