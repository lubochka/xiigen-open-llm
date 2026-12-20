# P80-PRIMARY-01 (the subcase P80.1): the denominator of the indicator of the preservation of the markers of a language is corrected

The domain: the determination of the technological stack of a source, C# / TypeScript / Python (the subject of the training is orchestration: the choice of the intention and the route of the processing of an input, the check profile D07).
The executor: Claude Opus 5 (the exact name of the model of the platform is `claude-opus-5`), the mode of reasoning is not disclosed by the platform; the default model of the session, without a substitution.
The checker: was not performed (there was no independent second executor in this work order; everything below is a self-check of the executor, and it is called exactly so).
execution_status: COMPLETED.
learning_validity: NOT_EVALUATED; the unit is the trained memory of the determiner of the stack (48 feature vectors of 3 numbers each), raw before/after: the fingerprint of the corpus before and after the run matches (`after.json`, `corpus_unchanged: true`), the changes of the state between the arms are 0. The passport directly declared this subcase outside the training volume (`OUT_OF_LEARNING_SCOPE`): the recount of the denominator by the saved outputs does not take part in a training, therefore the training goal remains open and is not closed by this experiment.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, for one named indicator "the correctness of the denominator of the preservation of the markers"; both controls assigned matched the passport exactly.
The sources: the passport P80-PRIMARY-01 (lines 4–15 of the card `docs/plans/replanning-possible-diffs/experimets/cards/P80-marker-denominator.md`); the raw readings in this same directory are `source-identity.json`, `before.json`, `arms.json`, `metrics.json`, `validation.json`, `arm-a-per-row.json`, `arm-b-per-row.json`, `after.json`, `single-factor-check.json`, `status.json`, `entry-exit.json`, `build.log`, `run.log`, `execution.claim`; the command is `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8001/Run-Experiment.ps1"`.

## What was changed

One factor is **the expression of the indicator of the preservation itself**, that is, how the fraction is counted. Nothing more.

The determiner of the stack first drives the text through a normaliser (it removes the stop words and truncates the endings), and a part of the words disappears with this. The original code counted how many markers of a language were found in the normalised text and divided this by "six slots for each example", by a theoretical maximum, as if all six markers were obliged to occur in each example at once.

- The source file and the method: `35.ExperimentsV2/Experiments/E20StackDetector.cs::Run` (the place where `totalMarkers` and `survivedMarkers` are counted), the trainable memory is `35.ExperimentsV2/Infrastructure/StackDetector.cs::Train/Predict`, the normaliser is `12.SemanticCompiler/Compression/SemanticNormalizer.cs::Normalize` (it gets into the experiment through an alias in `35.ExperimentsV2/GlobalUsings.cs`, line 10).
- Where a lesson writes the skill and who reads it: the fitting `Train` puts 48 feature vectors into the memory of the determiner, they are read by `Predict` (the method of the K nearest neighbours, K-NN, K-Nearest Neighbours) and by the basic `PredictByMarkers`. **The factor does not touch this memory at all**: it lives only in the report about the markers.
- **Arm A** is the original code: the numerator is how many of the six markers were found in the normalised text; the denominator is 6 × the number of examples of the stacks 0..2, that is, 6 × 45 = 270.
- **Arm B** is an edit only of the experimental copy: the numerator is the markers that **were in the raw text** and survived the normalisation; the denominator is how many markers **actually were** in the raw text.
- The reference of a marker is the presence of the word in the raw text BEFORE the normalisation, independently of the normalised output. The reference of the stack is the label of the generator of the examples.

The experimental copy and its differences from the original are checked by a machine and recorded in `source-identity.json`: the only difference of the copy of the determiner of the stack from the original is the line of the declaration of the namespace plus an added comment about the origin (a comparison with the namespace substituted back gave an empty output); in the copy of the normaliser the set of stop words and the truncator of the endings are transferred literally (the comparison of lines 114–136 of the original with the copy: an empty output), only the namespace, the name of the class and two internal calls are replaced, the calls by the same two members transferred into the same file. The logic did not change in either of the two files.

The machine check of the only factor is made **over the code with the comments taken off** (`single-factor-check.json`): there are 29 meaningful lines in each of the arms, exactly 3 lines differ: the expression of the numerator, the expression of the denominator and the caption of the rule in the returned value; unforeseen differences 0 (`single_factor_proven: true`). It is proved separately that neither arm accesses the classifier: in the bodies of both arms there is neither `Predict`, nor `Train`, nor `detector`, nor a call of the generator (`arms_touch_classifier: false`).

## What it was checked on

