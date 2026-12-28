# The prediction of the ninety-ninth experiment, recorded BEFORE the first build

The experiment: "An unknown token ID must not silently disappear" (the passport
`P99-PRIMARY-01`, the row Q099 of the queue of the single index, line 141).
The host: `experiments-v2/RP01-MICRO/P9901`, the attempt `results/attempt-0001`.

**When it is recorded.** Before the creation of the files of the host of the experiment (`Experiment.csproj`,
`Program.cs`, `src/StrictDecode.cs`, `Run-Experiment.ps1`), before the first build and
before the first call to the trained state. The only thing read by this moment
is the live product code and the report of the ninety-eighth experiment.

**Where the numbers are taken from.** All the numbers of the composition of the data below are derived by my
own arithmetic from the live code of the piece splitter
(`01.Tokenizer/RegexSplitter.cs`, line 17) and of the training of the vocabulary
(`01.Tokenizer/BpeTokenizer.cs`, lines 42–80, 101–121, 581–594). Where
the ninety-eighth experiment published the same number, this is said directly; but my
conclusion is made independently and not copied.

---

## 1. What exactly is predicted about the product code

### 1.1 Reassembly loses an unknown number without a sign of an error

`01.Tokenizer/BpeTokenizer.cs`, lines 139–144:

```csharp
public string Decode(List<int> tokens)
{
    var bytes = tokens.SelectMany(t =>
        _vocab.TryGetValue(t, out var b) ? b : Array.Empty<byte>()).ToArray();
    return Encoding.UTF8.GetString(bytes);
}
```

Line 142 puts zero bytes in for an unknown number. The prediction is
**an equality**, and it is the central one for the whole experiment:

> for any sequence of numbers and any unknown number
> `u` the result `Decode([prefix, u, suffix])` **is equal byte for byte**
> to `Decode([prefix, suffix])`.

That is, the loss does not simply happen: it is indistinguishable from there having been
no unknown number in the stream at all. I predict 16 of 16
exam streams.

I also predict that neither the returned value, nor an exception, nor any
public property of the class reports the loss: the type of the return is `string`,
the only output is a string.

### 1.2 There is a check of numbers in the product, but only in the detailed mode

`09.Inference/TextGenerator.cs`: lines 188–190 (the numbers of the prompt) and 230–231
(each number chosen) check a number against `_model.Config.VocabSize` and
`tokenizer.VocabSize` and throw `TEXT_GENERATOR_TOKEN_ID_INVALID`. **Both
checks are guarded by the condition `detailed`.** The ordinary path (lines 75–90 →
`GenerateCore` 155–251) makes no checks and reaches line 246
`tokenizer.Decode(generated)`.

The prediction: on one and the same state, one and the same random
seed and one and the same stream of numbers the ordinary path will return a string, and
the detailed one will throw an exception. This is **not** a mismatch inserted by the experiment, it is
the current design of the product.

### 1.3 An unknown number arises naturally, without an insertion

The ninety-eighth experiment proved: at a request of a vocabulary of 2048 on this corpus
336 are actually obtained, and the loop of the training exits on the exhaustion of the pairs
(line 72) without reporting anything. A caller who calculated the size of the matrix
of representations of the model from the requested 2048 gets a model with 2048 outputs and
a vocabulary with 336 inputs. Then the model **lawfully** chooses a number from the range
336…2047 that is not in the vocabulary.

The prediction: with the setting of the model `VocabSize = 2048` and a trained vocabulary of 336
the share of the numbers unknown to the vocabulary equals (2048 − 336) / 2048 = 0.8359. Of
eight numbers chosen I expect **from 6 to 8 unknown ones, most probably 7**.
The probability that all eight turn out to be known equals
(336/2048)^8 = 0.164^8 ≈ 5.2 · 10⁻⁷, therefore on 20 random
seeds I predict **20 of 20** triggers: the detailed path refuses,
the ordinary one answers silently.

With the setting of the model `VocabSize = 336` (the caller read the actual
size) there can be no unknown numbers: I predict **0 of 20** refusals and
a byte-for-byte match of the ordinary and the detailed paths on all 20 seeds.

---

## 2. The composition of the data: the numbers derived before the run

The training text is the common set "a trainable translation memory"
(`35-P-fixture-packs.md`, lines 119–141), eight lessons, the source and the translation
of each on a separate line, 16 lines joined by one line feed.

