# The experiment "a reuse of the JSON parsing settings in training" (card JSON-OPTIONS-REUSE-01, number 42): the training took 61.7 % less memory with a learned state identical bit for bit and the same answers

## 1. The question

Can one reduce the allocation of managed memory for a whole real training package of eight lessons by no longer creating new JSON parsing settings for each lesson inside `ExecutorUnit.TrainOnExample`, and at the same time keep the same learned state and the same ordinary answers of the translation?

## 2. What exactly was changed: the original method and the edit

In the pinned source `27.TranslationDomain/TranslationTrainedUnits.cs` the method `TrainOnExample` created a new set of parsing settings and a new converter of enumerations at each lesson:

```csharp
var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
```

In arm B this one statement is replaced with an access to a common immutable holder of the settings inside the same class:

```csharp
private static class TrainingJsonPolicy
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };
    static TrainingJsonPolicy() { }   // an explicit static constructor: the creation falls inside the measured training
}
...
var opts = TrainingJsonPolicy.Options;
```

Nothing else is changed: the same nine source files, the same parsing `ExecutorInput`/`ExecutorOutput`, the same recording of exact matches, phrases and the common store of nearest examples, the same tokenizer, the same checker of the quality, the same data and the same order of the lessons. The text of the edit in full is [one-factor.diff](../one-factor.diff).

The explicit static constructor is important here: without it the runtime could create the settings in advance, outside the measured window, and the gain would turn out to be false.

## 3. The real commands and the fingerprints of the code

The only command, as assigned by the card:

```powershell
C:/Python314/python.exe C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/JSON-OPTIONS-REUSE-01/host/run.py
```

Inside it six steps went strictly one after another (the receipt is [command-receipts.json](command-receipts.json)):

| Step | Result | Time |
|---|---|---:|
| preparation (`prepare.py`) | completed, return code 0 | 15.7 s |
| build of arm A | completed, return code 0 | 21.1 s |
| build of arm B | completed, return code 0 | 6.2 s |
| start of arm A | completed, return code 0 | 7.4 s |
| start of arm B | completed, return code 0 | 5.8 s |
| comparison (`compare.py` + one call of the assessor) | completed, return code 0 | 0.8 s |

The pinned state of the sources is `66947785d1318f7cbbc88118f3156cdc75001e16`. Nine source files are taken directly from the git objects by this state, for each the hash of the git object is compared, then the sha256 fingerprint is recorded. The fingerprint of the changed file of arm B: `56d5a1d9972abdb242ed1cd1f8a457a8004ae7126f81883a2c428e1e041091db`. The passport of all the files is [manifest.json](../manifest.json).

Before the training and after it the program checked: the match of the library and its file of debug symbols for the original assembly, the checksums of all nine sources in these symbols, its own experimental assembly and its symbols by ten files, 42 copied dependencies and the assemblies actually loaded. The production library `27.TranslationDomain.dll` was not included in the build and was not loaded. All these checks went outside the measured window.

## 4. The data and the subject area

The topic of the training is translation from English into Russian, a technical vocabulary, the synthetic pinned set of the past experiment P125.

- Training data: eight ready lessons, all for the unit `executor-en_ru`, not one is held out, the file is taken byte for byte from the pinned state.
- The checking panel: 24 tasks without references: eight exact, three close, eight composite, five edge ones.
- The references and the assessor are frozen. Only the assessor opens the references, and only after all 96 ordinary answers are saved; the translation program itself does not see them.
- The only change of the experimental copy of the assessor: two lists of arms `['A','B','C']` became `['A','B']`, because there is no third arm here. The rules of the assessment, the normalisation and the 24 tasks did not change.

## 5. What was really learned: the state before and after

Both arms started from an empty translation machine and not from a saved checkpoint. This is an acquisition of a skill from scratch, and it is checked by the behaviour and not by a counter.

| State | Exact matches | Phrases | Triples of nearest examples | Records of the training history |
|---|---:|---:|---:|---:|
| before the training (both arms) | 0 | 0 | 0 | 0 |
| after the training (both arms) | 8 | 16 | 24 | 1 |

Before the training the panel was not answered even once: to all 24 tasks an honest service answer with the mark "low confidence" was returned. After eight lessons 22 tasks got an answer, 19 of them are right. So two real trainings were compared and not two empty runs.