- The corpus is exactly the assigned one, without a fitting: the generator of examples is called with the initial number 42 and 15 examples per stack, 60 rows of four labels are obtained. The generator **was not started** with a new initial number (`generator_runs_with_new_seed: 0`).
- The fingerprints of the corpus (SHA256, a hashing algorithm) are pinned BEFORE the first access to the mechanism and matched after the run: the raw corpus `1f24e649b3fb321e3ab28ac41a0f5d8bc9d05a06806d9837c0e336500ba9b87d`, the normalised corpus `64944c020f2d2a71d6f36bd32f79c14d9b573d548e30b4dd16b6c888bae43b0b`; they are counted again in `after.json`, `corpus_unchanged: true`.
- The division is as in the original experiment: 48 training ones, 12 examination ones.
- Both reports about the markers are counted by the saved 45 rows of a non-general stack (the passport excludes the 15 rows of the general stack from the measurement).
- The initial state: there is no neural network, **not applicable**; there is no byte-by-byte vocabulary, **not applicable**; there is no optimiser, **not applicable**; the restoration of the state of the random number generator, **not applicable** (the only source of randomness is set by the initial number 42). The vectors of the markers of the initial state for all 60 rows are saved in `before.json`.
- The planned and the actual budget matched completely: 1 fitting on 48 rows (assigned 1), 12 main predictions (12), 12 repeated predictions by stacks (12), 12 basic calls by markers (12), 2 reports about the markers by 45 rows (2 by 45), additional fittings 0 (0). There are no superfluous operations. I name the accompanying calls of the normaliser separately: 62, this is 60 rows of the corpus plus 2 control texts assigned by the passport; the controls do not train the classifier.
- The times: the build 9.7 s (the limit 600 s), the run 1.0 s (the limit 1200 s), everything together 10.7 s (the limit 1800 s), `within_all_deadlines: true`. The return code is 0. There was no directory of the experiment before the beginning, no paid attempt was found (it is checked: the directory `P8001` was absent, the search over `experiments-v2` for names with "P80" gave zero matches).
- Before the build it is checked that the mechanism itself did not change: four files of the mechanism are byte-identical to the project snapshot of the passport `6e58d068` (the comparison over them is empty) and are not touched by the uncommitted edits of a parallel session. These edits were neither read nor changed.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Preservation of the markers, share, 45 rows of a non-general stack | 75/270 = 27.78 % | 75/270 = 27.78 % | 75/75 = 100.00 % | 75/75 = 100.00 % | the denominator 270 into 75 with the same numerator 75; **the measure changed and not the preservation** |
| Denominator, number of slots | 270 | 270 | 75 | 75 | minus 195 slots: these are markers that were not in the raw text at all |
| Numerator, number of markers | 75 | 75 | 75 | 75 | did not change: not one surviving marker is lost or added |
| Accuracy of the stack, the basic way, 12 examination ones | 100.00 % | 100.00 % | 100.00 % | 100.00 % | did not change (12 of 12) |
| Accuracy of the stack, the trained way (the K nearest neighbours), 12 examination ones | 100.00 % | 100.00 % | 100.00 % | 100.00 % | did not change (12 of 12) |
| Rows with a zero denominator in B, pieces, 45 rows measured | 0 | 0 | 0 | 0 | there are no such rows in the measured set |
| Rows with a zero denominator in B, pieces, all 60 rows | 15 | 15 | 15 | 15 | this is exactly the 15 rows of the general stack; the passport excludes them from the measurement |
| Divergence of the main and the repeated prediction, rows | 0 | 0 | 0 | 0 | the predictions are stable and common |

The cost of the real training transition: A = one fitting on 48 rows, B = **the very same** fitting (it is performed once before both reports), B minus A = 0 fittings, 0 predictions, 0 changes of the state. By construction arm B has no separate training.

The time: everything together 411 ms inside the program, the run 1.0 s, the build 9.7 s. The CPU, the bytes allocated, the held heap and the peak of the memory of the process are **not measured** (the passport did not assign them, and without a separate control a difference must not be attributed to the factor). The layers of the model: **not applicable**: this is the method of the K nearest neighbours and not a neural network; there are no trainable layers either. The levels Unit/Flow: **not applicable**: the isolated experimental host does not involve them; the trained state is 48 vectors of 3 numbers each, there is no effort of preparation beyond one fitting.

Each actual answer next to the reference (12 check outputs, in full in `validation.json`):

