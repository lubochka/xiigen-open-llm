# Experiment 76: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued. The calculation is made by hand from
the live code and from the files of the saved start and not from a report of the executor.
This file was not passed to the executor.

## What was checked on disk before the calculation

1. `01.Tokenizer/BpeTokenizer.cs::Decode` lines 139-143: `_vocab` → bytes →
   `Encoding.UTF8.GetString(bytes)`. There is no cutting of the tail at all. So arm A is
   **the present behaviour of the product** and not a historical reconstruction (unlike
   experiment 75). The tokenizer, the trainer and the generator in the tree are clean.
2. The tokenizer of the start: `"codec": "byte-identity-256"`, `"notBpe": true`,
   `vocabSize` 256, there are no merges. **1 token = exactly 1 byte.** This is the layer on
   which I erred in experiments 74 and 75; now it is read from the file.
3. `"eos": null`, `"bos": null`, `"separator": null`. There is NO stop at the end of
   the answer. The generation goes on to the limit of the length.
4. The step of the optimiser = 400, confirmed by two independent sources:
   `"optimizerStep": 400` in `preparation.json` and the header `XIIGADWS` of version 2
   with the value `0x0190` = 400 in `S0.optimizer.bin`.
5. The donor answers of the saved start are **ASCII**: T1 `+` (number 43), T2 `-`
   (number 45), one token of the answer each, `totalLength` 22 with `promptLength` 21.
   The start does not know Russian labels. Therefore the lock "wrong before, exact after"
   is meaningful and can be fulfilled.
6. The panel of the signs is taken from `P7501/results/attempt-0001/gold.json`: T1 "9-4 =",
   T2 "4-9 =", E1 "8-3 =", E2 "3-8 =", the prompts are 21 ASCII tokens each.

## Architectural decisions taken by me BEFORE the work order

**Decision 1. How to read the lock "exact after 400 steps".** Since `eos` equals
null, the full output at the limit of 10 tokens physically cannot be equal to the label
`плюс` ("plus") (8 bytes): after the label 2 bytes will follow by inertia. The mechanism of the card
(line 189) itself calls `LENGTH_LIMIT` the regular way of stopping. Therefore the lock
is considered passed if the full output **begins** with the exact label (all 8
or 10 bytes of the label are right), and the tail beyond the label is recorded as a SEPARATE line,
as an observation. The executor is forbidden to declare the tail a part of the label and forbidden
to declare a prefix match a full equality. If even the prefix did not
match, the terminal `INVALID_START`, without raising the dose.

**Decision 2. How exactly to implement arm B.** A loop "cut off a byte from
the end until `GetString` becomes valid" is forbidden. On the control `FF 61` such a loop
will cut off `61`, then `FF`, give out emptiness and HIDE the inner corruption: this is a direct
violation of the contract of preservation from the subcase P76.2. The required implementation:
to take the last bytes, up to 3; to find the rightmost leading byte of a multibyte
sequence (`C2`–`DF` expects 1 continuation, `E0`–`EF` 2, `F0`–`F4`
3); if from it to the end of the string all the bytes are continuations (`80`–`BF`) and
there are FEWER of them than required, to delete exactly this suffix; otherwise to delete 0 bytes.
The bytes `C0`, `C1`, `F5`–`FF` are not leading ones, a suffix beginning with them is not
to be deleted. A complete sequence is never touched.

## A calculation of the bytes by hand

`плюс` ("plus"): «п» U+043F → `D0 BF`; «л» U+043B → `D0 BB`; «ю» U+044E → `D1 8E`;
«с» U+0441 → `D1 81`. In all **8 bytes**: `D0 BF D0 BB D1 8E D1 81`.
The first 3 tokens = **`D0 BF D0`** → `п` plus a truncated leading byte.

`минус` ("minus"): «м» U+043C → `D0 BC`; «и» U+0438 → `D0 B8`; «н» U+043D → `D0 BD`;
«у» U+0443 → `D1 83`; «с» U+0441 → `D1 81`. In all **10 bytes**:
`D0 BC D0 B8 D0 BD D1 83 D1 81`.
The first 3 tokens = **`D0 BC D0`** → `м` plus a truncated leading byte.

The symmetry is complete: in any row, if the output begins with a right Russian
label, a cut at 3 tokens gives the first letter and one truncated leading byte.

## The prediction

1. **The lock will pass.** 200 presentations of each row for a pure learning by heart of
   an 8-byte and a 10-byte sequence on low-rank adapters of rank 4
   are enough. Before the preparation the model is trained to answer with one ASCII character, it cannot
   give out a Russian label, so "wrong before" will be fulfilled by itself.

2. **The main numbers of the cut.** In each row where the output begins with a right
   label: arm A gives **exactly 1** replacement character, arm B **0**, at the price of
   **exactly 1** deleted byte. One invalid subsequence of one
   truncated leading byte gives one U+FFFD and not two.

3. **Strict validity.** If all four outputs begin with Russian labels:
   A = 0 of 4 strictly valid, B = 4 of 4. Replacement characters: A = 4, B = 0.
   Deleted bytes: A = 0, B = 4 (one per row).

4. **There is NO semantic improvement, and this must be said.** A cut at 3
   tokens leaves one letter of the word in BOTH arms: `п` against `п�`, `м`
   against `м�`. Arm B removes the replacement character but does not return the meaning.
   The gain is only on the axis of strict validity and of the number of replacement characters.

5. **The exam will almost certainly NOT be passed.** A generalisation of the rule of the sign to
   new numbers in 400 steps of learning two rows by heart is improbable; experiment 75 on this
   same start gave 2 right of 4, exactly as many as a constant answer gives.
   I predict a constant answer on E1/E2: one and the same learned label for both
   rows, more likely `плюс` ("plus").

6. **A trap of the reporting, named in advance.** The axis of validity may give B
   4 of 4 EVEN when the accuracy of the sign is 2 of 4, because the cut depends only
   on whether the output begins with a Russian letter and not on whether this is the right
   label. The executor is forbidden to pass validity off as rightness. These are two
   different axes, and in the table they must be shown separately.

7. **The controls.** `D0` → A "�" (1 replacement character), B empty, 1 byte deleted.
   `D0 BF` → `п` in both, 0 deleted. `F0 9F 98 80` → 😀 in both, 0 deleted.
   `FF 61` → **"�a" in both arms**, 0 deleted: `61` is a full scalar, `FF`
   is not a leading byte. This control is a trap test for the rightness
   of arm B: any emptiness or "a" here means that the forbidden
   loop is implemented and the corruption is hidden.

8. **The budget will agree exactly:** 400 updates, 400 training passes forward and
   backward, 8 generations with a maximum of 10 tokens (not more than 80 forward passes
   of decoding), 8 decodings of the actual outputs, 8 decodings of the controls,
   0 updates specific to an arm.

## What the experiment will NOT prove

That the product is broken in ordinary work: at a full output without a cut there is no tail,
and a replacement character appears only at an artificial truncation. The frequency
of the event in the product. A preservation of the meaning: it is lost in both arms. A generalisation
of the rule of the sign. A benefit on long answers. The behaviour with an inner corruption
will not become corrected, and it must not. An independent checker is not involved: in
this session two executors are permitted without a separate lane of checking.
