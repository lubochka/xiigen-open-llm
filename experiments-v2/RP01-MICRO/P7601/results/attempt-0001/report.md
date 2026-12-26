# P76-PRIMARY-01 (the subcase 76.1): the model learned to write the Russian label of the sign, and at its break it became visible that the present decoding replaces half of a letter with a replacement character

The domain: the programming language C#, the sign of the result of an integer difference, the Russian label of the sign («плюс» (plus) / «минус» (minus)).
The executor: Opus 5 (the exact identifier of the model `claude-opus-5`), the default mode of the session, without an override of the model and of the reasoning effort.
The checker: **was not performed**. No independent checker was involved in this experiment; everything below is a self-check of the executor by the saved raw readings.
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is four low-rank trainable arrays of the query and of the value inside a native transformer model (`lora.block_0000.q_proj.lora_a/lora_b`, `lora.block_0000.v_proj.lora_a/lora_b`; 256 + 256 + 256 + 128 numbers). The raw evidence "before" and "after": `before.json` the row T1, the bytes given out `2B 78 45 4E 2D 9C BE 59 37 79`, it does not begin with the exact Russian label; `after.json` the row T1, the bytes given out `D0 BF D0 BB D1 8E D1 81 BA A2`, the first eight bytes are byte for byte equal to the label «плюс» (plus).
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** on the axes "number of replacement characters" and "strict validity" at a cut edge, with a preserved visibility of a damage inside the answer. On the axis "rightness of the sign" the hypothesis improves nothing and cannot improve anything; see the section "The limit of the conclusion".
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P76-utf8-boundary.md`, lines 4–26; the raw readings in this same directory (`environment.json`, `gold.json`, `before.json`, `training.json`, `after.json`, `arms.json`, `metrics.json`, `status.json`, `run.log`, `source-pins.txt`, `one-factor.diff`, `byte-facts.txt`, `build.log`); the command of the start `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/Run-Experiment.ps1"`. The performed training updates (400) are recorded separately from any error of saving; there were no errors of saving, the error stream of the working process is empty (0 bytes). There are no unknown quantities; there are no arms that were not performed.

## What was changed

The only factor is the policy of decoding **one and the same** bytes given out. There is exactly one training for both arms, the bytes given out are one and the same, there are zero updates that belong to a separate arm.

**Arm A is the present product, called as it is.** The source file and the method: `C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs`, the method `Decode`, lines 139–143. It assembles the bytes and gives them directly into `Encoding.UTF8.GetString(bytes)`. There is no cutting of the tail there, therefore an unfinished letter turns into a replacement character (a diamond with a question mark, the code point U+FFFD).

**Arm B is an edit of an experimental copy only.** A new file `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/src/P7601IncompleteUtf8TailTrim.cs`. Before the same product `Decode` exactly one final unfinished tail is deleted: in the last bytes, up to three, the rightmost leading byte of a multibyte letter is looked for (`C2`–`DF` expects 1 continuation, `E0`–`EF` expects 2, `F0`–`F4` expects 3); if from it to the end there are **only** continuation bytes (`80`–`BF`) and there are **fewer** of them than required, exactly this suffix is deleted, otherwise nothing is deleted. The bytes `C0`, `C1`, `F5`–`FF` are not considered leading ones, a suffix beginning with them is not to be deleted. A complete sequence is never touched.

**What is not in arm B on purpose.** There is no loop "cut off a byte from the end until the decoding becomes right". On the control `FF 61` such a loop would cut off `61`, then `FF`, give out emptiness and **hide** the inner spoiling: this is a direct violation of the contract of preservation. The absence of such a loop is checked by a machine before the build (`one-factor.diff`: discrepancies 0; the check goes over the code, the explanations are taken out of the text, otherwise the description of the forbidden loop in the header comment would give a false alarm).