| No. | row | reference of the stack | basic answer | trained answer | repeated answer | right | markers in the raw text | survived | lost | denominator A | denominator B |
|---:|---:|---|---|---|---|---|---|---|---|---:|---:|
| 1 | 48 | TypeScript | TypeScript | TypeScript | TypeScript | yes | promise, injectable | promise, injectable | — | 6 | 2 |
| 2 | 49 | Generic | Generic | Generic | Generic | yes | — | — | — | 6 | 0 |
| 3 | 50 | Python | Python | Python | Python | yes | def | def | — | 6 | 1 |
| 4 | 51 | TypeScript | TypeScript | TypeScript | TypeScript | yes | promise, injectable | promise, injectable | — | 6 | 2 |
| 5 | 52 | TypeScript | TypeScript | TypeScript | TypeScript | yes | promise, injectable | promise, injectable | — | 6 | 2 |
| 6 | 53 | CSharp | CSharp | CSharp | CSharp | yes | task, ienumerable | task, ienumerable | — | 6 | 2 |
| 7 | 54 | Python | Python | Python | Python | yes | def | def | — | 6 | 1 |
| 8 | 55 | Generic | Generic | Generic | Generic | yes | — | — | — | 6 | 0 |
| 9 | 56 | Generic | Generic | Generic | Generic | yes | — | — | — | 6 | 0 |
| 10 | 57 | Generic | Generic | Generic | Generic | yes | — | — | — | 6 | 0 |
| 11 | 58 | Python | Python | Python | Python | yes | def | def | — | 6 | 1 |
| 12 | 59 | CSharp | CSharp | CSharp | CSharp | yes | task, ienumerable | task, ienumerable | — | 6 | 2 |

The presence and the intersections by stacks (the order of the positions in the vector: task, promise, def, injectable, ienumerable, yield):

| stack | rows | markers in the raw text | survived | raw vector into normalised vector | rows with a zero denominator |
|---|---:|---:|---:|---|---:|
| CSharp | 15 | 30 | 30 | `100010` into `100010` | 0 |
| TypeScript | 15 | 30 | 30 | `010100` into `010100` | 0 |
| Python | 15 | 15 | 15 | `001000` into `001000` | 0 |
| Generic (excluded from the measurement) | 15 | 0 | 0 | `000000` into `000000` | 15 |

The controls (they do not train the classifier, they make no predictions) matched the passport exactly:

| control | raw text | normalised | expected by the passport | arm A | arm B |
|---|---|---|---|---|---|
| only the measuring instrument | `task x` | `task` | A = 1/6, B = 1/1 | 1/6 | 1/1 |
| the raw `x` | `x` | (empty) | A = 0/6, the denominator of B is 0, that is, UNMEASURED | 0/6 | UNMEASURED (the denominator 0) |

The negative control "a really deleted marker must decrease B" (an arithmetical check by the saved outputs, 0 calls of the mechanism): the surviving marker `promise` is struck out of the normalised output of row 1. Arm A: 75/270 into 74/270, arm B: 75/75 into 74/75. Both indicators decreased, that is, **B is not identically overstated** and reacts to a real loss of a marker.

## The gains and the deteriorations

**The gain is the trustworthiness of the measuring instrument, and only it.** The original arm A gives 27.78 %, and this same number lies in the old archive as "0.2778". The experiment shows its origin: 195 of 270 slots of the denominator are markers that simply were not in the raw text, and there is nothing to punish their absence with. On the same corpus and the same normalised outputs the right fraction equals 75/75 = 100 %: **not one marker that was present is deleted by the normalisation**. The old number does not prove a loss of 72 % of the markers; it is an artefact of the denominator.

**Directly by the requirement of the owner: this is a correction of the measuring instrument and not an improvement of the model.** I record openly: the preservation of the markers **did not change**, its measurement changed. It is forbidden to call the difference 27.78 % into 100 % an improvement of the preservation, a physical speed-up or a success of the training. A change of units does not equal a physical improvement.

**The substantive consequence is a false architectural conclusion.** In the original `E20StackDetector.cs` the indicator of the preservation takes part in the sign of scaling: `ShouldScaleUp = survivalRate < 0.3 || val.Count < 20`, and the comment of the file formulates the rule directly: "if the preservation is below 30 %, start the determination of the stack BEFORE the normalisation, on the raw tokens". With arm A the condition on the preservation works (0.2778 is less than 0.3) and pushes towards moving the determiner of the stack before the normalisation. With arm B it does not work (1.0 is not less than 0.3). Precisely: at the first level the sign `ShouldScaleUp` itself remains true all the same, because of a separate condition "the examination panel is less than 20 rows" (12 is less than 20); what turns over is exactly that part of it which rests on the preservation, and together with it the architectural rule from the comment.

**The paradox of the zero denominator is counted by a number.** The rule is named in advance and applied: a row without markers in the raw text is **excluded** from arm B and is counted separately as UNMEASURED; it is forbidden to write 1 or 0 for it. Actually: in the measured set of 45 rows there are **0** such rows; in all 60 rows of the corpus there are **15** of them, and these are exactly the rows of the general stack, which the passport excludes from the measurement anyway; in the examination panel of 12 rows there are **4** of them (they are marked `arm_b_measurable: false`). Arm A with this charges six slots to any example: for the rows without markers this is **0** slots in the measured set, but for the absent markers inside the measured rows **195** slots of 270. The control with the raw `x` shows the same paradox in a pure form: A writes 0/6, B honestly refuses to count.

