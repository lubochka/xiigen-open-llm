# What was read: the card and the six files of evidence

## The card

The path: `docs/plans/replanning-possible-diffs/experimets/cards/P51-translation-context.md`.
It was read in full, in two readings (lines 1–301 and 302–509).

The actual size is **509 lines**. The work order names 508. The discrepancy is one
line; this is an inexactness of the setting and not a defect of the evidence.

What the card assigns (in my own words, the numbers are in brackets):

- The subcase is "the topic of a request is included in the address of a cell" (P51.1), the profile of the check
  "English → Russian" (D04).
- One factor: the address of a cell of the exact memory. Arm A is only the normalised
  source; arm B is the pair (topic, normalised source).
- The lessons: (bank, finance, «банк» (a bank)), (bank, river, «берег» (a shore)), (file, general, «файл» (a file)).
- The examination: **the same three rows** plus (bank, unknown) → an honest refusal
  (line 66 of the card).
- The budget: 6 lessons; 18 accesses to the ordinary consumer (4 cold + 4 A +
  4 B + 3 controls each on the training rows per arm); 8 readings of the exact
  component; "26 in all" (line 73).
- The obligatory observations: file → «файл» (a file) in both arms; both topics of the word bank
  are read in arm B; at an unknown topic arm B does not choose an arbitrary
  meaning (lines 71, 75).
- The other paths, phrases, words, nearest neighbours, do not change (line 71).

An inner contradiction of the card itself that influences the conclusion: line 66
sets the examination as the same three training rows, and line 75 requires
an "independent EXAM". These two demands are incompatible. The executor fulfilled
line 66. The consequence is analysed in the file "what is NOT proved".

The acceptance of 30 October (lines 34–57) requires for a positive outcome:
"Two meanings of bank by two topics are kept and **are read after a reload**"
(line 52). There is no reload of the state in this attempt: see the same file.

The block of the audit of 1 November (lines 21–31) reports that the typed key
of topic/source and a strict import of old snapshots **are already introduced** by the commit
`513965c79a21`, the address ones 8/8 and a fresh load 4/4. This refers to the repair
runs and not to the attempt being analysed, and directly explains the discrepancy of the references
of the report with the live code.

## The six files of evidence

The directory: `experiments-v2/RP01-MICRO/P5101/results/attempt-0001/`.
The fingerprints and the sizes are in the file "the state before the work".
All four JSON files are parsed by a parser without errors (checked).

| file | lines | what is in it |
| --- | ---: | --- |
| status.json | 6 | a receipt: the end 30.10.2026 05:44:57 UTC, exit code 0, the status COMPLETED, there are no problems |
| before.json | 146 | the state before: the exact memory is empty in both arms, there is no trained unit, 4 cold answers (3 misses + 1 right refusal), a parsing of 4 rows into tokens |
| arms.json | 633 | two arms: the mechanism, the form of the key, the map after the training, 4 readings of the component, 4 examination answers, 3 controls on the training rows; plus two blocks beyond the budget, the control of the fidelity of the copy and the check of the sensitivity to a mutation |
| after.json | 39 | the fingerprint of the copy B before/after (a3f6… → 92fa…), its map of 3 records, the map of the product arm of 2 records, 9 pairs of the neighbours of B |
| metrics.json | 220 | summary counters: the training, the limit of a constant answer, 8 panels of the ordinary consumer, 3 panels of the component, the sensitivity, acquired/lost, the budget, the resources |
| report.md | 210 | a Russian report by the framework of the card |

Additionally read (as the sources named by the report itself):

- `experiments-v2/_runners/P51-TRANSLATION-CONTEXT-attempt-0001/`, the journal
  of the run: `head.txt` = `5068766db7d95d3c750cb8af88609f94e663eabf` (the head
  of the branch at the moment of the run), `run-exitcode.txt` = 0, `run-stderr.log` = 0 bytes,
  `run-stdout.log` = 11 lines of totals, `build.log` without a single line
  `error CS`;
- `experiments-v2/RP01-MICRO/P5101/execution.claim`, the claim of the run:
  the beginning 30.10.2026 05:42:47 UTC, the process number 8264, the paths of the host,
  of the results and of the journals. The beginning 05:42:47 and the end 05:44:57 give a duration
  of 2 minutes 10 seconds; the recorded total time of the work of the code is 2382.9 ms, that is,
  2.4 seconds; the rest went to the build and the start, there is no contradiction here;
- the host of the experiment `experiments-v2/RP01-MICRO/P5101/Program.cs` (78 267 bytes)
  was read pointwise, by the places of the factor and by the accounting of the resources;
- the live product code `27.TranslationDomain/TranslationTrainedUnits.cs`
  (1703 lines), `TranslationDirectionAdapters.cs`, `TranslationMachine.cs`,
  `TranslationExactSourceKey.cs`: only a reading, nothing was edited.

## What is seen at once in the receipt

The receipt (`status.json`) says exactly three things: the experiment reached the end, the exit code
is zero, the executor recorded no problems. There is neither an acceptance of quality nor
an admission of a transfer in it, and there cannot be. "The result is recorded" is not
"the quality is proved".