| Quantity | Prediction | How it is derived |
|---|---:|---|
| Characters in the 16 training lines without separators | 350 | the sum of the lengths of the lines by hand |
| Characters in the training text with 15 separators | 365 | 350 + 15 |
| Bytes in the training text | 497 | 198 Latin ones + 132 Cyrillic characters × 2 + 20 spaces + 15 separators |
| Occurrences of pieces in the training text | 83 | 40 Latin ones + 28 Cyrillic ones + 15 separators |
| Different pieces | 21 | 11 Latin ones + 9 Cyrillic ones + 1 line feed |
| Bytes in the different pieces | 158 | 58 Latin ones + 99 Cyrillic ones + 1 |
| Ceiling of the size of the vocabulary | 393 | 256 + (158 − 21) |
| Characters in the 16 exam lines | 350 | the sum of the lengths |
| Bytes in the exam | 482 | 198 + 132 × 2 + 20 |

All nine numbers matched the ones published by the ninety-eighth experiment. This is
the first check of my measuring instrument on a reference case with an answer known in advance:
the arithmetic is independent, the answer is the same.

The list of the 21 different pieces (a prediction, it is checked by the run): the Latin ones
`Anna`, `Boris`, ` opened`, ` closed`, ` open`, ` close`, ` the`, ` door`,
` window`, ` did`, ` not`; the Cyrillic ones `Анна` ("Anna"), `Борис` ("Boris"), ` открыла` (" opened", of a woman),
` закрыла` (" closed", of a woman), ` открыл` (" opened", of a man), ` закрыл` (" closed", of a man), ` дверь` (" the door"), ` окно` (" the window"), ` не` (" not"); plus a line
feed.

### The trained state

| Quantity | Prediction |
|---|---:|
| Requested size of the vocabulary | 2048 |
| Actual size of the vocabulary | **336** |
| Merges learned | **80** |
| Requested size reached | no |
| Reason of the exit of the loop of the training | the exhaustion of adjacent pairs, line 72 |

### The exam on the trained vocabulary

I predict 68 tokens in all and line by line
(4, 3, 4, 3, 4, 3, 4, 3, 6, 4, 6, 4, 6, 4, 6, 4): each exam piece
occurs in the training text byte for byte, therefore it is compressed into one token.

---

## 3. Three correctness panels, with the threshold of degeneration named in advance

### 3.1 Lawful streams (all the numbers are known)

The prediction: arm A (the product) and arm B (the correction) give a result that is **the same byte
for byte** on 16 of 16 streams, and reassembly is exact on 16 of 16.

**The threshold of degeneration is named in advance: 16 of 16.** The trivial rule, a vocabulary
trained with a requested size of 256, that is, not a single merge, will give
**also 16 of 16** exact reassemblies. So the indicator "exact reassembly on
lawful streams" is **degenerate** and cannot be a proof of a training.
I predict this before the run and not after it.

### 3.2 Streams with an unknown number

| Case | Arm A (the product) | Arm B (the correction) |
|---|---|---|
| An unknown number in the middle | silently loses it; the result equals the stream without it | a refusal with the position and the number |
| An unknown number at the beginning | silently loses it | a refusal |
| An unknown number at the end | silently loses it | a refusal |
| A negative number (−1) | silently loses it | a refusal |
| The number is exactly equal to the size of the vocabulary (336) | silently loses it | a refusal |
| An obviously too large number (100000) | silently loses it | a refusal |
| Two unknown numbers | silently loses both | a refusal at the first |
| A stream only of unknown numbers | returns an empty string | a refusal |

Losses detected: I predict A = **0 of 8**, B = **8 of 8**.

**The threshold of degeneration of this indicator is named in advance, and it equals 8 of 8.**
A trivial "detector" that always refuses everybody will get
8 of 8, exactly as many as the right correction. Therefore the indicator
of the detection is **degenerate by itself**, and it must not be presented alone. It
has a meaning only in a pair with panel 3.1: the correction is considered useful only
if the detection equals 8 of 8 **and at the same time** the lawful streams are preserved
byte for byte 16 of 16. This pair is what I predict.

### 3.3 A real zero: there was no training at all

A fresh instance: `_vocab` is empty (line 23), `_merges` is empty (line 24).

| Quantity | Prediction |
|---|---:|
| Size of the vocabulary | 0 |
| End-of-answer token (`EosToken`, line 38) | −1 |
| Tokenization of the exam works | yes, it gives out the numbers of bytes |
| Tokens in the tokenization of the exam | 482 (one per byte) |
| Exact reassembly, lines out of 16 | **0** |
| Lines reassembled into an empty string | **16 of 16** |

This is a recheck of the finding of the ninety-eighth experiment. It reported 20 of 20 on
its panel of 20 lines; my panel is 16 exam lines, therefore
I predict 16 of 16. If its assertion is right, the share must be exactly
100% and not "almost all".

### 3.4 The trivial rule: a vocabulary of 256 byte tokens

A training with a requested size of 256: the loop `while (_vocab.Count < vocabSize)`
(line 69) will not be executed even once, because the vocabulary already contains 256
elements.