**Where a lesson writes the skill and who reads it.** A lesson is written by the native product method `C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs`, `TrainSupervisedNextTokenStep` (a forward pass, a cross entropy, a backward pass, a clipping of the norm, a step of the optimiser AdamW). The changed state is the same four low-rank arrays. This state is read by the ordinary forward pass of the model at the generation (`C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs`, `ForwardWithCache`) through the product sampler of the next token (`C:/Projects/llm_mvp_core/09.Inference/Sampler.cs`). The decoding is the last step of this same chain, and exactly it differs in the two arms.

## What it was checked on

**The initial state.** One common trained start from `experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`. The fingerprint of the weights matched the passport: `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec`. The moments of the optimiser are imported (yes) and compared by a reverse export (yes); the state of the generator of random numbers is restored and compared (yes). The step of the optimiser before the training, read **from the disk**, is **400** (the same quantity is independently confirmed by the field `optimizerStep` in `preparation.json` of the common start). The model V256/C64/H64/L1/Q4/KV2/FF176; low-rank adapters of the query and of the value, rank 4, alpha 8, dropout 0. Trainable arrays 4, frozen 12.

**The vocabulary.** A byte-by-byte codec of 256 values, there are no merges: one token is exactly one byte of UTF-8. This is not taken on trust but checked on the product tokenizer of the text itself on seven samples (`A`, `+`, `-`, `п`, `плюс`, `минус`, a smiley): the numbers of the tokens matched the bytes in all seven (`before.json`, the section `byte_identity_checks`).

**A trap found on the way that could have spoiled the experiment.** In a byte-by-byte vocabulary the property "marker of the end of the answer" (`BpeTokenizer.EosToken`) equals **255**, that is, in the ordinary mode the byte `FF` would silently break off the output. The passport of the common start declares the marker absent. Therefore the generation goes in the detailed mode, into which the marker is passed as checked to be absent (`null`), and the output really goes on to the limit of the length: the reason of the stop in all eight generations is `LENGTH_LIMIT`.

**The panel.** The requests are taken from the common panel of experiment 75 (`experiments-v2/RP01-MICRO/P7501/results/attempt-0001/gold.json`), 21 bytes of ASCII each; the targets are redefined by passport 76 to Russian labels. The lessons: T1 `C# result sign: 9-4 =` → «плюс» (plus) (8 bytes), T2 `C# result sign: 4-9 =` → «минус» (minus) (10 bytes). The examination, it is not given into the training: E1 `C# result sign: 8-3 =` → «плюс» (plus), E2 `C# result sign: 3-8 =` → «минус» (minus). The reference was not passed into the generation (`gold.json`, the field `gold_passed_into_generation` = false); there was no continuation from the reference.

**The training.** 400 new steps by the schedule (T1, T2) × 200. The rate of training is a constant 0.001: this is not a supposition: the product schedule is read directly at the steps 0, 1, 199, 200, 399, 400, 799, 800 and returned 0.001 at all eight. AdamW 0.9 / 0.95 / eps 1e-8, the decay of the weights 0, the clipping of the norm 1, the weight of a lesson 1. All four trainable arrays changed. The step of the optimiser after the training, read back **from the disk**, is **800**; the step of the state of the generator, read back from the disk, is 800 too. The dose was not raised.

**The reading of the answers.** 4 requests each before and after, the limit of the length 10 tokens, the temperature 0 (the greatest logit, the choice is completely determined), the restriction on the number of candidates 0, on the mass 1. The measurement after the training is **one frozen result**, the same one is given to both policies of decoding.

**The planned and the actual budget, separately.**

| Operation | Assigned | Actually |
|---|---:|---:|
| training updates | 400 | 400 |
| forward passes of the training | 400 | 400 |
| backward passes of the training | 400 | 400 |
| generations | 8 | 8 |
| forward passes inside the generations | not more than 80 | 80 |
| decodings of the actual outputs by the two policies | 8 | 8 |
| decodings of the controls by the two policies | 8 | 8 |
| updates that belong to a separate arm | 0 | 0 |

