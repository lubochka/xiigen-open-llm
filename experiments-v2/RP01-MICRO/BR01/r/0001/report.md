# BPE-REALIZED-MERGE-COUNT-01: the choice of a merge by the number of executable replacements

execution_status: `COMPLETED`. Two builds, two independent child processes in the order A → B, one meaningful training in each; the journal `intent.jsonl` ends with the record `A-and-B-completed`, the controller worked for 1244.7 ms.

learning_validity: `VALID_FOR_NAMED_UNIT`. The trainable unit is the native `Tokenizer.BpeTokenizer`. In both arms the state really changed: the vocabulary 256 → 257, the table of merges 0 → 1 record, the hash of the state before and after differs. The control tokenizer `C`, obtained through `Save` → `Position = 0` → `Load`, was not trained: its hash before and after matches the initial one in both arms.

hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`, the profile lambda and the token_count of the training corpus. On the profile comment and on the whole panel EXAM a deterioration is recorded; it is shown below next to the gain.

The sources: `A.json`, `B.json`, `comparison.json`, `intent.jsonl`, `A-initial-state.json`, `A-final-state.json`, `B-initial-state.json`, `B-final-state.json`, `../../source-copy-manifest.json`, `../../preparation-notes.json`. There are no unperformed arms and no values `UNKNOWN`.
The source of the code: commit `883496bca18113bf37e0afe683c75b05a0075048`, blob `d7c5e693…` (`01.Tokenizer/BpeTokenizer.cs`), blob `ad3eed61…` (`01.Tokenizer/RegexSplitter.cs`).
The executor: the default model of the session (Claude Opus 5 in Claude Code). The check is a self-check against the saved raw files; it is not called an independent review.

## What was changed

There is exactly one difference, the body of `CountPairs`.

**Arm A** is the unchanged file of the pinned commit: every neighbouring position increases the counter of the pair, so a series of L identical tokens gives L−1 occurrences.

**Arm B** is the same file, the counter `selfEdges` is added in `CountPairs`: for a pair with identical left and right identifiers every odd occurrence in a row is credited, that is floor(L/2), exactly as many replacements as `MergeChunk` with the step `i += 2` can execute. For pairs with different identifiers there are no overlaps, and the count does not change.

The same are: `RegexSplitter.cs`, UTF-8, the order of the chunks, the corpus, the target vocabulary 257, the policy of ties in `MaxBy`, `_merges`, `MergeChunk`, `Save`/`Load`, `Encode`, the stop condition of `Train`. The diff is one insertion in one method, it is recorded in `source-copy-manifest.json` (the field `a_b_diff`, 12 changed lines).

## What it was checked on

The training text is five rows of the card joined by a line feed without a final LF: `///////`, `x=>x`, `y=>y`, `z=>z`, `w=>w` (27 tokens before training in both arms). The examination is five rows fixed in advance: three lambda (`a=>a`, `b=>b`, `c=>c`), one comment (`/////////`) and one neutral (`q+r`). The match of the hashes of the corpus, the fixture, the initial state, the target vocabulary and the source `RegexSplitter` is checked before the comparison: `same_inputs = true`, `invalid_comparison = false`.

The budget is kept: 4 calls of the native `Train` (2 initializations of the byte vocabulary + 2 meaningful ones), 40 pairs of Encode/Decode on the examination, 4 Encode of the training corpus, at most one learned merge per arm, 0 neural passes, 0 launches of DPO/SFT/KNN, 0 calls of external models.

## What came out

The factor distinguished the arms: `factor_distinguished = true`.