| Quantity | Prediction |
|---|---:|
| Size of the vocabulary | 256 |
| Merges learned | 0 |
| Tokens in the tokenization of the exam | 482 |
| Exact reassembly, lines out of 16 | **16 of 16** |
| The number 256 is recognised as unknown by arm A | no, it is silently lost |
| The number 256 is recognised by arm B | yes, a refusal |

The last two rows are the control assigned by the passport ("without appended256
A/B are the same; B with 256 must refuse"), executed on the product
decoder.

---

## 4. The boundary of the training: the fingerprints

Two independent ways, both are calibrated on reference cases before they are trusted.

- Way 1 is the fingerprint of the canonical serialisation
  (`ComputeStateSha256`, lines 176–179).
- Way 2 is a behavioural one: the sequences of tokens on a constant set
  of probes plus a direct reading of the size of the vocabulary; it does not use the serialisation at all.

Why two: the public computation of the fingerprint and the public saving of the state go
through one and the same internal serialisation (lines 556–576), therefore one
wrong idiom in two places would have made the experiment's own check falsely green.

| Transition | Prediction of way 1 | Prediction of way 2 |
|---|---|---|
| Before the training → after the training | will change | will change |
| After the training → after 16 tokenizations | will not change | will not change |
| After the tokenizations → after 16 lawful reassemblies | will not change | will not change |
| After the lawful reassemblies → after 8 reassemblies with an unknown number | **will not change** | **will not change** |

The last row is a separate prediction: a failed reassembly must not change
the trained state. According to the code of lines 141–143 the state is only read, there is no
writing.

The calibration of the measuring instrument on reference cases whose answer is known in advance:

| Reference case | The right answer is known in advance | Prediction |
|---|---|---|
| Two vocabularies trained on one text | the same | both ways will say "the same" |
| A vocabulary on the training text against a vocabulary on the exam text | different | both ways will say "different" |
| A fresh vocabulary against a trained one | different | both ways will say "different" |

If at least one way cannot detect a difference known in advance, it
is unfit, and its green answer in the main part of the experiment is not considered
a proof.

---

## 5. The calibration of the extraction of the vocabulary

Arm B must know the bytes of the tokens, and the field of the vocabulary in the product is private. The bytes
are taken from the canonical artefact: `Save(Stream)` (line 162) and the parsing of the same
artefact that the product itself uses
(`ValidateAndLoadCanonicalArtifact`, lines 244–394; this is how it is read by
`TextGenerator`, lines 176–180).

Therefore a third decoder is introduced, a literal copy of the sequence of the calls
of the product (lines 141–143) over the extracted vocabulary, without any check.
The prediction: its output is **equal byte for byte** to the output of the product on **all**
the streams, including the streams with an unknown number, 24 of 24. If it diverges
in at least one case, the extraction of the vocabulary is wrong and all the numbers of arm B
are invalid. This is a check of my measuring instrument and not a result of the experiment.

---

## 6. What this prediction certainly does not cover

- The neural part of the passport (the common trained start `h64-rms-row/v1`, four
  updates of the fine tuning, the insertion of the number 256) is **not executed** here.
  This is a real zero of executions and not an absence of a measurement. The reason is named in
  the report.
- The vocabulary of the common trained start has the form `"codec": "byte-identity-256"`
  and does not use the product `BpeTokenizer` at all, therefore training a word-piece
  vocabulary and that neural start are different trainable units.
- The model in the experimental arm of the generation is not trained: it is
  a controlled source of token numbers for the real product
  generator. The trainable unit of the experiment is the table of merges of the vocabulary.
- Nothing is predicted about the time: the measurements are of the order of milliseconds, the warm-up
  and the order of the execution are not controlled.

---

## 7. The most probable place of a miss, named in advance

1. **The share of unknown numbers among the eight.** A model with random weights gives not
   a uniform distribution: the logits depend on a random matrix
   of representations, and a sampling with the temperature 1 may turn out to be biased.
   I expect 6–8, but if 4–5 comes out, the mechanism of the bias will have to be analysed.
2. **The stop marker.** In the ordinary path the end-of-answer token equals
   `vocabulary size − 1` = 335, and into the detailed one I pass the same value, so that
   the paths are comparable. If the ordinary path stops earlier on this token,
   the lengths of the answers will diverge for a lawful reason, and this will have to be separated from
   the loss.
3. **The strictness of the parsing of the canonical artefact.** The parsing requires a continuity
   of the numbers and exactly 256 basic one-byte tokens (lines 353–362). If
   the trained vocabulary violates this, the extraction of the vocabulary will fail, and arm B
   will have to be built otherwise.
