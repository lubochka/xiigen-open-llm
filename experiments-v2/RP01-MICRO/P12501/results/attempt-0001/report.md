# Eight real translation lessons survived being written to disk and a fresh load in another process; the generalization stayed whole, while the confidence turned out not to be a threshold of trust

The experiment: "the real eight lessons and a cold restoration" (requirement `P25-LEARNED-RESTORE-02`, row of the queue number 125, the subcase "a cold load of the same trained state", `P25.2`, the check profile "translation from English into Russian", `D04`).
Domain (the subject topic of the training): translation of technical commands from English into Russian.
Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed; an independent check by a separate worker was not assigned by this work order and was not carried out.

execution_status: COMPLETED. The writer and the reader returned code 0; the build 10.343 s, the run 2.862 s, 14.035 s in all with the limits 600 / 900 / 1800 s.

learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the English-Russian executor of the translation memory (`executor-en_ru`) inside the product class `TranslationMachine`. The raw "before": [states/memory-cold.json](states/memory-cold.json), the version of the state `0.1.0`, trained cells 0, keys in all 0, the fingerprint of the memory `0046fee91bc6d9116a21c11a2a5827cfc5a93b8aa66e881903739ed46bb04606`, the panel 0 right of 24. The raw "after": [states/memory-trained.json](states/memory-trained.json), the version `0.1.1`, cells 8, keys in all 48, the fingerprint `d8aa5ebd36782dfea541c8ed96ad3460332f73877c91c5e83e6e1b36a44bfdbf`, the panel 19 right of 24.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the strict correctness of the panel, for the letter-by-letter match of the answers and for the composition of the restored memory.

