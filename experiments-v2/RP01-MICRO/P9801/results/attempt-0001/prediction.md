# The prediction of the ninety-eighth experiment before the first build

The passport is "The capacity of the vocabulary of pieces of words and the price of the parsing of a text" (`P98-PRIMARY-01`
in the card `docs/plans/replanning-possible-diffs/experimets/cards/P98-tokenizer-capacity.md`,
lines 4–27), the subcase "a diagnostic of the multilingual fertility of tokens"
(the section `P98.1`, lines 198–200), the check profile "translation from English into
Russian" (the section `D04`, lines 249–261), row 98 of the queue of the single index
(`cards/00-execution-index.md`, line 140).

**When this is written.** This file is recorded BEFORE the creation of the files of the host of the experiment, BEFORE
the first build and BEFORE the first access to the trained state. I deliberately wrote
the prediction earlier than the code of the experiment and not only earlier than the build: so the prediction cannot
be fitted to a program already written. Everything below is derived by a reading of the live
product code, `01.Tokenizer/BpeTokenizer.cs` (711 lines) and
`01.Tokenizer/RegexSplitter.cs` (22 lines), with references to the lines.

Below each assertion is marked with one of two kinds. **A conclusion from the code** follows
from the mechanism that was read arithmetically, and a miss would mean that I read the mechanism
wrongly. **An estimate** is a plausible number that I did not derive strictly; a miss
is cheaper here and is analysed separately.

---

## 1. What is arranged in the mechanism being measured

**The training is the building of a table of merges.** The method of the training
(`BpeTokenizer.cs`, lines 42–80) first sets up a vocabulary of 256 one-byte
tokens (lines 48–49) and an empty table of merges (line 50). Then it cuts
the training text into pieces-words (line 66, through `RegexSplitter.Split`, line 105)
and in a loop (line 69) counts the frequencies of adjacent pairs (line 71), takes the most
frequent one (line 74), records it into the table of merges and adds a new token
(lines 75–76), after which it glues this pair together in all the pieces (line 77).

**The parsing of a text is not a training.** The method of the parsing (lines 125–135) cuts
a text into the same pieces, turns each into bytes and applies the already learned
merges (line 131 → lines 653–659). There is not a single assignment into the vocabulary or into
the table of merges in it. The same holds for the assembly back (lines 139–144).

**The deciding detail on which the whole experiment depends.** The loop of the training has TWO
exits and not one (lines 69–72):

```csharp
while (_vocab.Count < vocabSize)      // line 69: the exit by the requested size
{
    var pairCounts = CountPairs(chunks);
    if (pairCounts.Count == 0) break; // line 72: the exit by the exhaustion of the pairs
```

The second exit does not depend on the requested size at all. It works when
each piece of the training text is already compressed into one token and there are no more adjacent pairs.
If the corpus is small, it is exactly this exit that works, and the requested size remains
unreached silently: neither an exception, nor a sign, nor a record into the state.

**The merges never cross the boundary of a piece.** Both the training (line 105) and
the parsing (line 128) first cut the text by the splitter and only then work
inside a piece. Therefore not one token can span two pieces.

**The policy of the resolution of an equality of frequencies.** `MaxBy` (line 74) returns the first
element with the maximal value, and the dictionary of frequencies is built anew each round in
the order of the traversal of the pieces and of the positions inside a piece (lines 581–594). So the choice at
equal frequencies is deterministic: the pair met earlier in the order
of the first appearance of the pieces wins. The run is obliged to be reproducible; there is no source
of randomness in this chain.

---

## 2. The composition of the data counted by hand from the set of lessons

The training text is 16 lines: the source and the translation of each of the eight lessons of the translation from
English into Russian from the common set (`35-P-fixture-packs.md`, the section
"a trainable translation memory", lines 119–141), in the order source-translation,
joined by a line feed without a final line feed.

The splitter (`RegexSplitter.cs`, line 17) cuts this text into pieces-words, where
a space sticks to the next word. **21** separate different pieces are obtained,
their total length in bytes is **158**:

| Piece | Bytes | How many times it occurs |
|---|---:|---:|
| `Anna` | 4 | 4 |
| ` opened` | 7 | 2 |
| ` the` | 4 | 8 |
| ` door` | 5 | 4 |
| ` closed` | 7 | 2 |
| ` window` | 7 | 4 |
| ` did` | 4 | 4 |
| ` not` | 4 | 4 |
| ` open` | 5 | 2 |
| ` close` | 6 | 2 |
| `Boris` | 5 | 4 |
| a line feed | 1 | 15 |
| `Анна` ("Anna") | 8 | 4 |
| ` открыла` (" opened", of a woman) | 15 | 2 |
| ` дверь` (" the door") | 11 | 4 |
| ` закрыла` (" closed", of a woman) | 15 | 2 |
| ` окно` (" the window") | 9 | 4 |
| `Борис` ("Boris") | 10 | 4 |
| ` открыл` (" opened", of a man) | 13 | 2 |
| ` закрыл` (" closed", of a man) | 13 | 2 |
| ` не` (" not") | 5 | 4 |

Russian letters take two bytes each in the UTF-8 encoding, Latin ones one each;
therefore Russian pieces are longer with a smaller number of letters.

---

## 3. The main prediction: the capacity is limited here by the corpus and not by the request

**A conclusion from the code.** Each round of the loop adds exactly one new token (line 76)
and decreases the total length of the representatives by at least one. For all 21 pieces
to become single tokens, the total length must be brought down from 158 to 21, that is,
not more than 158 − 21 = **137** rounds must be performed. So the actual size of the vocabulary
cannot exceed 256 + 137 = **393**.

Both requested sizes, 629 in arm A and 2048 in arm B, are greater than 393. Therefore
**in both arms the loop will exit not by the requested size but by the exhaustion of the pairs
(line 72), at one and the same round.** Hence:

1. **The actual size of the vocabulary in arm A will be EQUAL to the actual size in
   arm B.** A conclusion from the code.
2. **The tables of merges of both arms will be the same byte for byte, and the fingerprint
   of the trained state of arm A will match the fingerprint of arm B.** A conclusion from the code:
   there is one corpus, one order, the policy of an equality of frequencies is deterministic, and
   the requested size does not take part in the choice of a pair (line 74) at all.
3. All 40 parsings and all 40 assemblies back will give in the two arms the same
   sequences of tokens, the same fertility, the same share
   of the one-byte fallback and the same coverage of the window. A conclusion from the code.
4. The actual size of the vocabulary is **not greater than 393**. A conclusion from the code.
5. The exact value of the actual size is **an estimate: 330–393, most probably
   350–385**. I did not derive it strictly: the number of rounds is less than 137 exactly by
   how often one round glues a pair together in several pieces at once, and this
   requires a step-by-step run of the greedy algorithm, which I did not do by hand.