| Reading | Arm A | Arm B |
|---|---:|---:|
| The learned merge | `47,47 → 256` (the characters `//`) | `61,62 → 256` (the characters `=>`) |
| The vocabulary before → after | 256 → 257 | 256 → 257 |
| Records in the table of merges before → after | 0 → 1 | 0 → 1 |
| The hash of the state after | `040851bc…` | `d93e193d…` |
| The training corpus, token_count before → after | 27 → 24 | 27 → **23** |
| The profile lambda (E1–E3), the sum before → after | 12 → 12 | 12 → **9** |
| The profile comment (E4), before → after | 9 → **5** | 9 → 9 |
| The profile neutral (E5), before → after | 3 → 3 | 3 → 3 |
| The whole panel EXAM, before → after | 24 → **20** | 24 → 21 |
| The exact reverse parse of all rows | yes | yes |
| The control tokenizer changed | no | no |
| Bytes allocated in training | 26 176 | 26 176 |
| The time of training, ms | 5.479 | 4.436 |
| The processor time of training, ms | 15.625 | 15.625 |
| Garbage collections Gen0 / Gen1 / Gen2 | 0 / 0 / 0 | 0 / 0 / 0 |

The actual identifiers after training: in arm B the row `a=>a` is encoded as `[97, 256, 97]` instead of `[97, 61, 62, 97]`; in arm A the row `/////////` is encoded as `[256, 256, 256, 256, 47]` instead of nine bytes. The control tokenizer in both arms stayed at `[97, 61, 62, 97]` and nine bytes respectively.

The numbers from section 5 of the card were a prediction derived from the code before the launch; the measured values matched it on all six rows. The prediction was not copied into the columns of the measurements.

## The gains and the deteriorations

**The gain.** On the profile lambda arm B saves 3 tokens of 12 (−25 %), on the training corpus 1 token of 27 (−3.7 %). The reverse parse of all five rows is exact in both arms, there is no loss of text. The neutral row did not change in either arm, that is the gain is not bought by spoiling a row without the chosen pair.

**The deteriorations next to it.** On the profile comment arm B is worse by 4 tokens (9 against 5 in A), on the whole panel EXAM worse by 1 token (21 against 20). This is a direct consequence of another aim of the choice: the budget of one merge is spent on `=>` instead of `//`.

**The resource numbers are an observation of one launch and not a stable effect.** The allocation of memory in training matched to a byte (26 176 in both arms), there was not a single garbage collection. The processor time is the same (15.625 ms): this is exactly one step of the counter, that is the limit of the resolution of the meter and not an equality of the load. The time of work is 5.479 against 4.436 ms, one cold process per arm; causality on this axis is not established.

**Not measured:** the peak memory, the retained heap, the video memory, the behaviour with vocab320, the whole KNN chain, the accuracy of the neural network and the quality of the answers.

## The limit of the conclusion and the candidate correction

The experiment isolates **one** choice of a merge with a vocabulary of 257. It does not prove a benefit with a vocabulary of 320, does not evaluate the chain `KnnLogicalUnit.Train` → `Vectorize` → HNSW and does not substitute compression for its result. It does not show that the standard BPE is wrong: the overlapping count is known and is kept on purpose in other cards of the family. Something else is shown: an alternative aim of the choice really changes the first merge and redistributes the limited budget of merges between the subject profiles, with a measured price.

Separately: the gain on the training corpus (−1 token) and the loss on the panel EXAM (+1 token) point in different directions. On this material the choice by the number of executable replacements compresses better what it learned on and compresses the held-out panel as a whole worse.

The candidate is written out in `candidate.md`: the place of a possible change of the product is only `01.Tokenizer/BpeTokenizer.cs::CountPairs`, the decision about a transfer is made by Luba. There is no automatic transfer; the product code was not changed in this experiment, the source was read only from the pinned state.

## The preparation of the site

The preparation of the host is completely my work; the divergences are recorded in `../../preparation-notes.json`. Three of them influenced the launch: there is no PowerShell 7 on the machine, so the literal script is executed by Windows PowerShell 5.1; in Windows PowerShell 5.1 the object `Start-Process -PassThru` loses the process handle and returns an empty return code of a successful build, so one line `$Build.Handle | Out-Null` is added; because of this the first attempt broke off at the preparation already after the creation of `execution.claim`, so the capture of the claim was moved from `CreateNew` to an exclusive holding of the existing file for the whole time of the launch. The claim file was not deleted. The hard ban on a repetition is not weakened: `r/0001` was absent before the launch, the wrapper and the controller both check it, every child creates `training-A.claim` / `training-B.claim` through `CreateNew`. The factor, the data, the budget and the measurements did not change.