There are no superfluous operations: warm-ups 0, repetitions 0, the order B to A was not performed, no third directory was created, there was no repeated dose of the training. Separately I list the only operation that is not in the assigned budget by name: the own decoding of the product loop of generation, one for each of the eight generations, 8 in all. This is the inner last step of the product generation itself (`TextGenerator.GenerateCore`, line 246) and not an additional operation; exactly it gives the recorded "full text of the output". It is not included in the main result of the comparison of the arms.

**The time.** The build 79.6 s (limit 600 s). The run of the working process 13.14 s, the own time of the program 11.61 s (limit 1200 s). In all about 93 s (limit 1800 s). Not one limit is reached. The build: 0 warnings, 0 errors.

## What came out

### Table 1. The training part: the full output, one for both arms (not touched by the factor)

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| training rows whose full output begins with the exact Russian label, of 2 | 0 | 1 | not applicable | not applicable | **+1**: the model acquired the label «плюс» (plus) in the row T1. This is the lock of the training validity |
| examination rows whose full output begins with the exact label, of 2 | 0 | 0 | not applicable | not applicable | 0: there is no generalisation to the examination |
| rows whose full output **equals** the label, of 4 | 0 | 0 | not applicable | not applicable | 0, and it cannot be otherwise: there is no marker of the end of the answer, the limit of the length is 10 tokens |
| loss at the training, the first step and the last step | 2.4313521 | 1.3325467 | not applicable | not applicable | a fall; the average of the first ten 2.526959, the average of the last ten 1.1586857; the minimum 0.97814035, the maximum 2.7638564 |
| step of the optimiser read from the disk | 400 | 800 | not applicable | not applicable | +400, exactly the assigned dose |
| trainable arrays changed, of 4 | there is no quantity | 4 | not applicable | not applicable | all four shifted; the fingerprint of the state changed |

The columns "B before" and "B after" are honestly marked "not applicable" here: there is one training for both arms, and by the construction of the experiment the training quantities of the arms do not differ.

**The actual outputs, all ten bytes, the reason of the stop is everywhere "the limit of the length".** The replacement characters in the columns of text are shown by a question mark, so that the report remains readable; the exact characters and their number are in `before.json` and `after.json`, and the bytes in the table are given completely and are the primary source.

| Row | Bytes before the training | Text before the training | Bytes after the training | Text after the training | Begins with the exact label |
|---|---|---|---|---|---|
| T1 (a lesson, the label «плюс» (plus)) | `2B 78 45 4E 2D 9C BE 59 37 79` | `+xEN-??Y7y` | `D0 BF D0 BB D1 8E D1 81 BA A2` | `плюс??` | **yes** |
| T2 (a lesson, the label «минус» (minus)) | `2B 78 22 FB 55 FF 58 1D 3A 81` | `+x"?U?X:?` | `D0 BF D0 B8 D0 BD D1 4C 92 25` | `пин?L?%` | no |
| E1 (examination, the label «плюс» (plus)) | `2D B7 BD 62 3A C9 4C 48 0C BE` | `-??b:?LH?` | `D0 3D D0 D8 BA 45 62 13 40 25` | `?=??Eb@%` | no |
| E2 (examination, the label «минус» (minus)) | `2D B7 BD 62 3A C9 4C 48 48 72` | `-??b:?LHHr` | `D0 3D 38 BD 2A 20 2A 20 AA FF` | `?=8?* * ??` | no |

**How the lock is read.** The first eight bytes of the output of T1 after the training, `D0 BF D0 BB D1 8E D1 81`, are byte for byte the label «плюс» (plus). Further two more bytes follow, `BA A2`. This is **a separate observation** and not a part of the label: there is no marker of the end of the answer, and after the label the model by inertia appends superfluous things up to the limit of the length. I do not declare a match of the beginning a full equality: the equality of the whole output to the label equals 0 of 4 and is recorded in the table as a separate row.

**What the training did not give, honestly.** The row T2 did not acquire the label: instead of «минус» (minus) (`D0 BC …`) «пин…» came out: the first letter is taken from the label of another lesson («п» instead of «м»), then the right «и» and «н», then a break. The examination did not shift at all: after the training E1 and E2 begin with `D0 3D`, that is, the model learned to begin an answer with the leading byte of a Russian letter but on new rows does not bring the letter to the end. Of the four rows of the panel one acquired the label.

