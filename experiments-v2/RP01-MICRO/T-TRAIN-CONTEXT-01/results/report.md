# T-TRAIN-CONTEXT-01, a record of the context of a word at the training of a dictionary of translations

The domain: translation, the direction EN→RU, two meanings of the word `book`. The material is a laboratory specification of a simulation; the parts of speech are set by a person and not computed by another model.
The executor: Claude Opus 5 (the default model of the session, without an override). The checker: not performed.

execution_status: COMPLETED for both arms. The preparation and the start went through with the exit code 0 (`stages.txt`: the build 0, arm A 0, arm B 0). The budget matched the assigned one exactly: 2 records of a lesson and 8 questions per arm, issued and completed equally (in all 4 records and 16 readings); buildings of the default dictionary, generations, updates of an optimiser, flows, repetitions and warm-ups 0.

learning_validity: VALID_FOR_NAMED_UNIT. The trainable memory is the real `SemanticCompiler.ContextualDictionary`: a lesson is written by the call `AddEntry`, and it is read by the same `TranslateWithContext` that answers the questions. The binding is confirmed in the raw data: `binding` = `SemanticCompiler.ContextualDictionary, TTrainContextRunner`. The source file of the mechanism matched the one pinned in the card byte for byte (`9926db1e…`), the copy is one and the same for both arms. The initial state of both arms is empty and gives the same answer: the word `book` itself is returned to all four questions, 0 right of 4. This is an experiment of **an acquisition** of a skill and not of a retention.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: the saving of the part-of-speech context at the record of a lesson gives a distinction of two meanings of a word; without it the dictionary is trained but answers everything with one meaning.