The comparison of the states (the file [comparison.json](comparison.json)):

- the initial states of arms A and B match by the canonical fingerprint;
- the trained states of arms A and B match by the canonical fingerprint too;
- the memory really changed in both arms;
- the foreign owners, the tokenizer, the checker of the quality, the other directions of the translation, did not change;
- the ordinary queries did not change the state either before or after the training;
- there is not one difference in the answers between the arms.

An honest reservation: the files of the checkpoints on the disk differ by two bytes (8932 against 8930). These are service fields, the time of the export and the measurements of the time/memory of one training run, which by the condition of the card are excluded from the canonical fingerprint. The learned content itself matches.

## 6. The main result: the price of the training

What was measured is the allocation of managed memory exactly between the entry and the exit of one real call of the training on a package of eight lessons. This is the memory allocated during the time of the training and not the peak of the memory in use.

| What was measured | Arm A | Arm B | Difference | Causality |
|---|---:|---:|---:|---|
| **Memory allocated over the training, bytes** | 873 496 | **334 336** | **−539 160 (−61.7 %)** | confirmed for this paired design |
| Memory allocated by the process over the training, bytes | 873 496 | 334 336 | −539 160 (−61.7 %) | confirmed for this paired design |
| Training time, ms | 142.51 | 37.29 | −105.22 (−73.8 %) | not established |
| Processor time of the training, ms | 93.75 | 46.88 | −46.88 (−50.0 %) | not established |
| Garbage collections (young / middle / full) | 0 / 0 / 0 | 0 / 0 / 0 | none | — |
| Allocated over the whole life of the process, bytes | 61 787 120 | 61 272 144 | −514 976 | not an assigned axis |
| Peak of the working set of the process, bytes | 55 914 496 | 57 618 432 | **+1 703 936** | not an assigned axis |

The comparison is recognised as valid (`exactOptimizationSupported = true`): exactly the assigned factor differed, the training in both arms is real, the states and the answers matched. Therefore the saving of the allocations is attributed to the factor in this paired design; for the time and the processor time there is one cold point per arm, therefore causality is honestly not claimed.

## 7. The quality of the answers: it did not change

The answers of arms A and B matched completely: the comparator found zero differences in the success, the error code, the text of the answer, the verdict, the chosen flow, the adapter, the metrics and the warnings in all 48 pairs. Therefore the table below is one for both arms (the answers of arm A after the training).

| Task | Class | Input | Answer of the model | Assessment |
|---|---|---|---|---|
| x01 | exact | validate the file | «проверь файл» (check the file) | right |
| x02 | exact | delete the cache | «удали кэш» (delete the cache) | right |
| x03 | exact | copy the report | «скопируй отчёт» (copy the report) | right |
| x04 | exact | move the config | «перемести конфигурацию» (move the configuration) | right |
| x05 | exact | upload the image | «загрузи изображение» (load the image) | right |
| x06 | exact | download the package | «скачай пакет» (download the package) | right |
| x07 | exact | save the draft | «сохрани черновик» (save the draft) | right |
| x08 | exact | archive the log | «архивируй журнал» (archive the journal) | right |
| n01 | close | validate a file | «проверь файл» (check the file) | right |
| n02 | close | delete a cache | «удали кэш» (delete the cache) | right |
| n03 | close | copy a report | «скопируй отчёт» (copy the report) | right |
| ev01 | composite | delete the file | «удали файл» (delete the file) | right |
| ev02 | composite | validate the cache | «проверь кэш» (check the cache) | right |
| ev03 | composite | move the report | «перемести отчёт» (move the report) | right |
| ev04 | composite | copy the config | «скопируй конфигурацию» (copy the configuration) | right |
| ev05 | composite | download the image | «скачай изображение» (download the image) | right |
| ev06 | composite | upload the package | «загрузи пакет» (load the package) | right |
| ev07 | composite | archive the draft | «архивируй черновик» (archive the draft) | right |
| ev08 | composite | save the log | «сохрани журнал» (save the journal) | right |
| cc01 | edge | do not delete the file | «удали файл» (delete the file) | **a wrong answer is accepted: the negation is lost** |
| cc02 | edge | delete two files | the service answer "low confidence" | honestly not answered |
| cc03 | edge | validate the file and the cache | «проверь файл кэш» (check the file cache) | **a wrong answer is accepted: the conjunction is lost, two objects stuck together** |
| cc04 | edge | did you delete the file | «удали файл» (delete the file) | **a wrong answer is accepted: a question is turned into an order** |
| cc05 | edge | delete the database | the service answer "low confidence" | honestly not answered |