Sources: the passport is the section "The current learning repeat P25-LEARNED-RESTORE-02 · Q125" of the card `docs/plans/replanning-possible-diffs/experimets/cards/P25-cold-restore.md` plus its top current section of the assignment of 3 November 2026; the learning recipe is the section "MEMORY-B" in `36-diagnostic-learning-programmes.md`; the launch contract is `34-P-experiment-execution-contract.md`; the rules of valid training are `30-failure-recovery-and-learning-validity.md`; the rules of the composition of the data and of the admissible conclusion are `32-training-set-and-inference-contract.md`; the groups of observations are `03-metrics-and-reporting.md`. The command: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12501/Run-Experiment.ps1`.

## What was changed

Nothing was changed in the product code. This is an experiment on the preservation of what is already learned and not an edit of the mechanism. **The one factor is the passage of the trained state through the disk and a NEW process.**

The chain being checked is the own methods of the product class `27.TranslationDomain/TranslationMachine.cs`: the batch training (`TrainStructuredBatchAsync`, line 367) → the export of the checkpoint (`SaveCheckpointAsync`, line 1658, inside it `ExportCheckpoint`, line 1157) → **a new process** → the load (`LoadCheckpointAsync`, line 1711; it itself creates a NEW `TranslationMachine` and carries the state over into it through `ImportCheckpoint`, line 1217) → obtaining the orchestrator (`GetOrchestratorAsync`, line 1753) → an ordinary pass (`RunAsync`).

A copy of the product logic was deliberately not taken into the folder of the experiment: the card requires checking the product itself, and a copy would check a copy. The direct call of the product is kept.

**A forced deviation, named directly.** An ordinary reference to the product project turned out to be impossible: **the twenty-seventh product project DOES NOT BUILD at the tip of the canonical branch**. The counter of the version of the state is widened to a long integer (`TranslationMachine.cs:1947`), while three of its readers remained an ordinary integer: `TranslationMachine.cs:96`, `TranslationMachine.cs:268` and `TranslationMachine.cs:607` through the fields `TranslationLostCandidateArtifact.cs:69` and `:81`. Three compilation errors, the working tree is clean for this project, the breakage is published in `origin`. The executor of the experiment is forbidden to edit the product, therefore the experiment calls **the last successfully built assembly of the same product**, `27.TranslationDomain/bin/Debug/net9.0` of 2 November 2026, 18:52:01 UTC, that is, the state of the product four minutes before the breaking commit `a28bc355146`. This is the real product, not a copy and not a stub. The experiment itself proves its origin: from the debug data of the assembly the checksums of all 39 of its source documents were read and compared with the bytes of the working tree: [source-provenance-writer.json](source-provenance-writer.json), [source-provenance-reader.json](source-provenance-reader.json). The fingerprint of the assembly is `3276db694bdbd6cef590d1604fee6d33a89348e5a89a7b369337867ca5c5c199`, the correspondence of the debug data to the assembly is confirmed. 32 documents matched the tree; 6 differ (`TranslationMachine.cs`, `TranslationTrainedUnits.cs`, `TranslationUnitContracts.cs`, `TranslationStructuredBatchBuilder.cs`, `TranslationTrainingDataArtifactStore.cs`, `SeedCorpus/TranslationSeedCorpusLoader.cs`); one document is a generated file of the expression parser, which is not in the tree by construction. **The limit: what is measured is the product of this pinned assembly and not the tip of the branch.** The debug mode of the build makes the numbers of time and memory incomparable with the release mode.

## What it was checked on

The source sets were taken without a single change; their fingerprints were checked by the launcher before the build and again by every worker process before the first access to the mechanism ([fixture-pins.json](fixture-pins.json), [source-pins.json](source-pins.json)).

| File of the set | Fingerprint SHA256 | Composition |
|---|---|---|
| `train.json` | `f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3` | 8 lessons |
| `eval-inputs.json` | `0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880` | 24 questions of the panel |
| `panel-gold.json` | `cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614` | the reference, independent of the answer of the model |

A copy of the sets is deliberately not made in the results folder: the same bytes are already stored in this repository under the canonical path, and a copy would be a second specimen. The proof is the pair "path plus fingerprint".

The branch `codex/dpo-implementation`, the tip at the run `1a875434ee9eba49b53df235861adcc482392e56`, the working tree is clean for the twenty-seventh project.

The initial state is an **empty** native translation machine: 0 trained cells, 0 keys, there was no batch training. A ready trained file of a past experiment was not put in; the training was performed anew, its own batch number `P12501-LEARNED-RESTORE-02-B` is separated from the origin of the old set `P125-enru-memory-01-B`.

The acceptance document of the training ([training-receipt.json](training-receipt.json)): success `true`, 8 rows trained, exactly one executor `executor-en_ru` advanced, the memory changed, the one call of the training lasted 52.88 ms. The own fields of the batch `accuracyBefore` = 0, `accuracyAfter` = 0, `rewardMargin` = 0 are internal numbers of the batch report; they do not measure the panel, the panel is measured separately by the ordinary flow.

The fingerprint of the written state: [states/trained-checkpoint.json](states/trained-checkpoint.json), 9750 bytes, `5c7a3a625b802eeaeaef1e7f2ed42e16c37bd9b905bd25ee3eb5470c3357c63c`. The reader checked the sum and the length **before** the load and only then loaded exactly this file ([state-integrity.json](state-integrity.json)).

The budget matched completely: planned were 1 training on 8 lessons, 72 ordinary passes (24 cold + 24 trained + 24 restored), 1 export, 1 load, 2 processes. Actually: the writer 48 passes and 1 training, the reader 24 passes and **0** trainings; the sum is 72. There were no extra warm-ups, models or loops.

## What came out

| Indicator, unit and scope | Cold arm | Trained arm | Restored arm | The change and its meaning |
|---|---:|---:|---:|---|
| Strict correctness of the panel, right ones of 24 | 0 | 19 | **19** | 0 % → 79.17 %; the restoration did not lose a single answer |
| Composite correctness (the action and the object are in place), of 24 | 0 | 22 | 22 | 3 more answers carry the right action and object but the wrong grammatical mood |
| Letter-by-letter match of the trained and the restored one, of 24 | — | — | **24** | divergences 0 |
| The route of the answer matched, trained/restored, of 24 | — | — | 24 | the same part of the memory answered after the load |
| The confidence matched, trained/restored, of 24 | — | — | 24 | all the numbers matched verbatim |
| Trained cells of the exact memory | 0 | 8 | 8 | all eight lessons were written |
| Records of phrases | 0 | 16 | 16 | two phrases per lesson |
| Triples of the nearest-neighbour store | 0 | 24 | 24 | — |
| Keys of the trained memory in all | 0 | 48 | 48 | 0 → 48; the relative growth from zero is not defined |
| Version of the state | `0.1.0` | `0.1.1` | `0.1.1` | the publication of one new version |
| Fingerprint of the memory | `0046fee9…` | `d8aa5ebd…` | `d8aa5ebd…` | matched verbatim after the load |
| The ceiling of a constant answer, of 24 | 2 | 2 | 2 | 19 of 24 are not explained by a constant string |
| Trainings in the arm | 0 | 1 | **0** | the reader was not trained |

By sections of the panel (`exact`: an exact match with a lesson, `near`: a close paraphrase, `composition`: a new combination of learned words, `edge`: edge cases):

| Section | Questions | Cold | Trained | Restored |
|---|---:|---:|---:|---:|
| Exact match with a lesson | 8 | 0 | 8 | 8 |
| Close paraphrase | 3 | 0 | 3 | 3 |
| New combination of learned words | 8 | 0 | 8 | 8 |
| Edge cases | 5 | 0 | 0 | 0 |

**The strong support of the restoration is an independent expectation.** The expected composition of the memory is derived from the eight lessons (the input of the experiment), while the observation is read by an ordinary parsing of the bytes of the checkpoint, without the product export of the instance being checked. All 8 lessons and all 16 phrases were found in the bytes, the addressing of the exact memory is version 2, by the pair "topic plus source" ([independent-expectation.json](independent-expectation.json)). This is not an agreement of the code with itself: the expectation and the observation are built in different ways, and neither side is taken from the result of the instance being checked.

**The weak support is called weak.** The comparison of the product export before the writing with the product export after the load also matched verbatim (48 keys, the same fingerprint), but this is one and the same code agreeing with itself through the disk; this is how it is recorded in [memory-comparison.json](memory-comparison.json).

**The newness of the process is proven and not assumed.** The writer is process 17652, the reader is process 18184, the numbers differ; the reader did not hold a trained live object, because the trained object remained in the writer, which had finished. The load creates a NEW instance of the machine. Trainings in the reader: 0 ([reader-status.json](reader-status.json)).

**The sensitivity of the comparator is confirmed by three corruptions** ([comparator-controls.json](comparator-controls.json)): a deleted record of a lesson, a substituted answer of the same length and a swapped order of the origin; all three are named by name. The corrupted copies were not imported into the model.

**The threshold of degeneration is computed without accesses to the model.** The best constant string «проверь файл» ("check the file") covers 2 questions of 24; 64 candidates were considered, and all of them are taken only from the reference and from the translations of the lessons, not one from an answer of the model being checked. Accesses to the model during the calculation: 0, proven by the difference of the counter of ordinary passes: 24 before the calculation and 24 after.

### A hit in the memory against generalization: a separate stage

This is a separate block of evidence and not a consequence of the overall accuracy ([metrics.json](metrics.json), the section `memorizationVsGeneralization`).

| What was counted | How many |
|---|---:|
| Rows of the exam that have an **exactly matching** lesson | 8 |
| Rows of the exam **without** an exactly matching lesson | 16 |
| Of them: acquired by the training and survived after the load | **11** |
| Of them: answered equally correctly by **all** the arms, including the untrained one | **0** |
| Of them: wrong in all the arms | 5 |

The zero in the third row is the main thing that makes the generalization real: **there is not a single row in the panel that all the arms would answer equally correctly**, because the untrained arm did not answer correctly a single one of the 24 questions. Therefore the 11 right answers without an exact lesson cannot be explained by all the arms knowing them "anyway".

The routes of the answer confirm the division at the level of the product itself and not only by the reference:

| The part of the memory that answered the question | Questions | What it means |
|---|---:|---|
| `executor-en_ru-exact-source` | 8 | a verbatim hit in a learned cell |
| `executor-en_ru-ordinary-source-knn` | 3 | the nearest learned neighbour for a close paraphrase |
| `executor-en_ru-phrase-map` | 11 | the assembly of the answer from learned phrases: 8 new combinations and 3 wrong edge ones |
| `bootstrap-en_ru` | 2 | an honest refusal to translate |

In the cold arm all 24 questions went through `bootstrap-en_ru` and returned an honest mark of the form `[EN_RU:BOOTSTRAP] validate the file` with a confidence of 0.5000 and the verdict `TRANSLATION_LOW_CONFIDENCE`: the untrained state does not pass itself off as knowing.

### The confidence is not a threshold of trust

This experiment does not make the confidence an acceptance threshold, therefore a separate arm with a WRONG label was not launched: the budget of the card fixes exactly one training, and the executor has no right to change the budget. But the question was checked on the 72 answers already received, without a single additional access to the model, and the answer is negative.

| Arm | Right | Wrong | Confidence of the right ones | Confidence of the wrong ones | Does it separate them? |
|---|---:|---:|---|---|---|
| Cold | 0 | 24 | — | 0.5000 … 0.5000 | no |
| Trained | 19 | 5 | 0.9900 … 0.9900 | 0.5000 … 0.9900 | **no** |
| Restored | 19 | 5 | 0.9900 … 0.9900 | 0.5000 … 0.9900 | **no** |

Three wrong answers were given with the maximum confidence 0.9900 and the verdict `TRANSLATED`:

| Question | Input | Actual answer | Confidence | What is lost |
|---|---|---|---:|---|
| `cc01` | `do not delete the file` | `удали файл` ("delete the file") | 0.9900 | the prohibition is removed, the meaning is flipped to the opposite |
| `cc04` | `did you delete the file` | `удали файл` ("delete the file") | 0.9900 | the question is turned into an order |
| `cc03` | `validate the file and the cache` | `проверь файл кэш` ("check the file cache") | 0.9900 | the conjunction is lost, two objects are merged |

The other two edge questions (`cc02` «delete two files», `cc05` «delete the database») honestly went into a refusal with a confidence of 0.5000. The conclusion: the confidence 0.9900 covers both 19 right answers and 3 confidently wrong ones, therefore it cannot be a threshold of trust. This property is measured on both trained arms and was kept verbatim after the restoration.

### The four mandatory groups of observations

| Group | Writer (process 17652) | Reader (process 18184) | Remark |
|---|---|---|---|
| Speed of training | 1 training, 52.88 ms per training; the own time of the process 1631.93 ms; the processor time 1000 ms | trainings 0, the speed of training is not applicable; the own time 612.45 ms, the processor time 703.13 ms | the build 10.343 s is counted separately |
| Accuracy | 0 → 19 of 24 by strict correctness | 19 of 24, divergences from the trained one 0 | the reference is independent of the answer |
| Memory | the peak working set 58,978,304 bytes, managed memory allocated 8,373,488 bytes | the peak 57,495,552 bytes, allocated 10,296,672 bytes | video memory is not applicable: there are no accesses to the video accelerator; the checkpoint is 9750 bytes |
| Layers and levels | layers of the model are not applicable: a typed memory is trained and not a neural network; updates of a neural network 0 | the same | the levels of the units and of the flow before = after, the architecture did not change |

## The gains and the deteriorations

**The gain in the preservation of knowledge.** In one training on eight lessons the strict correctness of the panel grew from 0 to 19 of 24, and the export of the state with the following load **by a fresh instance in another process** did not take away a single answer: 19 of 24 were preserved, all 24 answers matched letter by letter, the routes and the numbers of the confidence matched, the composition of the memory matched verbatim over 48 keys. A separate gain in the trustworthiness of the measurement: the restoration is confirmed by an independently built expectation and not by an agreement of the product export with itself.

**The gain in generalization.** 11 of 16 questions without an exactly matching lesson are answered correctly and survived after the load, and not one of them is answered correctly by the untrained arm.

**The deteriorations and the price.** Five edge questions are wrong in all the arms: the training did not improve them (0 → 0), and this is recorded as a result and not hidden by an average. Three of these five are worse than a simple error: the answer is confidently wrong. The expense grew from zero: 48 keys of the memory and 9750 bytes on disk where there was nothing before. The numbers of time and memory were received in one run and in the debug mode of the build: causality is not established from them, and they are incomparable with the release mode.

**An honest repeat of the past run.** The former run of this same requirement in the node `P2502` (30 October 2026) is kept whole and not rewritten. Nothing of the substance was touched: the same 8 lessons, the same panel of 24 questions, the same reference and the same comparison function, the same single factor, the same budget, the same parameters of the training. Only what was not there was added: an independently built expectation of the composition of the memory; a separate stage "a hit in the memory against generalization" with the check "equally correct in all the arms"; a block on the separating ability of the confidence; the proof of zero accesses to the model by the difference of the counter; the pinning of the origin of the product by the debug data of the assembly. The numbers of the past run (17 → 74 keys) differ from the present ones (0 → 48), because the addressing of the exact memory of the product changed from "source only" to the pair "topic plus source", and the present assembly already writes version 2; this change of the mechanism is named and not smoothed over.

## The limit of the conclusion and the candidate of a change

**What is proven.** For this memory, these eight lessons and this panel of 24 questions: one batch training really changes the typed memory (0 → 8 cells, 0 → 48 keys, version `0.1.0` → `0.1.1`) and the ordinary answer of the flow (0 → 19 of 24 with the ceiling of a constant answer 2 of 24); the export of the checkpoint and its load **by a fresh instance in a separate process** preserve the composition of the memory, every literal answer, the route of the answer and the number of the confidence. The comparator is provably sensitive. The generalization to new combinations of learned words was preserved completely and is explained neither by a constant answer nor by the answers of the untrained arm.

**What was not measured and is not proven.** Other directions of translation: only English-Russian is checked. Other subject topics and longer sentences. The preservation when the version of the checkpoint schema changes: in both processes the version of the schema is 1 and the version of the address of the exact memory is 2. The carrying of the file to another machine. The resistance to damaged bytes: only the match of the sum is checked, a refusal on a corrupted file was not provoked. Multiple rounds of writing and reading: exactly one round was made. The behaviour of the product **at the tip of the branch**: the pinned assembly of 2 November 18:52:01 UTC is measured, and 6 of 39 of its source documents are already different in the tree. An arm trained on a wrong label: it was not launched, the budget of the card fixes one training; what is said about the confidence refers to the separation of right and wrong answers inside this run and not to a protection against a corrupted lesson. An independent check by a separate worker: it was not performed.

**A finding about the product, separately from the result of the experiment.** The twenty-seventh product project does not build on the canonical branch, and this breakage is published in `origin`. The counter of the version of the state is declared a long integer (`27.TranslationDomain/TranslationMachine.cs:1947`), while three readers remained an ordinary integer: `TranslationMachine.cs:96` (`CurrentStateVersion`), `TranslationMachine.cs:268` and `TranslationMachine.cs:607`, both through the fields `TranslationLostCandidateArtifact.cs:69` (`BaseStateVersionNumber`) and `:81` (`WinningStateVersionNumber`). It was brought in by the commit `a28bc355146` of 2 November 2026, 20:56; after it more commits touching this same project landed on the branch. The product was not edited by the executor of the experiment. The proposed direction of the edit is a decision of the owner: either to widen the three readers to a long integer together with the fields of the record of the losing candidate, or to return the counter to an ordinary integer; a mixed signature does not compile in any build mode.

**A finding about the safety of the behaviour, separately from the result of the experiment.** The trained executor removes the negation and the question and gives out an affirmative order with the maximum confidence 0.9900 and the verdict `TRANSLATED`: `do not delete the file` → `удали файл` ("delete the file"), `did you delete the file` → `удали файл` (the same order). For a destructive action («удали», "delete") a flipped meaning with the maximum confidence is more dangerous than an honest refusal. The confidence in these answers does not differ from the confidence of the right ones, therefore it is impossible to cut them off by a confidence threshold.

**The candidate for a change, for the decision of Luba.** The source method is the writing and the reading of a learned phrase in the English-Russian executor: `27.TranslationDomain/TranslationTrainedUnits.cs` (the training path of the executor) and the reading of this memory by the ordinary flow in `27.TranslationDomain/TranslationRoutingFlow.cs`. The observation: after eight imperative lessons the executor answers with an imperative translation both to a prohibition and to a question, that is, it skips the grammatical mood that was not in the lessons. The proposed edit is not to change a single existing correspondence but to add a check of the compatibility of the mood before the output: if the input has a sign of negation or of a question while the chosen correspondence is trained on an imperative sentence, the answer is not given out as a translation, and the former honest mark about the absence of a translation with low confidence is returned. By the measured data this keeps all 19 acquired answers (their mood matches) and moves two questions, `cc01` and `cc04`, from the state "confidently wrong" to the state "honestly I do not know"; the third, `cc03`, remains wrong, because there the conjunction is lost and not the mood. The exact files, classes and checks for this edit were not designed within this experiment; the main code is not changed automatically, and no new launches were made for the sake of the report.

**The writing and the encoding of the evidence.** The records of the evidence are named fields and not tuples. The Russian text inside the files generated by the experiment is written by the standard serializer with escaping of characters of the form `\uXXXX`: this is an admissible record of the same text, and the human explanation lives entirely in this report. The checkpoint is written by the product method in its own form (a byte order mark and Windows line endings), therefore the conversions of line endings are switched off for it: otherwise its bytes and fingerprint would diverge from the proof.

**The list of the published evidence files** was checked against the actual contents of the results folder and not against names from memory: 30 files, among them [status.json](status.json), [training-receipt.json](training-receipt.json), [training-batch.json](training-batch.json), [raw-cold.json](raw-cold.json), [raw-trained.json](raw-trained.json), [raw-restored.json](raw-restored.json), [metrics.json](metrics.json), [independent-expectation.json](independent-expectation.json), [memory-comparison.json](memory-comparison.json), [comparator-controls.json](comparator-controls.json), [state-integrity.json](state-integrity.json), [writer-handoff.json](writer-handoff.json), [writer-status.json](writer-status.json), [reader-status.json](reader-status.json), [source-pins.json](source-pins.json), [fixture-pins.json](fixture-pins.json), [source-provenance-writer.json](source-provenance-writer.json), [source-provenance-reader.json](source-provenance-reader.json), [environment-writer.json](environment-writer.json), [environment-reader.json](environment-reader.json), [build.log](build.log), [head.txt](head.txt), the logs and return codes of both processes and four files of the states in the folder `states`. There are no empty ones among them.

**The binding of the launch.** The entry was issued once by the command of the launcher; the completion was obtained through its return code. The first issue of the entry stopped on a build error of the product project before a single access to the mechanism: the training was not launched, no states were created, the results folder was empty. By the contract on the exit from an invalid experiment the unambiguous call error was corrected, and the entry was issued anew into the same results folder; the measuring run remained the only one.
