# P07-PRIMARY-01: a learned merge of letters glued the question to the answer and erased the only position by which the training could have scored the answer

The domain: the preparation of the input of preference training, the splitting of a text into the units that the model sees (the mechanism: BPE, Byte-Pair Encoding, a merge of frequently met pairs of bytes).
The executor: Claude Opus 5 (the exact name of the model `claude-opus-5`), the default model of the session, without a switch of the model and of the reasoning level.
The checker: was not performed. An independent check by another worker was not carried out in this attempt; a self-check is not called an independent check.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the trainable unit is the table of merges of the tokenizer (`BpeTokenizer`, the field `_merges`); the raw "before" is a vocabulary of 0 identifiers, 0 merges (`before.json`, `tokenizer-untrained-state.json`, the fingerprint `bde2ccb48d63d208dfd5ca0d9335c242c779fdd2d9f66f8131c9e959a99e4196`); the raw "after" is a vocabulary of 257 identifiers, exactly one merge: the pair of bytes (97, 98), that is, "a" and "b", was glued into the identifier 256 (`after.json`, `tokenizer-trained-state.json`, the fingerprint `c3202196019915428d8e5c38e677bbcc38204f3c974ca10e4726d00866e88998`).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, for the indicator "the number of pure targets of the answer and of scored positions of the answer at the boundary (a,b) with an identical round-trip check".

The sources: the passport of the experiment "P07-PRIMARY-01" in the card `docs/plans/replanning-possible-diffs/experimets/cards/P07-materialized-token-contrast.md` (lines 6–26); the row of the eighth place of the continuation queue (Q008) of the single index `cards/00-execution-index.md`; the raw evidence of this same folder: `gold-oracle.json`, `before.json`, `after.json`, `arms.json`, `metrics.json`, `status.json`, `build.log`, `run.log`, `head.txt`, `optimizer-and-rng-not-applicable.txt`; the command is `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0701/Run-Experiment.ps1"`. The training that took place is recorded separately from the errors; what was not measured is marked by words and not by a zero.

## What was changed

One factor: **the representation of the input of preference training**, that is, the way in which the pair "question + answer" is turned into numeric units for the model. Everything else is common to both arms: one and the same trained tokenizer, one and the same text, one and the same product path.

- **Arm A (diagnostic)** is a joint tokenization: `Encode(вопрос + ответ)` (question + answer) as one string.
- **Arm B (acting)** is a separate tokenization: `Encode(вопрос)`, `Encode(ответ)` (question, answer) and a mask of the answer, exactly as the real product input `11.DPO/Models/DpoExactPairMaterial.cs::CreateBatch` does it (lines 72–74 and `EncodeSegment`).

This is a comparison of two representations. This is **not** a proposal to replace the acting separate tokenization with a joint one.

The lesson is written into the table of merges of the tokenizer (`01.Tokenizer/BpeTokenizer.cs::Train`, lines 42–80), and it is read by `01.Tokenizer/BpeTokenizer.cs::Encode` (lines 125–135), and further through it by the product preparation of a pair. Both points are real product code and not a copy: the host of the experiment connects the projects `01.Tokenizer/Tokenizer.csproj` and `11.DPO/DPO.csproj` by ordinary references, and the closed input `CreateBatch` (it is declared `internal`) is reached by one bridge file `src/P0701ExactMaterialBridge.cs` in an assembly with the permitted name `ContinuousLearning`. Not one product file was copied or edited.

The fingerprints of the product sources that take part are pinned before the first call of the code (`before.json`):

| File | SHA256 fingerprint |
|---|---|
| `01.Tokenizer/BpeTokenizer.cs` | `1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b` |
| `01.Tokenizer/RegexSplitter.cs` | `c6f7001c2b18ac1d91a29ca4e3eda8a7850a0b80db3f6253958c8df5ffeb0f5b` |
| `11.DPO/Models/DpoExactPairMaterial.cs` | `d1688024db221f8a4ea7d4a28b0238671d7a057a0713d6e70905c947321f9a7f` |
| `11.DPO/Models/DpoTrainerPairAdmission.cs` | `17dfb399009d938d85e55bd3605df001200c7aad5941213a357dc3f7b438cc81` |