The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/N62-training-context.md` (its snapshot is saved next to it as `card-snapshot.md`); the copy of the mechanism `35.ExperimentsV2/Experiments/Rp01Micro/TTrainContext/ContextualDictionary.cs`; the test bench `experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01`; the raw files `A/raw.json`, `B/raw.json`, `stages.txt`, `build.log`, `console-A.log`, `console-B.log`, `source-manifest.json`.

**The deviations, recorded honestly.** (1) In the assigned text of `Run.ps1` the directory of the results pointed to an old address inside `docs/plans/...`, and the `Program.cs` assigned by the card accepts **only** R from its upper block and otherwise refuses with the words "Output differs from the card". The upper block of the card directly replaces all the former output references with this R, therefore at the materialisation exactly one line is changed: the directory of the results = `experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results`. The other three files and the whole other text of `Run.ps1` are preserved literally. (2) I myself neither added nor removed checks of hashes: they are a part of the assigned text of the preparation; the gate of the source passed, the match is recorded above.

## What was changed

One factor is **what is saved in the memory at the record of two lessons**. The control (A) passes the same two records with empty arrays of the context: `Before=[]`, `After=[]`. The change (B) passes the arrays literally from the table of the card: for «книга» ("a book") `Before=[0]` (a determiner), `After=[8]` (a verb); for «бронировать» ("to reserve") `Before=[3]` (a pronoun), `After=[7]` (a noun). The trainable mechanism itself, its reader, the order of the examples and the priority did not change: the copy of the mechanism is one and the same for both arms, there are no edits in it at all.

This is a check of **the value of information in a trainable memory**. It is not an edit of the code of the mechanism and, as the card directly stipulates, **does not prove** that the present product writer really loses the parts of speech: such a calling code is not established yet.

## What it was checked on

Two lessons of the word `book` in two meanings. Four questions, each is fed to the reader as a word plus two arrays of parts of speech, without full phrases: `Q1 [0,9]→[8]` («книга», "a book", is expected), `Q2 [3,4]→[7]` («бронировать», "to reserve"), `Q3 [0,9]→[8]` («книга»), `Q4 [3,4]→[9,7]` («бронировать»). At the level of the input of the reader Q1 and Q3 match: these are four observations but **three different sets** and not four independent pieces of evidence. The order: a reading before the lessons → two records → a reading of the same four questions. The reference is passed neither into the training nor into the reader, the scoring goes by the ready answers.

## What came out

| Question (the input of the reader) | Reference | The control before | The control after | The change before | The change after |
|---|---|---|---|---|---|
| Q1 `[0,9] → [8]` | «книга» ("a book") | `book` | **«книга»** | `book` | **«книга»** |
| Q2 `[3,4] → [7]` | «бронировать» ("to reserve") | `book` | «книга»: wrong | `book` | **«бронировать»** |
| Q3 `[0,9] → [8]` | «книга» ("a book") | `book` | **«книга»** | `book` | **«книга»** |
| Q4 `[3,4] → [9,7]` | «бронировать» ("to reserve") | `book` | «книга»: wrong | `book` | **«бронировать»** |
| **Right of 4** | — | 0 | **2** | 0 | **4** |
| Right of 3 different sets | — | 0 | **1** | 0 | **3** |

| Indicator | The control | The change | Difference |
|---|---:|---:|---|
| Part-of-speech values saved at the training, pieces | 0 | 4 | +4: this is exactly the factor |
| Volume of the lessons passed, bytes | 255 | 259 | +4 |
| Records issued / completed | 2 / 2 | 2 / 2 | 0 |
| Questions issued / completed | 8 / 8 | 8 / 8 | 0 |
| The record of the lessons: time, ms | 0.9353 | 0.2694 | −0.666: the change is faster with more work, that is, noise |
| The reading before the lessons: time, ms | 9.6647 | 4.2081 | −5.457 with **identical** work: the scale of the noise of this test bench |
| The reading after the lessons: time, ms | 11.0406 | 10.1022 | −0.938 |
| The reading after the lessons: allocations, bytes | 3 304 | 4 328 | +1 024, structurally: the arrays of the context are compared |
| Managed heap after, bytes | 725 144 | 733 112 | +7 968 |
| Processor time of the reading after, ms | 15.625 | 0 | one tick of the system timer, that is, the limit of the resolution |
| Peak of the working set of the process, bytes | 25 165 824 | 25 116 672 | −49 152 (noise) |
| Layers of a neural model / levels Unit-Flow | not applicable | not applicable | the experiment is not a neural one |

How exactly the control errs: it answers «книга» ("a book") to **all** four questions. With empty contexts both records are equal in the distance and in the priority, and the reader keeps the order of the examples: the first record is chosen. Two right answers of four are obtained by the order of the storage and not by a distinction of the meaning; by different sets this is 1 of 3.

## The gains and the deteriorations

The gain on the named indicator and in this subject: the saving of the context at the training gives 4 right answers of 4 (and 3 of 3 different sets) against 2 of 4 (1 of 3): the dictionary begins to distinguish two meanings of one word. Both arms really trained: the records are issued and completed, the state changed, the answers before the lessons and after differ in both arms.

The deteriorations and the price, next to it: 4 additional part-of-speech values are saved in the memory (+4 bytes to the volume of the lessons passed), the reading after the training allocates 1 024 bytes more, the managed heap is higher by 7 968 bytes; this is a structural price of the distinction, the reader really compares the arrays. I declare no gain in time: the panel of the reading **before** the lessons performs identical work in both arms and diverged by 5.46 ms all the same, that is, all the time differences of this experiment (0.67–0.94 ms) lie inside the noise; the processor time of 15.625 against 0 ms is exactly one tick of the system timer, the limit of the resolution and not a measured difference.

## The limit of the conclusion and the candidate of a change

One A/B, one fresh process per arm, without a warm-up, repetitions and a rearrangement of the order. The measurement proves: the information about the parts of speech recorded **at the moment of the training** changes the answer of this real dictionary from one meaning to both; without it the training happens, but no distinction arises. The measurement does **not** prove: that the present product writer loses the parts of speech (such a calling code is not established), the work on full phrases, a transfer to other words and meanings, a benefit of a vote of nearest neighbours (the field `_k` is not used by this reader) and a stability of any time costs.

The candidate of a change is deliberately **not** an edit of the found `AddEntry`: it already saves what was passed to it, and to edit it would be a treatment of the wrong part. The exact next step: to establish the actual caller that forms `DictionaryEntry` at the training of the dictionary and to check whether it passes the parts of speech or empty arrays. The details and the conditions are in `candidate.md` next to this report. The product code was not changed; no new starts were performed for the sake of the report.