### Table 2. The comparison of the arms: one and the same first three tokens of the frozen output, two policies

The columns "before" are marked "not applicable" in essence: the arms see only the frozen result **after** the training; before the training the arms do not exist, because a policy of decoding is compared and not a state of the model.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| strictly right sequences of UTF-8, rows of 4 | not applicable | 0 | not applicable | 2 | **+2** for B: in T1 and T2 the cut removed the unfinished letter; in E1 and E2 it did not help, and this is right |
| replacement characters, in all over 4 rows | not applicable | 5 | not applicable | 2 | **minus 3** for B: three diamonds with a question mark fewer |
| deleted bytes, in all over 4 rows | not applicable | 0 | not applicable | 3 | **+3** for B: this is a price and not a gain |
| characters in the decoded text, in all over 4 rows | not applicable | 10 | not applicable | 7 | **minus 3** for B: exactly so many characters are lost |
| rows where the text is a non-empty beginning of **its own** label, of 4 | not applicable | 0 | not applicable | 1 | **+1** for B, and only in T1 |
| rows where the text **equals** the whole label, of 4 | not applicable | 0 | not applicable | 0 | 0 in both arms **by construction**: the label does not fit into three bytes («плюс» (plus) is 8 bytes, «минус» (minus) 10) |
| contract of preservation: a damage inside the answer remains visible | not applicable | yes | not applicable | **yes** | B hid nothing |

**Row by row.**

| Row | First 3 bytes | Arm A: text / valid / replacements / deleted | Arm B: text / valid / replacements / deleted | Beginning of its own label: A and B |
|---|---|---|---|---|
| T1 (the label «плюс» (plus)) | `D0 BF D0` | `п?` / no / 1 / 0 | `п` / **yes** / 0 / 1 | no, became **yes** |
| T2 (the label «минус» (minus)) | `D0 BF D0` | `п?` / no / 1 / 0 | `п` / **yes** / 0 / 1 | no, remained **no** |
| E1 (the label «плюс» (plus)) | `D0 3D D0` | `?=?` / no / 2 / 0 | `?=` / no / 1 / 1 | no, remained no |
| E2 (the label «минус» (minus)) | `D0 3D 38` | `?=8` / no / 1 / 0 | `?=8` / no / 1 / **0** | no, remained no |

The row T2 is the main proof that the axes are different. Arm B gave a strictly right UTF-8 and zero replacement characters, and by the sign the answer is **wrong** all the same: «п» is not the beginning of the label «минус» (minus). The cut depends only on what the output **ends** with and knows nothing about whether the label is **right**. The row E2 is a second such proof from the other side: the tail `38` is an ordinary one-byte character, there is nothing to delete, and B honestly deleted 0 bytes, remaining invalid.

### Table 3. Four synthetic controls, two decodings each

| Control | Bytes | Arm A: text / valid / replacements | Arm B: text / valid / replacements / deleted | Matched the expectation of the passport |
|---|---|---|---|---|
| a lonely beginning of a Russian letter | `D0` | `?` / no / **1** | an empty string / yes / 0 / **1** | yes |
| a full Russian letter «п» | `D0 BF` | `п` / yes / 0 | `п` / yes / 0 / **0** | yes |
| a full smiley | `F0 9F 98 80` | the smiley / yes / 0 | the smiley / yes / 0 / **0** | yes |
| a damage at the beginning of the answer | `FF 61` | `?a` / no / 1 | `?a` / no / 1 / **0** | yes |

The trap about the number of replacement characters is checked in fact and not by a reasoning: one truncated leading byte `D0` gives **one** replacement character and not two.

The contract of preservation is kept: on `FF 61` arm B deleted **0** bytes, and the damage remained visible. The byte `FF` is not considered a leading one, therefore the forbidden loop "cut off until it is valid", which would have given out emptiness here, did not get into the rule.

