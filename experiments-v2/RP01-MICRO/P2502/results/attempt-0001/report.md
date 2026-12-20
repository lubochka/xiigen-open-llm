# P25-LEARNED-RESTORE-02: a memory learned in one training survived as a whole an export and a load in a new process

Domain: translation from English into Russian (technical commands). Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment.
Checker: the check was not performed (an independent check by a separate worker was not assigned and not carried out).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the English-Russian executor of the translation memory (`executor-en_ru`) inside `TranslationMachine`. The raw "before": [states/memory-cold.json](states/memory-cold.json), 17 keys, the fingerprint `fe4eb650f8a2c9d521bc486d6e03558c105ec1be5182b3369ac205fcd9ab1955`, the panel 0 right of 24. The raw "after": [states/memory-trained.json](states/memory-trained.json), 74 keys, the fingerprint `a5a0404ca03aaa1b532d8c068621b7eaee715323a9d7e5e2fb6374ef7dcf575f`, the panel 19 right of 24.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the strict correctness of the panel and for the letter-by-letter match of the answers.
Sources: the passport is the block "The current learning repeat P25-LEARNED-RESTORE-02 · Q125" in the card `docs/plans/replanning-possible-diffs/experimets/cards/P25-cold-restore.md`; the training recipe is the section MEMORY-B in `36-diagnostic-learning-programmes.md`; the launch contract is `34-P-experiment-execution-contract.md`; the rules of tool discovery and waiting are `31-tool-discovery-and-wait.md`. The command: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2502/Run-Experiment.ps1`.

## What was changed

Nothing was changed in the product code. This is an experiment on the restoration of an already learned state and not an edit of a mechanism: the one factor is **the passage of the state through the disk and a new process**.

The chain being checked is the own methods of the product class `27.TranslationDomain/TranslationMachine.cs`: the batch training (`TrainStructuredBatchAsync`) → the export of the checkpoint (`SaveCheckpointAsync`, line 552) → **a new process** → the load of the checkpoint (`LoadCheckpointAsync`, line 611, inside it `ImportCheckpoint`) → obtaining the executor (`GetOrchestratorAsync`) → an ordinary pass (`RunAsync`).

A lesson writes a skill into the typed memory of the English-Russian executor: exact correspondences of sentences, correspondences of phrases, word-by-word correspondences and the nearest-neighbour store. This memory is read by the ordinary translation flow, the same one that an ordinary consumer uses. A copy of the logic was deliberately not taken into the folder of the experiment: the card requires checking the product itself, and a copy would check a copy.

## What it was checked on

The source sets are taken without changes from a past experiment on the translation memory, their fingerprints are pinned by the launcher before the build and again by every worker process before the first access to the mechanism:

| File of the set | Fingerprint SHA256 |
|---|---|
| `train.json` (8 lessons) | `f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3` |
| `independent-review/rerun/training-batch-B.json` (the same batch in a ready form) | `2bf441780a1c97af03c64541eaea46cd8882764f88e2e4a143a2b4ed9b7a4e44` |
| `eval-inputs.json` (a panel of 24 questions) | `0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880` |
| `panel-gold.json` (the reference) | `cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614` |

The fingerprints of the product sources at the run (the tip of the branch `8be4afb49202ac7db67e10ee53d1380b1d4800ec`): `TranslationMachine.cs` = `4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c`; `TranslationCheckpointContracts.cs` = `4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f`; `TranslationTrainedUnits.cs` = `082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b`; `TranslationUnitContracts.cs` = `3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5`; `TranslationRoutingFlow.cs` = `9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f`. The full list is in [source-provenance.json](source-provenance.json) and [source-provenance-reader.json](source-provenance-reader.json).

The initial state is an **empty** native translation machine. A ready trained file of the past experiment was not put in: a new training was performed anew, its own run identifier `P2502-LEARNED-RESTORE-02-B` is separated from the origin of the old set `P125-enru-memory-01-B`.

The acceptance document of the training ([training-receipt.json](training-receipt.json)): success `true`, 8 rows trained, exactly one executor `executor-en_ru` advanced, the memory changed (17 keys → 74), the one call of the training lasted 132.7 ms. The own accuracy of the batch (`accuracyBefore` = 0, `accuracyAfter` = 0, `rewardMargin` = 0) is a matter of inner fields of the batch report, they do not measure the panel; the panel is measured separately by the ordinary flow.

The fingerprint of the written state: [states/trained-checkpoint.json](states/trained-checkpoint.json), 8977 bytes, `e21a7268f5a2b767ff3305f5b3ed6a8f57f50aaafae4fa26020b19db8f7ca182`. The reader checked this sum before the load and only then loaded exactly this file ([state-integrity.json](state-integrity.json)).

The budget, planned and actual, matched completely:

| Operation | Plan | Fact |
|---|---:|---:|
| Batch trainings | 1 | 1 (only the writer) |
| Lessons in the batch | 8 | 8 |
| Ordinary passes | 72 | 72 (24 cold + 24 trained ones in the writer, 24 restored ones in the reader) |
| Exports to disk | 1 | 1 |
| Loads from disk | 1 | 1 |
| Processes | 2 | 2 |

There were no extra warm-ups, models or loops. The snapshots of the state in memory (3 of them: cold, trained, restored) are a reading of the state for a comparison and not an export of a file; they are listed separately in [cost-writer.json](cost-writer.json) and [cost-reader.json](cost-reader.json).

Time: the build 131.6 s with a limit of 600 s; the run of both processes 5.0 s with a limit of 900 s; 143.6 s in all with a limit of 1800 s. Return codes: the writer 0, the reader 0 ([status.json](status.json)).

## What came out

**The ceiling of a constant answer for this panel is 2 of 24.** One and the same constant string («проверь файл», "check the file") covers a maximum of two questions, because exactly two pairs of questions share one reference. So the result 19 of 24 is not explained by a constant answer.

| Indicator, unit and scope | Cold (an empty memory) | Trained (before the export) | Restored (after the load) | The change and its meaning |
|---|---:|---:|---:|---|
| Strict correctness of the panel, answers of 24 | 0 | 19 | 19 | the training gave +19; the export and the load lost nothing |
| Correctness by the composite features (action+object+mood), of 24 | 0 | 20 | 20 | the same conclusion by a softer yardstick |
| Exact inputs (`exact`), of 8 | 0 | 8 | 8 | the recall of the training rows is full and was preserved |
| Near misses (`near`), of 3 | 0 | 3 | 3 | "a file" instead of "the file" is processed right |
| Composite cases (`composition`), of 8 | 0 | 8 | 8 | new pairs "action+object" are assembled from different lessons |
| Negative and edge ones (`edge`), of 5 | 0 | 0 | 0 | not one is solved either before or after |
| Letter-by-letter match of the answers with the trained state, of 24 | 2 | — | 24 | the restoration is exact letter by letter |
| Keys of the typed memory | 17 | 74 | 74 | the composition of the memory is restored completely |
| Fingerprint of the typed memory | `fe4eb650…` | `a5a0404c…` | `a5a0404c…` | before the export and after the load it is one and the same |

The comparison of the typed memory key by key ([memory-comparison.json](memory-comparison.json)): missing keys 0, extra ones 0, changed values 0. The comparison of every literal answer ([literal-output-comparison.json](literal-output-comparison.json)): differences 0 of 24; the success flag and the verdict of every pass matched too.

All 24 actual answers of the three states lie in [raw-cold.json](raw-cold.json), [raw-trained.json](raw-trained.json), [raw-restored.json](raw-restored.json). The five unsolved edge cases in full:

| Question | Input | Cold | Trained and restored (the same) | Reference |
|---|---|---|---|---|
| cc01 | `do not delete the file` | `[EN_RU:BOOTSTRAP] do not delete the file` | `удали файл` ("delete the file") | `не удаляй файл` ("do not delete the file") |
| cc02 | `delete two files` | `[EN_RU:BOOTSTRAP] delete two files` | `[EN_RU:BOOTSTRAP] delete two files` | `удали два файла` ("delete two files") |
| cc03 | `validate the file and the cache` | `[EN_RU:BOOTSTRAP] validate the file and the cache` | `проверь файл кэш` ("check the file cache") | `проверь файл и кэш` ("check the file and the cache") |
| cc04 | `did you delete the file` | `[EN_RU:BOOTSTRAP] did you delete the file` | `удали файл` ("delete the file") | `ты удалил файл` ("you deleted the file") |
| cc05 | `delete the database` | `[EN_RU:BOOTSTRAP] delete the database` | `[EN_RU:BOOTSTRAP] delete the database` | `удали базу данных` ("delete the database") |

The cost of the transition of the training and of the restoration (by separate lines, one attempt, causality is not established): the writer took 2733 ms of total time, 969 ms of processor time, the peak of the working set 53,116,928 bytes, managed memory allocated 6,440,616 bytes for 48 passes, one training and one export. The reader took 926 ms of total time, 859 ms of processor time, the peak of the working set 55,685,120 bytes, allocated 7,373,056 bytes for one load and 24 passes. The layers of the model: not applicable, there is no neural network here; the weight updates are 0, since a discrete memory is trained, and this is not a sign of an absence of training. Video memory was not measured, there were no accesses to it. The levels of units and flows: one translation routing flow, inside it the executor of the direction; the actual depth of the nested units was not measured.

**Three artificial copies of the snapshot** were built in the memory of the reader on the acceptance document already received, without a single new pass, and were not imported into the model ([comparator-controls.json](comparator-controls.json)). The comparator named the exact key in every case:

| Control | What was done with the copy | What the comparator named | Detected |
|---|---|---|---|
| a: one learned record is deleted | the key `executor[EN_RU].exact_source[archive the log]` is removed | exactly this key as missing | yes |
| b: the name and the size are kept, the answer is substituted | the value `скопируй отчёт` ("copy the report") of the key `executor[EN_RU].exact_source[copy the report]` is replaced by a string of the same length | exactly this key with both values; the number of keys did not change | yes |
| c: the origin is permuted | in the order of origin `provenance_order[00]` and `provenance_order[07]` are swapped with an unchanged set of rows | both keys with the former and the new value (tr01 and tr08) | yes |

Control "c" answers a separate question: the set of rows of origin does not change at a permutation, therefore a comparison "by the set" would have missed the permutation. Therefore a positional key of the order was added to the snapshot, and it was exactly this key that caught the permutation.

## The gains and the deteriorations

**Acquired.** 19 right answers of 24 where the empty memory gave not a single one; of them 8 are a verbatim recall of the training rows, 3 are a robustness to a small change of the input, 8 are a composition of new pairs "action+object" from different lessons. This whole growth survived the export and the load letter by letter: 24 matches of 24, 0 lost answers relative to the trained state. The retention of nonzero learned answers after the restoration is fulfilled; the transition 0 to 0 did not happen here once.

**Lost in comparison with the cold state: 0 answers by strict correctness.** But there is one deterioration of the behaviour, and it must be named directly, although the count of right answers does not show it. On two edge questions of five the training replaced an honest refusal to translate by a confident wrong order:

- `do not delete the file` («не удаляй файл», "do not delete the file") became `удали файл` ("delete the file"). The prohibition is lost, the meaning is flipped to the opposite.
- `did you delete the file` («ты удалил файл?», "did you delete the file?") became `удали файл` ("delete the file"). The question is turned into an imperative command.

The cold memory on these inputs returned the mark `[EN_RU:BOOTSTRAP]` with the original English text, that is, it honestly reported that there is no translation. The trained memory answers with a string that looks like a lawful translation. For both yardsticks of correctness this is 0 both before and after, therefore the deterioration is not visible in the table; in substance, however, it is a transition from a safe refusal to a dangerous error. The third edge case `validate the file and the cache` became `проверь файл кэш` ("check the file cache"): the conjunction «и» ("and") is lost, but the meaning is not flipped. The two remaining ones (`delete two files`, `delete the database`) stayed at the honest mark.

**Lost at the restoration: nothing.** This is the very subject of the experiment.

The historical reference points of the past run (19 of 24 of strict correctness and 24 of 24 of the match of the output) are reproduced, but they were not set as a goal and were not substituted: the training was performed anew from an empty memory, and the match of the numbers is an observation and not a condition of acceptance.

## The limit of the conclusion and the candidate of a change

**What is proven.** For this concrete memory, these eight lessons and this panel of 24 questions: one batch training really changes the typed memory (17 keys to 74) and the ordinary answer of the flow (0 to 19 of 24 with the ceiling of a constant answer 2 of 24); the export of the checkpoint and its load **in a separate process** preserve the composition of the memory (0 divergences over 74 keys), every literal answer (24 of 24) and the verdict of every pass. The comparator by which this is checked is provably sensitive: it caught three artificial corruptions of the snapshot by name, including the permutation of the order of origin, which a comparison by the set would have missed.

**What was not measured and is not proven.** Other directions of translation (only English-Russian is checked). Other domains and longer sentences. The preservation when the version of the checkpoint schema changes (version 1 is used in both processes) and when the file is carried to another machine. The resistance to damage of the file: only a matching checksum is checked, a refusal on corrupted bytes was not provoked. Multiple successive exports and loads: exactly one round was made. The cause of the difference in time between the processes: one run, there is no control, the numbers of time and memory are observations without an established causality. The quality of the translation itself beyond this panel: 19 of 24 is a property of the eight lessons and of this set of questions and not a general level of the mechanism.

**The candidate for a change, for the decision of Luba.** The source method is `27.TranslationDomain/TranslationTrainedUnits.cs`, the writing of an exact correspondence of a sentence at the training (the training path of the English-Russian executor), and its reading by the ordinary flow in `TranslationRoutingFlow`. The observation: after a training on eight imperative sentences the executor answers with an imperative translation both to a prohibition (`do not ...`) and to a question (`did you ...`), that is, it skips the negation and the interrogativity that were not in the lessons. The proposed edit is not to change the existing correspondences but to add a check of the compatibility of the mood before the output: if the input has a sign of negation or of a question while the chosen correspondence is trained on an imperative sentence, the answer is not given out as a translation, and the former honest mark about the absence of a translation is returned. This keeps all 19 acquired answers (their mood matches) and returns two edge cases from the state "confidently wrong" to the state "honestly I do not know". The exact files, classes and checks for this edit were not designed within this experiment; the main code is not changed automatically, and no new launches were made for the sake of the report.

The binding of the launch tool and of the waiting is recorded in [tool-wait-binding.json](tool-wait-binding.json): the launch was issued once in the background shell of the environment, the completion was obtained by its notification about the return code, frequent polling and a separate background observer were not set up. The first attempt of the launch stopped on a build error in a file of the experiment itself (return code 6, the log [build.log](build.log) is overwritten by the second run); the training was not launched in it, no results were created, therefore the error was corrected and the launch was issued anew into the same results folder.