**The accuracy of the determination of the stack did not change: this is checked in fact and not declared.** The predictions of the arms are common by construction: one fitting, one set of predictions counted before both reports; both reports only read the saved corpus. The numbers: the basic way 12 of 12 (100 %), the trained way 12 of 12 (100 %), the same in A and B. Divergences between the main and the repeated prediction of one row: 0. The machine check over the code with the comments taken off confirms that there are no accesses to the classifier in the bodies of the arms. The setting is not violated.

**The deteriorations.** No direct deteriorations are measured. The honest price of the edit: arm B ceases to be defined on examples without markers, and where A always gave out a number, B is obliged to return "not measured"; this is not a loss of quality, but it requires that the consumer of the indicator be able to read UNMEASURED. Separately: at 100 % of preservation the indicator ceases to distinguish "the markers survived" from "there were few markers", therefore the density of the markers must be kept as a separate list; this is already the subcase P80.2, it was not measured here.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On an exact experimental copy of the mechanism, on the assigned corpus (the initial number 42, 15 per stack, 60 rows, the division 48 to 12), with one changed factor and common predictions: the numerator of both arms is the same (75), the denominator of A is overstated by 195 non-existent slots, the right preservation equals 100 %, both controls assigned matched the passport, the negative control shows the sensitivity of B to a real deletion of a marker, the accuracy of the determination of the stack did not change.

**What the measurement does NOT prove and did not measure.**

- It does not prove an improvement of the model, of the training, of the preservation or of the speed. This is a correction of the measuring instrument; there is no training validity here and there cannot be one: the passport declared the subcase outside the training volume, therefore **the training goal remains OPEN**, and one report does not close it.
- It does not prove the rightness of the order of the start of the determiner of the stack relative to the normalisation: this is a separate experiment P103, the order was not changed here.
- It proves nothing about the real errors of the classification: they remained the same (12 of 12 in both arms) and are not touched by this factor. The accuracy 100 % is obtained on a synthetic panel of 12 rows with exactly four templates of text; this is not an assertion about the quality on real code.
- It does not measure the density of the markers separately from the preservation (the subcase P80.2), the cases of a mixed stack, aliases by letter case and a real deletion of a marker by the normaliser on a live corpus: in this corpus not one marker is deleted, therefore a "real deletion" is checked only arithmetically by the saved outputs.
- It does not measure the CPU, the memory, the bytes allocated and the peak of the process. I do not attribute the difference in time to anything: there was no control for this.
- It is not a permission for a transfer into the main code, a publication or a start of the product cycle.

**The exact source method and the proposed transfer (the decision is with Luba).**
The file `35.ExperimentsV2/Experiments/E20StackDetector.cs`, the method `Run`, the place where the preservation is counted. Now:

```csharp
var knownMarkers = new[] { "task", "promise", "def", "injectable", "ienumerable", "yield" };
int totalMarkers = 0, survivedMarkers = 0;
foreach (var (norm, stack) in examples.Where(e => e.Stack < 3))
{
    var words = norm.ToLowerInvariant().Split(' ').ToHashSet();
    totalMarkers    += knownMarkers.Length;          // six slots for any example
    survivedMarkers += knownMarkers.Count(m => words.Contains(m));
}
double survivalRate = totalMarkers > 0 ? survivedMarkers / (double)totalMarkers : 0;
```

The proposed edit: to keep the raw text next to the normalised one, to count the denominator by the markers actually present and to return "not measured" at a zero denominator, and to recount the sign of scaling and the comment about the threshold 30 % already from the corrected fraction:

```csharp
int present = 0, retained = 0, unmeasuredRows = 0;
foreach (var (raw, norm, stack) in examples.Where(e => e.Stack < 3))
{
    var normWords = norm.ToLowerInvariant().Split(' ').ToHashSet();
    var rawWords  = Regex.Split(raw.ToLowerInvariant(), "[^a-z]+").Where(w => w.Length > 0).ToHashSet();
    var rawPresent = knownMarkers.Where(m => rawWords.Contains(m)).ToArray();
    if (rawPresent.Length == 0) { unmeasuredRows++; continue; }   // not 1 and not 0
    present  += rawPresent.Length;
    retained += rawPresent.Count(m => normWords.Contains(m));
}
double? retentionRate = present > 0 ? retained / (double)present : null;   // null = not measured
```

The main code is not changed automatically by this report. One short record of the candidate into `docs/plans/replanning-possible-diffs/required-changes.md` is foreseen by the card but lies outside the area of writing allowed to this work order (only the directory `P8001` is allowed), therefore it is entered by the parent-architect together with the publication. No new runs were made for the sake of composing the report.

An independent checker was not involved: there was none in the work order, and a self-check must not be passed off as an independent acceptance. The run went through from end to end at the first attempt, without errors and without repeated starts.