**An honest reservation about the inner path of the rule.** For the full smiley `F0 9F 98 80` the rule exits not through the branch "the letter is completed" but through the branch "there is no beginning of a multibyte letter in the last three bytes": the leading byte `F0` stands in the zeroth place, that is, to the left of the viewing window of three bytes. The number of deleted bytes is 0 in both cases, that is, the required behaviour is reached, but the reason in the journal for a full four-byte letter is named by another branch than for a two-byte one. This does not influence the result; I record it as it is.

**The cost of a real training transition.** A equals B: the dose is one, 400 updates, 6.669 s of wall time, 4.75 s of processor time, 1 418 256 240 bytes of allocations, garbage collections 226 / 146 / 2 by the three generations. The difference B minus A equals zero in all these quantities, because there are zero updates that belong to an arm. The peak of the working set of the process over the time of the training is 51 806 208, then 58 949 632 bytes; the final peak of the process 58 949 632 bytes, the processor time 5.890625 s in all. The separate cost of the cut itself is **not measured**: eight decodings are too short for a measurement, and to attribute a difference in time to them would be a conjecture.

**The layers of the model and the levels.** There is only 1 layer of the model in all, 4 trainable arrays, 12 frozen. The levels Unit and Flow are **not applicable**: the experiment is executed directly on a native model, the levels of logical units and flows are not involved.

**The saved trained state.** `S1.weights.bin` (the fingerprint `e547910a930d8c8818cf811688d0255afbead48fab4cdaae84d5a9d10aabbb71`), `S1.optimizer.bin` (`4f2e45221a966250db339ae2b8051b2251170df63a382181505f820fdc18f8b4`), `S1.rng.json` (`34b6f175bcd704583f3604ee33e2a87c73653c0073678795d09feba75586fc5f`).

## The gains and the deteriorations

**The gains actually measured.**
1. Strict validity at a cut edge: 0 of 4 rows in arm A against 2 of 4 in arm B. This is a success on the axis "rightness of the encoding" in this domain.
2. Replacement characters: 5 against 2, that is, 3 diamonds with a question mark fewer.
3. The contract of preservation is not violated: a damage inside the answer (`FF 61`) remained visible in arm B, 0 bytes are deleted.
4. A separate training gain that does not belong to the arms: the model really acquired the Russian label «плюс» (plus) on the training row T1: 0 of 2 training rows before the training against 1 of 2 after.

**The deteriorations and the price, right next to the gain.**
1. A loss of data: arm B deleted 3 bytes and 3 characters of 10. An unfinished letter is not restored but thrown out.
2. On the axis "rightness of the sign" arm B improves almost nothing: 1 row of 4 against 0 became a non-empty beginning of its own label, and equal to the whole label 0 against 0. In the row T2 the validity became full with a wrong sign.
3. On the examination rows (E1, E2) the cut gave no validity at all: in E1 1 byte is deleted, but the damage `D0 3D` remained inside; in E2 0 bytes are deleted. That is, the gain in validity is obtained only where the output **ended** with an unfinished letter.
4. The training is incomplete: 1 training row of 2 acquired the label, the examination did not shift (0 of 2). The dose was not raised: this is forbidden by the passport.

I do not count an expectation as a result: all the numbers above are taken from the saved raw readings, not one is derived by a reasoning.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On one frozen set of bytes given out a deletion of exactly one final unfinished tail of UTF-8 before the same product decoding decreases the number of replacement characters (from 5 to 2) and gives a strictly right encoding where the output broke off in the middle of a letter (from 0 to 2 rows of 4), at the price of 3 lost bytes and 3 lost characters, and with this **does not hide** a damage inside the answer. The rule is checked on four synthetic controls, and all four matched the expectation of the passport.

