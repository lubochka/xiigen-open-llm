# The contract of coordinates: the byte position of a token is converted into an exact UTF-16 position

Date: 29 October 2026. This is an analysis of the already saved data of the twenty-sixth experiment (the passport "Real AST coordinates and structural features", `P26-PRIMARY-01`, the subcase `P26.1`). It performs the work "turn a byte position into an exact UTF-16 position" (section R6 of the repair plan based on the audit, document 98 of 29 October 2026).

**Trainings, fits of the tokenizer, accesses to the model: 0.** The script only reads the saved files of the attempt and writes one new file of the analysis. The historical files of data and metrics are not changed by a single byte.

## What was wrong and why the check by the node did not see this

The mechanism finds a place in the text by the position of a token and reports the coordinate. The right-hand arm of the experiment ("the accumulated decoded segment") took the coordinate like this: take the first `i` tokens, decode them and take the length of the received string.

When a token boundary falls **inside a multibyte character**, this way breaks. A fragment of a character cannot be decoded: instead of a part of the character one replacement character `�` is received, and the length of the string turns out to be one more than the right one. On the control copy of the file with the comment `// ё🙂` this happened on four rows of the panel of forty: the letter «ё» takes 2 bytes, the smiley 4.

The check "is the chosen node of the parse tree the right one" does **not see** this error. The choice of the node goes through `FindToken(позиция)` (the argument is the position), and this search works over the full span of a token, which includes its leading comment too. The coordinate that had shifted by one character stayed inside the very same token, therefore the node came out right, and the column "the node matched" showed 40 of 40. The error lived only in the coordinate itself.

Hence the rule: **an exact coordinate and the chosen node are two different checks**. They must not be reduced to one indicator.

## How the correspondence is built and what is forbidden

The correspondence "a range of bytes → the start in UTF-16" is built **in one pass over the whole source text**: for every character its length in UTF-8 bytes and its length in UTF-16 units are taken, and every byte of the character is put in correspondence with the number of the UTF-16 unit with which this character begins. The original splitting of the text into tokens is not touched in this, the text of the parse tree is not rebuilt.

The forbidden way "decode the first `i` tokens and take the length" was **not used** as a universal map. It is reproduced separately and only as a counterexample: from the saved byte prefix. The reproduction matched the saved value of the right-hand arm on **40 rows of 40**, and this confirms that it is exactly the source of the shift.

## The contract of coordinates

1. The start of a token in bytes that falls **inside** a multibyte character is mapped to the start of the **containing** character in UTF-16 units, not to the next character and not to a replacement character.
2. The end of the string is the length of the **whole** text in UTF-16 units. There is no extra position beyond the end; the absence of a final line ending adds nothing and takes nothing away.
3. A combining mark is a **separate character** with its own UTF-16 position. The ordinal number of a visible sign and the offset in UTF-16 are not mixed. Separately: a position that points to the low half of a surrogate pair is not the start of a character and receives a refusal.
4. An invalid encoding receives an **explicit diagnostic outcome** with the exact number of the bad byte and not an arbitrary replacement.

## The four shifted offsets: before and after

All four are in the control copy with a non-ASCII comment; all four start inside a character.

| Token | Byte | Start of a character? | It was (the decoded segment) | It became (the contract) | Reference | Corrected |
|---:|---:|---|---:|---:|---:|---|
| 9 | 28 | no | 28 | **27** | 27 | yes |
| 11 | 30 | no | 29 | **28** | 28 | yes |
| 12 | 31 | no | 29 | **28** | 28 | yes |
| 13 | 32 | no | 29 | **28** | 28 | yes |

4 of 4 are corrected. Broken in a new way: **0**.

## The former forty rows: two independent columns

| What is checked | It was | It became |
|---|---:|---:|
| The exact offset matched the reference | 36 of 40 | **40 of 40** |
| The node matched the reference one (kind, start, length) | 40 of 40 | **40 of 40** |
| The given answer is right | 39 of 40 | **39 of 40** |

Separately by the versions of the text:

| Version of the panel | Boundaries inside a character | Offset before | Offset after | Node | Right answers |
|---|---:|---:|---:|---:|---:|
| ordinary characters | 0 | 20 of 20 | 20 of 20 | 20 of 20 | 19 of 20 |
| the control copy `// ё🙂` | 4 | 16 of 20 | 20 of 20 | 20 of 20 | 20 of 20 |

The only wrong answer is row 18 of the version with ordinary characters, the token ` for`. The coordinate there was and stays right (the offset 44 from the saved reference), the node is chosen rightly (the block of a method body). The cause of the error is another one and is not cured by positions: two different method bodies give an identical structural vector, and the tie is resolved by the insertion order. This analysis does not touch it and does not improve it.

**How the preservation of the node is proven.** Two already saved results of the parsing are compared: the node recorded by the reference for the reference coordinate and the node recorded by the right-hand arm for its own coordinate. The match of the kind, the start and the length in all 40 rows means that the replacement of the coordinate by the contract one chooses a node with the same kind and span. The parsing was not launched anew.

**How the preservation of the answer is obtained.** This is a conclusion and not a repeated launch: the answer of the predictor is a deterministic function of the structural vector, the vector is a deterministic function of the node, the memory did not change. One and the same node gives the same vector and the same answer. The limit of this conclusion is named below.

## The boundary panel

The expected values were derived by hand from the contract before the check was launched; 7 cases of 7 matched.