The snapshot of the design from the passport: `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. The head of the working branch at the moment of the run: `3c4c3c771e5aad953874dd7549a215396ee9937d`, the branch `refs/heads/codex/dpo-implementation` (read as the text of the files of the repository; the commands of the version control system are forbidden by the assignment and were not started).

## What it was checked on

The training text of the tokenizer: `ab ab ab ab`, the target size of the vocabulary 257, exactly one call of the training. The initial state is an untrained tokenizer: the vocabulary is empty, there are no merges.

The material of the preference pair: the question `a`, the good answer `b`, the bad answer `c`. Two examination boundaries: `(a,b)` and `(a,c)`. The control is the question `x`, the answer `y`: a pair in which there is no learned merge.

The independent reference is the original bytes in the UTF-8 encoding and the range of the bytes of the answer (`gold-oracle.json`). It is computed without the participation of the tokenizer and written to disk earlier than its consumer appeared. A match of the decoding of the whole string is **not** considered the reference: this is exactly what is being checked.

The planned and the actual budget:

| Quantity | Plan | Fact |
|---|---:|---:|
| Calls of the training of the tokenizer | 1 | 1 |
| Exact materialisations of a pair through the product input | 1 | 1 |
| Calls of the tokenization `Encode` in all | ≤ 20 | 16 |
| — of them direct calls of the experiment | 13 | 13 |
| — of them inside the product `CreateBatch` | 3 | 3 |
| Neural updates | 0 | 0 |
| Forward passes of the model | 0 | 0 |
| Generations | 0 | 0 |

There are no excesses. The direct calls are listed by name in `metrics.json` (the field «перечень_прямых_вызовов», the list of direct calls): five before the training, five after the training, three on the control. The three internal calls are counted by the source of the product and not during the run: `CreateBatch` accesses `EncodeSegment` three times (the question, the good answer, the bad answer), and each of them makes exactly one `Encode`; they cannot be intercepted by a measurer: the method is not virtual. This is a limitation of the way of counting and not a guess about the number.

The time: the build 31.301 s (limit 600 s), the run 3.078 s (limit 1200 s), of them the measurements themselves inside the host of the experiment 2.035 s; the training of the tokenizer 0.0157 s. The common limit of 1800 s is not reached. Separately: the first attempt of the build failed after 100.541 s because of an error in the code of the experiment (`Program.cs(330,33)` and `(333,35)`, `error CS1503: cannot convert from 'int[]' to 'float[]'`: the mask of the answer was passed through an integer slice). This is a defect of the shell of the experiment corrected before the measurements; it changed neither the data, nor the factor, nor the budget.

## What came out

The main table is the boundary `(a,b)`, that is, the question "a" and the good answer "b". "Before" means the untrained tokenizer, "after" the same tokenizer after the only training.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Pure targets of the answer (tokens that consist entirely of bytes of the answer), pieces, boundary (a,b) | 1 | 0 | 1 | 1 | In arm A the target of the answer disappeared completely: minus one. In arm B it is kept |
| Scored positions of the answer, pieces, boundary (a,b) | 1 | 0 | 1 | 1 | There is nothing left to score: A has 0 positions, B has 1 |
| Tokens in the sequence, pieces, boundary (a,b) | 2 | 1 | 2 | 2 | The joint tokenization glued the question and the answer into one token 256 |
| Mixed tokens that cross the boundary question/answer, pieces, (a,b) | 0 | 1 | 0 | 0 | Exactly one mixed token appeared, only in arm A |
| Bytes of the answer that got into a mixed token, pieces, (a,b) | 0 | 1 | 0 | 0 | The only byte of the answer "b" sank inside the token "ab" |
| The round-trip check (a decoding back into the text) matched, yes/no, (a,b) | no | yes | no | yes | After the training both decodings give "ab": the text is identical, and the scored positions are different |
| Pure targets of the answer, pieces, boundary (a,c) | 1 | 1 | 1 | 1 | Without changes: there is no learned merge "ac" |
| Scored positions of the answer, pieces, boundary (a,c) | 1 | 1 | 1 | 1 | The arms match completely |
| The sequences of the arms matched, yes/no, control (x,y) | not measured | yes | not measured | yes | The control is passed; the range of the answer is right in both arms |

The actual sequences (from `arms.json`):

| Boundary | Arm A (jointly) | Arm B (separately, the product input) | Decoding of A | Decoding of B |
|---|---|---|---|---|
| (a,b) | `[256]` | `[97, 98]` | `ab` | `ab` |
| (a,c) | `[97, 99]` | `[97, 99]` | `ac` | `ac` |
| (x,y) control | `[120, 121]` | `[120, 121]` | `xy` | `xy` |

The analysis by bytes for the boundary (a,b) after the training: in arm A the only token 256 takes bytes 0–2 and is marked "crosses the boundary question/answer", inside it there is 1 byte of the answer; in arm B token 97 takes byte 0 ("entirely inside the question"), token 98 byte 1 ("entirely inside the answer"). Both analyses cover all the original bytes: the comparison with the independent reference agreed.

The material of the pair from the product input: version `segmented-byte-BPE-v2`, the length of the question 1 token, the length of the good side 2 tokens, the length of the bad side 2 tokens, the length of the sequence 2, the fingerprint of the material `4be1198d16c1e2e0c1167a115a525871f0876b64d30e0da405e5591cd66630f4`, the fingerprint of the tokenizer inside the material `c3202196019915428d8e5c38e677bbcc38204f3c974ca10e4726d00866e88998`, which matched the separately saved state. Arm B, taken from the product input, matched the direct separate tokenization at both boundaries.

The cost of the transition of the training: A = not applicable, B = not applicable: the arms are not trained separately here, the training is one and common (0.0157 s, one call). The time of the run is 2.035 s. The memory consumption, the allocated bytes, the retained heap and the peak of the process are **not measured**: these observations are not in the budget of the experiment, and it is forbidden to add runs for their sake. The layers of the model, total/trainable, are **not applicable**: no neural model is created in this experiment. The levels Unit/Flow and the executed depth are **not applicable**: the path goes through the tokenizer and the preparation of the pair and not through `ILogicalUnit`/`ILogicalFlow`. The state of the optimizer and the state of the generator of random numbers are **not applicable**, with a reason written in a separate file `optimizer-and-rng-not-applicable.txt`: there is no optimizer, and the training of the merges is deterministic.

## The gains and the deteriorations

The useful measured result is **a proof in numbers that a matching decoding does not mean identical scored positions**. At the boundary (a,b) both arms are decoded into one and the same text "ab", and at the same time the joint tokenization has 0 scored positions of the answer against 1 of the acting separate policy. The check "the text agreed" does not catch this loss in principle: only an analysis by the original bytes catches it.

The second gain is a confirmed causality inside the harness: before the training both arms gave identical sequences `[97, 98]`, and the divergence appeared exactly after the only learned merge. So the divergence is created exactly by the learned rule and not by a difference in the code of the arms.

The third gain: the acting product policy behaves correctly at this point: its arm kept the pure target of the answer and did not create a single mixed token at either of the two boundaries.

The deteriorations and the price next to it. Arm A is diagnostic, and its "deterioration" is a measured outcome and not a breakage: one token instead of two, minus one target of the answer, plus one mixed token, one byte of the answer inside it. The boundary (a,c) did not distinguish the arms at all: there is no learned merge there, and this is expected: one of the two examination cases did not show sensitivity. The round-trip check before the training did not match in either arm, because the vocabulary of an untrained tokenizer is empty and the decoding gives an empty string; this does not influence the conclusion, but the "before" is compared by the sequences and not by the decoding. The first build was spent for nothing (100.541 s) because of an error in the code of the shell.

## The limit of the conclusion and the candidate of a change

What this measurement proves: with a joint tokenization `Encode(вопрос + ответ)` (question + answer) a learned merge that crosses the boundary question/answer is able to destroy completely the positions by which preference training could have scored the answer, and the check of the round-trip decoding does not notice this. It is proved on real product code, on one actually learned merge, with an independent reference by the raw bytes.

What it did **not** measure and does not prove:
- nothing about the accuracy of the model, the quality of the answers and the benefit of the training: 0 neural updates, 0 forward passes, 0 generations;
- nothing about the frequency of such crossings on real text: the corpus is artificial, the strings are one byte long, there is one pair, one merge;
- nothing about the doors of the admission to a change of the weights: the weights did not change, and this door was neither used nor checked in the experiment;
- nothing about other places of the project where a joint tokenization could be applied: not one outside file was read or executed in this run;
- the cause of the difference in time between the builds is not established and is not attributed to anybody.

The candidate of a change for a decision of Luba (the main code does not change automatically). The exact source method is `C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs::CreateBatch` (lines 64–91) together with its check `Validate` (lines 120–138). Now it encodes the question and the answer separately, and the experiment confirmed this behaviour as right. The proposed edit is not to change the way of encoding but to **pin it by an invariant**: add to `Validate` a check that the mask of the answer contains at least one scored position and that no token of the answer part begins earlier than the boundary of the question. Today there is no such check: the conditions `ChosenLength <= PromptLength` and `RejectedLength <= PromptLength` catch only the case of an answer that is empty in tokens, but not the case when the answer dissolved inside a token of the question. This check costs nothing on the acting path (it already satisfies it) and closes a future regression if somebody replaces the separate encoding with a joint one, for example for the sake of "a qualification before the training". The card names such a case directly (the section "The addressed application of 14308 to N63C": the probe teaches a common preparation on a joint `Encode(Prompt+LF+Chosen)`); this file itself was neither read nor executed in this experiment, therefore its state remains a statement of the card and not my measurement.

No new runs were performed for the sake of composing this report.