This is exactly **the honest negative contrast of the capacity** that the card directly
foresaw (line 16: "If the actual sizes matched, this is an honest negative
capacity contrast"). On such a corpus the requested size of the vocabulary is not
an acting factor; the acting limiter is the size and the monotony of the corpus.

---

## 4. The predictions on the examination

The examination is 16 lines: the source and the translation of each of the eight examination lessons
of the same set (lines 131–139 of the set).

**A conclusion from the code, and it is also the main weakness of the composition of the data.** Each piece of all
16 examination lines matches some piece of the training text byte for byte.
The examination lines are new REARRANGEMENTS of training pieces and not new
material. Since the training will reach the exhaustion of the pairs, each training piece
will become a single token, and therefore:

- each examination line will be parsed into exactly as many tokens as there are pieces
  in it;
- there will be no one-byte fallback in the examination at all: zero of 68 tokens;
- over the examination there will be **68 tokens** in all: 40 on the eight sources (4, 4, 4, 4, 6,
  6, 6, 6) and 28 on the eight translations (3, 3, 3, 3, 4, 4, 4, 4).

**What this means for the conclusion.** Such a result proves that the vocabulary learned
exactly those pieces that it saw. It does NOT prove an ability to parse unfamiliar
words: there is not a single unfamiliar word in the examination. This is the very case about
which the section on the substitution of a training by an exact hit into a training input warns
(`plan-review-SKILL.md`, lines 2126–2132).

---

## 5. The predictions on the four control rows

| Control | Pieces | Tokens | One-byte fallback | Kind of the assertion |
|---|---:|---|---|---|
| `Борис` ("Boris") | 1 | **1** | 0 of 1 | a conclusion from the code: this is a training piece |
| `😀` | 1 | **4** | 4 of 4, that is, 100% | a conclusion from the code: the bytes `F0 9F 98 80` are not in the training text |
| `е́` | 2 | **3 or 4** | 2 or 3 | mixed, see below |
| `Identifier42` | 2 | 6–12, an estimate of 7–9 | not less than 3 | an estimate, the lower boundary is a conclusion from the code |

**About `е́` there is a separate finding of the mechanism.** This string consists of the Russian letter
«е» (the character U+0435) and a separate stress mark U+0301. The splitter
(`RegexSplitter.cs`, line 17) refers the letter to the branch of letters and the stress mark to
the branch "not a space, not a letter, not a digit", because this is a modifying mark and not
a letter. So **the letter and its stress get into DIFFERENT pieces**, and the merges do not cross
the boundary of a piece. A conclusion from the code: at no size of the vocabulary and with no
corpus will one token be able to span the letter together with its stress. The bytes of the stress
mark are `CC 81`; there is not a single byte `CC` in the training text, therefore the stress
will give two tokens of the one-byte fallback. The letter «е» is `D0 B5`; there is such a pair in the training
text (in the words ` дверь` (" the door") and ` не` (" not")), therefore it will probably become one
token, but I did not run the order of the greedy choice; hence "3 or 4".

**About `Identifier42`.** The splitter will give two pieces: `Identifier` and `42`. There are no digits in
the training text at all, therefore `42` is two tokens of the one-byte fallback.
There is no capital Latin `I` in the training text either (there are only `A` and `B`), therefore
the first byte will remain a separate token.

---

## 6. The predictions on the rightness, and honestly about the degeneration

**An exact assembly back: 20 of 20 in each arm.** A conclusion from the code: the assembly
(lines 139–144) simply glues the bytes of the tokens together, and all the tokens given out by the parsing
are present in the vocabulary.

**And at once the threshold of degeneration of this indicator: also 20 of 20.** A conclusion from the code:
if the training is asked for a size of the vocabulary of exactly 256, the loop in line 69 will not make
a single round, the table of merges will remain empty, and the parsing will give out one
token per byte. The assembly back will return the original text exactly all the same. So
**the indicator "an exact assembly back" is reachable with a ZERO training and says nothing about
the training.** I am obliged to say this directly and not to show 100% as
a success.

**The coverage of a window of 2048 tokens: 100% in both arms, and this is also a degenerate
indicator.** A conclusion from the code: the longest examination translation is 4 tokens
after the training and 39 bytes without a training; both are incomparably less than 2048. The threshold
of degeneration is the same 100% without any training.

**The indicators where the trivial rule does NOT equal the training.** These are the fertility and
the compression. Without a training the examination would take 482 tokens (exactly the number of bytes: 198 on
the sources and 284 on the translations). After the training 68. A conclusion from the code:

| Indicator | Without a training (the trivial rule) | After the training | Kind of the assertion |
|---|---:|---:|---|
| Tokens for the whole examination | 482 | 68 | a conclusion from the code |
| Tokens per character, the sources | 1.000 | 0.202 | a conclusion from the code |
| Tokens per character, the translations | 1.868 | 0.184 | a conclusion from the code |
| Tokens per character, in all | 1.377 | 0.194 | a conclusion from the code |
| Compression relative to the bytes | 1.00× | 7.09× | a conclusion from the code |

There are 350 characters in the examination: 198 on the sources and 152 on the translations.

**The share of examination lines parsed with the minimal possible number of tokens:
16 of 16 after the training against 0 of 16 without a training.** A conclusion from the code. This is
the only indicator of the rightness in the experiment where the trivial rule
loses, and it also rests only on the fact that the examination is assembled of training pieces.

**The control rows without a one-byte fallback: 1 of 4 after the training against 0 of
4 without a training.** A conclusion from the code.

---

## 7. The prediction of the fingerprints: how a training differs from a parsing

**A conclusion from the code.** The fingerprint of the trained state (the open calculation,
`BpeTokenizer.cs`, lines 176–179) is obliged to behave so:

- before the training and after the training it is **different** (the training changes the state);
- after the training, after 20 parsings and after 20 assemblies back it is **one and the same**
  (the parsing and the assembly do not change the state; there are no assignments in them).

This is exactly the proof of the boundary "a training against not a training" that
the owner of the project asked for.

**The check of the check itself.** The fingerprint through the open calculation and the open
saving of the state go through one and the same internal serialisation (lines
556–576), therefore the same error in both places would be unnoticeable. Therefore
the experiment will have a SECOND, independent way: a fingerprint of the observed behaviour,
the sequences of tokens on a constant set of probes plus a direct reading of the size
of the vocabulary. It does not use the serialisation. And both ways will be calibrated on
standards with a knowingly known answer: for two vocabularies trained on one text
both ways are obliged to give "the same"; for two vocabularies trained on different texts
both ways are obliged to give "different". If some way does not distinguish knowingly
different states, it is broken, and I will say this and not show a green check.

---

## 8. The prediction of the defect found and of its correction

**Defect 1: the price of the parsing grows together with the size of the vocabulary even when this is
useless.** The application of the merges (lines 653–659) passes for EACH piece over
the WHOLE table of merges:

```csharp
foreach (var (pair, token) in _merges)   // line 656
    ids = MergeChunk(ids, pair, token);
```

A piece of one byte will cause as many passes all the same as there are merges in
the table. A conclusion from the code: the number of calls of the gluing in an arm equals the number of pieces
multiplied by the number of merges. With about 80 pieces on 20 lines and about
110–137 merges this is of the order of 9–11 thousand calls where there are
about 430 useful gluings.

**The correction that I will check.** In the copy inside the host of the experiment the parsing will
choose not "all the merges in turn" but only the merge with the smallest number of
those that really occur in the present piece, and repeat this while there are such ones.
A conclusion from the code why this is obliged to give THE SAME result: the merge number `r`
creates the token `256 + r`, and a pair containing this token can take part only
in a merge with a number greater than `r` (this is pinned by the check of canonicity, lines
370–377). So after the processing of number `r` a pair with a number not greater than `r` cannot
appear, and "all in order" and "each time the smallest of those present" give
the same parsing. The check for a deception is a direct one here: the corrected parsing is obliged
to give out byte for byte the same sequences of tokens on all 20 lines in both
arms. If it did not, the correction is wrong, and this will be recorded as a miss and not
as a gain.

**The prediction of the gain: an estimate.** The number of calls of the gluing will fall about 20–25
times (from the order of 9–11 thousand to the order of 500). The gain in time will be noticeably
more modest in its share, because a pass without a match is cheap (an early exit, lines
623–633), and on such short lines the share of the overhead is large. I will make a separate
reservation: this is a measurement of one run, and I will not call the reason of a difference in time proved without
a separate control.

**Defect 2: an untrained vocabulary silently loses the text at the assembly back.** A fresh
instance has an EMPTY vocabulary (line 23) and not 256 basic bytes: the 256 bytes
are set up only inside the training (lines 48–49). The parsing on such an instance
works and gives out the numbers of bytes, and the assembly back (line 142) puts zero bytes in for each
unknown number and returns **an empty string**, without
an exception and without a sign of an error. A conclusion from the code: an instance without a training
will have an exact assembly back of 0 of 20 with an outwardly successful parsing. This is a real
zero "the training was not executed", and it must not be confused with an error.

**Defect 3: the unreachable requested size is not reported to anybody.** A conclusion from
the code: the training exits by line 72 silently. A caller who calculated the size
of the matrix of representations by the requested 2048 will get a vocabulary of about 350–393
tokens and will learn about this only if he reads the actual size himself.

---

## 9. What this experiment will not prove, in advance

- Nothing about the quality of a neural model: by the construction there are zero neural updates in the experiment,
  and a smaller number of tokens by itself does not promise accuracy.
- Nothing about the fertility on unfamiliar words: the examination is assembled of training pieces.
- Nothing about large corpora: the conclusion "the capacity is limited by the corpus" is obtained on
  a corpus of 158 different bytes and is not transferred to other sizes.
- Nothing about the reason of a difference in time: there is one run, there is no separate control of the noise.

---

## 10. How to count a miss

If the actual sizes of the vocabulary in the two arms turn out to be DIFFERENT, or the actual
size exceeds 393, or a one-byte fallback appears in the examination, or the fingerprint
of the state changes after a parsing, then I read the mechanism wrongly, and an analysis
of the miss down to the concrete line of the code is obligatory and more important than a hit. A miss in
the exact number of the actual size inside the predicted range is a miss
of the estimate and not of the mechanism; it will also be named.