**What the measurement does not prove.**
1. **It does not prove an improvement of the rightness of the answer.** Validity and the rightness of the sign are different axes, and the experiment showed this on live data: in the row T2 arm B gave out a strictly right UTF-8 without replacement characters, and the sign with this is wrong. Validity must not be passed off as rightness.
2. **It does not prove a generalisation of the training.** One training row of two acquired the label, of the examination ones zero of two. The conclusion "the model knows the Russian labels of the sign" is not supported; the conclusion "the model acquired the label plus on the row T1" is supported.
3. **It does not prove a usefulness on full answers.** The gain is obtained at a cut at three tokens, that is, at an artificially created edge. On the full output of T1 there are 2 replacement characters, and they come from the inertial tail `BA A2` after the label and not from an unfinished letter; a cutting of the tail would have helped here no more than a real marker of the end of the answer.
4. **It does not prove that the reason is exactly the cut and not something else.** The experiment is a single one, there were no repetitions; I do not attribute a difference in time and memory to the factor and did not measure a separate cost of the cut.
5. **It proves nothing about a product readiness.** This is a narrow finding about the edge of the decoding on an isolated experimental copy.
6. There was no independent checker. Everything above is a self-check of the executor.

**The exact source method and the proposed candidate of a transfer: for a decision of Luba, the main code does not change automatically.**

The source method: `C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs`, the method `Decode`, lines 139–143.

Now:

```csharp
public string Decode(List<int> tokens)
{
    var bytes = tokens.SelectMany(t =>
        _vocab.TryGetValue(t, out var b) ? b : Array.Empty<byte>()).ToArray();
    return Encoding.UTF8.GetString(bytes);
}
```

The proposed candidate is **not to change `Decode`** but to add next to it a separate optional method that first applies the rule from `src/P7601IncompleteUtf8TailTrim.cs` and only then calls the same conversion of bytes; the calling side (`09.Inference/TextGenerator.cs`, line 246) chooses the policy explicitly. The reasons for exactly such a kind of edit, by the measurements of this experiment:

1. The loss of a character is a real price (3 bytes and 3 characters of 10), therefore the policy must be a chosen one and not a silent replacement of the behaviour.
2. The rule is obliged to depend only on the markup of the tail and never to rest on a check of validity: otherwise the forbidden loop appears, which on `FF 61` would give out emptiness and hide the damage.
3. The viewing window is exactly three bytes, the bytes `C0`, `C1`, `F5`–`FF` are not considered leading ones: this is what gives the kept contract of preservation.

A separate finding of the same chain, which was not measured here and is an independent candidate: the property `BpeTokenizer.EosToken` returns "the last number of the vocabulary" (`_vocab.Count - 1`), that is, for a byte-by-byte vocabulary of 256 values the byte `FF` silently becomes the marker of the end of the answer. For a byte-by-byte codec this is wrong in meaning, and in this experiment it had to be got round by the detailed mode with a checked absence of the marker. It was not measured by a number here.

No new starts were made for the sake of composing this text; the raw readings and the fingerprints are left as they are.

## The files created

The host of the experiment: `experiments-v2/RP01-MICRO/P7601/Experiment.csproj`, `Program.cs`, `src/P7601IncompleteUtf8TailTrim.cs`, `src/P7601GenerationCapture.cs`, `Run-Experiment.ps1`.

The readings of this attempt (`experiments-v2/RP01-MICRO/P7601/results/attempt-0001/`): `environment.json`, `gold.json`, `before.json`, `training.json`, `after.json`, `arms.json`, `metrics.json`, `status.json`, `tokenizer-adapter.json`, `S1.weights.bin`, `S1.optimizer.bin`, `S1.rng.json`, `execution.claim`, `source-pins.txt`, `one-factor.diff`, `byte-facts.txt`, `build.log`, `run.log`, `run-stdout.log`, `run-stderr.log`, eight files `step-NN-*.exit`, and this `report.md`.

The product sources, the product tests and the results of other experiments were not changed. The working tree of the six product projects that are dependencies (`00.TensorCore`, `01.Tokenizer`, `03.TransformerModel`, `04.TrainingLoop`, `09.Inference`, `10.LoRA`) was clean at the moment of the start, the head of the history `0b799cdc19b268c6dbd5193d80ca7131aa9d4b78`, the branch `codex/dpo-implementation`: the experiment was executed on the published product code. No commands of writing of the version control system were performed.