| Case | What it checks | Probes by bytes | Expected | Actually |
|---|---|---|---|---|
| 1. Latin letters | one byte per character | 0, 1, 2 | 0, 1, 2 | 0, 1, 2 |
| 2. The Cyrillic letter «ё» | 2 bytes, 1 unit; the middle folds to the start | 0, 1, 2 | 0, 0, 1 | 0, 0, 1 |
| 3. An emoji with a surrogate pair | 4 bytes, 2 units; the whole middle goes to the start | 0, 1, 2, 3, 4 | 0, 0, 0, 0, 2 | 0, 0, 0, 0, 2 |
| 4. A combining mark | a separate character with its own position | 0, 1, 2, 3, 4 | 0, 0, 1, 1, 2 | 0, 0, 1, 1, 2 |
| 5. A line ending of two characters | the carriage return and the line feed are two characters | 0, 1, 2, 3, 4 | 0, 1, 2, 3, 4 | 0, 1, 2, 3, 4 |
| 6. The start and the end of a node boundary | the conversion of the node boundaries into bytes and back without a shift | bytes 36 and 39 | 33 and 36 | 33 and 36 |
| 7. A string without a final line ending | the end of the text = the length of the whole text | 8, 9 | 4, 6 | 4, 6 |

Explanations of the separate cases.

- **Case 4.** The text «е» plus a combining accent mark: there is one visible sign, two UTF-16 units, four bytes. The number of the visible sign here is 0, and the offset of the second character in UTF-16 equals 1. This is exactly the prohibition of mixing two scales.
- **Case 3.** The UTF-16 position equal to 1 points to the low half of the surrogate pair; the reverse conversion returns the refusal `UTF16_OFFSET_IS_LOW_SURROGATE` and not a byte offset.
- **Case 6.** A real node of the control copy is taken: the predefined type `int` of the declaration `Start`, the span in UTF-16 units from 33 to 36. In bytes this is 36 and 39: the divergence of 3 bytes is given by the letter «ё» (+1 byte) and the smiley (+2 bytes above its own two units). Both boundaries are starts of characters; the end of the span stays an exclusive boundary.
- **Case 7.** The text `// ё🙂` without a final line ending: 9 bytes and 6 UTF-16 units. The last byte but one, 8, lies inside the smiley and folds to its start 4; byte 9 is the end of the text and equals the full length 6.

## An invalid encoding

| Probe | Bytes | Outcome of the contract | Number of the bad byte | What the forbidden way would do |
|---|---|---|---:|---|
| A byte that does not occur in UTF-8 | `ff` | `INVALID_UTF8_SEQUENCE` | 0 | it would silently put in one replacement character, length 1 |
| A cut-off two-byte character (the leading byte of «ё») | `d1` | `INVALID_UTF8_SEQUENCE` | 0 | it would silently put in one replacement character, length 1 |
| A lone continuation byte without a leading one | `91` | `INVALID_UTF8_SEQUENCE` | 0 | it would silently put in one replacement character, length 1 |

3 probes of 3 are refused. The map is **not built at all** in these cases: the caller receives the name of the refusal, the number of the first bad byte and the cause. A substitution by a replacement character does not happen: it was exactly the source of the original shift.

## The sources and the check of the origin

| File | Fingerprint | Role |
|---|---|---|
| [independent reference of the boundaries](gold-oracle.json) | `bef36c0b87ef3f4c…` pinned by the audit | the byte offsets, the reference coordinates and the nodes of 40 rows |
| [panel after the training](after.json) | `a25b48205618c433…` pinned by the audit | the coordinates, nodes and answers of both arms |
| [source text, ordinary characters](fixtures/LoopSeed.cs) | `880f9376662e4f32…` observed | 222 characters, 222 bytes |
| [source text, control copy](fixtures/LoopSeed.control.cs) | `2ea5d955be84ed63…` observed | 229 characters, 232 bytes |

The fingerprints of the first two files are compared with the ones pinned in the list of inputs of the audit; at a divergence the script stops the work. For the texts of the fixtures it was additionally checked that the boundaries of the class body recorded by the panel (23 and 220 in the ordinary version, 23 and 227 in the control one) match the ones recomputed from the text itself. The recomputation is done in UTF-16 units: the code-point index of the script's language is not equal to a UTF-16 unit, and this is the same error of scale that this work mends.

A repeated independent run of the script gave the same file of the analysis byte for byte.

## The limits of the conclusion

- **The native representation of coordinates has not changed yet.** This is a targeted proof of the contract on the saved rows and not an edit of product or experimental code. The assigned converter of token boundaries (`BpeTokenSpanMapper`) is not created here.
- **The preservation of the node** is proven by a comparison of two already saved records of the parsing by the kind, the start and the length. Two different nodes with the same kind and span cannot be distinguished by this comparison; the parsing was not launched anew.
- **The preservation of the answer** is a conclusion from the invariance of the node and of the memory and not a new run of the predictor. There were no new accesses to the memory.
- The proof belongs to the assigned panel of 40 rows and to two versions of one file. The behaviour on other texts, on vocabularies of another size and on other non-ASCII cases was not checked by this work.
- The error of the only wrong row is caused by the match of the structural vectors and not by the coordinates, and it is not touched by this work.

The script, the logs and the summary: [the evidence of the work](../../../../_runners/R29-AUDIT-R6-attempt-0001/). The full table of all 40 rows, of the boundary panel and of the encoding probes: [the result of the analysis](../../../../_runners/R29-AUDIT-R6-attempt-0001/logs/r6-output.json).