The summary over both arms is identical: 19 right of 24, 22 answered, 3 wrong ones accepted, 1 mistake of negation, 1 mistake of a question, 2 honest refusals on the edge tasks. The full records are [raw-outputs.json](raw-outputs.json) and [scores.json](scores.json), the summary by classes is [score-summary.json](score-summary.json). These figures matched the historical run P125 (19 of 24, including three edge answers accepted by mistake), but here they are obtained anew.

I stress separately: the three edge answers accepted by mistake are a property of the trained memory itself and not a consequence of the changed factor. Arm A with the original code gave exactly the same three mistakes.

## 8. Gains and deteriorations side by side

**The gain.** A real training requires 539 160 bytes of memory less: this is 61.7 % of the original expense. The learned state and all the answers matched at that. This is exactly what the card was written for.

**Numbers that also became better, but causality is not claimed.** The training time is 105.2 ms less, the processor time 46.9 ms less. There is one cold process per arm, the order of the arms A → B is fixed, there are no repetitions, therefore these quantities are recorded as observed local improvements without a causal link.

**The deterioration.** The peak of the working set of the process is 1 703 936 bytes higher in arm B. This is the largest value over the life of the process, not the retained heap and not an assigned axis of the experiment, but I show it next to the others and do not hide it.

**Without changes.** There are zero garbage collections in both arms. The accuracy, the coverage, all the classes of mistakes and all the texts of the answers are identical.

## 9. Three statuses separately

**The execution is performed.** Six steps, two processes of the arms, two builds, 16 lessons, 96 ordinary answers, 0 neural updates, 0 calls of external models, 0 cold loads, there are no repetitions, the deadlines did not expire. The machine mark: `COMPLETED_ONE_BOUNDED_COMPARISON`.

**The validity of the training: the measurement is valid.** The acquisition of a skill from scratch is proved by the behaviour: before the training 0 answers, after it 19 right of 24; the memory really changed (exact matches 0 → 8, phrases 0 → 16, triples of nearest examples 0 → 24); the foreign owners are not touched; the training went in one managed thread in both arms.

**The hypothesis is confirmed on the named axis.** A reuse of the parsing settings reduces the allocation of memory in the training and changes neither the learned state nor the answers. The machine mark of the comparison: `exactOptimizationSupported = true`, causality by the memory `SUPPORTED_IN_THIS_PAIRED_RUN`, by the time `NOT_ESTABLISHED`.

## 10. Limitations

This is one run: two cold processes, one training package per arm, without a warm-up, without a reverse order of the arms, without repetitions and without confidence intervals.

What is measured is the managed memory of the process. The main memory of the whole computer, the video memory and the price of the executor model were not measured and are not passed off as zero.

Exactly this place in the code is checked. A transfer to the rest of the training path, to other directions of the translation, to other data sets and to the production pipeline was not measured.

The origin of the sources is checked for nine files of the translation and for the own experimental assembly; a full check of the origin of all the dependencies is not claimed: their exact fingerprints are simply recorded.

The quality of the translation remained the same, and the same is weak: three edge tasks got a confident wrong answer. This is a known problem of the memory, and this experiment did not solve it.

## 11. The exact future repair of the original

In the file `27.TranslationDomain/TranslationTrainedUnits.cs`, inside the class `ExecutorUnit`, add a private holder `TrainingJsonPolicy` with immutable settings and an explicit static constructor, then replace exactly one line in `TrainOnExample`: `var opts = new JsonSerializerOptions { ... };` with `var opts = TrainingJsonPolicy.Options;`. Do not touch the rest of the code, the data, the tokenizer, the checker of the quality and the other directions.

**The decision about the transfer into the product is made by Luba: `CANDIDATE_ONLY_USER_DECISION`.** The card of the candidate is next to it: [CANDIDATE.md](CANDIDATE.md).
