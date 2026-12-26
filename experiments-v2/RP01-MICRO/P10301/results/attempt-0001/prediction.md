# The prediction of the executor, written down BEFORE the first build of the host of the experiment

Experiment: P103-PRIMARY-01. The head of the product: `e7b131f1880c`.
The prediction was made after reading the live mechanism (the detector, the normalization,
the student, the neighbour index, the word-piece vocabulary) and BEFORE writing the host,
BEFORE the first build and BEFORE the first launch. At the moment of writing the build had not been launched
even once.

The decisive details of the mechanism, read before the calculation:
the comparison of the markers is byte by byte (`StackDetector.cs:86`); the threshold is two markers
(`:20`); the order of the decision is TS→PY→CS (`:72-79`); the vector is normalized by length,
therefore the measure of closeness is the cosine (`KnnLogicalUnit.cs:479-485`); the base BPE
vocabulary is exactly 256 byte tokens (`BpeTokenizer.cs` in the body of `Train`).

## The numeric predictions

| Code | Prediction | Value |
|---|---|---|
| P-1 | A: the detected labels on the three lessons | `unknown`, `unknown`, `unknown` |
| P-2 | A: recipients created / lessons admitted | 0 / 0 |
| P-3 | B: the detected labels on the three lessons | `csharp`, `typescript`, `python` |
| P-4 | B: recipients created / lessons admitted | 3 / 3 |
| P-5 | The unknown input `hello` in both arms | `unknown`, there is no answer |
| P-6 | The cold arm: 4 presentations | `NO_TRAINED_UNIT`, the trainable block was not called |
| P-7 | `Train` with zero lessons | a refusal with the code `TRAINING_EXAMPLES_REQUIRED` |
| P-8 | The accuracy of A on the three named lessons | 0 / 3 = 0.0000 |
| P-9 | The accuracy of B on the three named lessons | 3 / 3 = 1.0000 |
| P-10 | The threshold of degeneration: the best constant label on the three named ones | 1 / 3 = 0.3333 |
| P-11 | The trivial rule "always abstain", all 4 inputs | 1 / 4 = 0.2500 |
| P-12 | The trivial rule "always abstain", the three named ones | 0 / 3 = 0.0000 |
| P-13 | The confidence of B on the three reread inputs | exactly 1.0000 each |
| P-14 | The share of the answers not named in the training | 0.0000 |
| P-15 | The preservation of the C# markers after the lowercasing | 0 / 2 = 0.0000 |
| P-16 | The preservation of the TypeScript markers | 0 / 2 = 0.0000 |
| P-17 | The preservation of the Python markers | 1 / 2 = 0.5000 |
| P-18 | The preservation of the markers in total | 1 / 6 = 0.1667 |
| P-19 | The word-piece vocabulary of each recipient | 320 is not reached, the reason "the pairs are exhausted", the size 256..300 |
| P-20 | The correction (a comparison without regard to case): the labels of A | `csharp`, `typescript`, `python` |
| P-21 | The correction: the accuracy of A on the three named ones | 3 / 3 = 1.0000 |
| P-22 | The correction: `hello` | stays `unknown`, there is still no answer |
| P-23 | The continuation of training: train 3, then "train further" 1 | the manifest will have 1 and not 4 |

Which markers exactly I count as present: for C# `Task<` and
`IEnumerable<`; for TypeScript `Promise<` and `Observable<`; for Python `def `
and `None`, of which only `def ` survives the lowercasing.

Why P-13 is exactly one: at the exam I pass the same set of
features as in the training and the same text, therefore the query vector matches
the stored one byte for byte, and both are normalized by length; the cosine of matching
vectors equals one, and `ExecuteAsync` rounds it to four digits.

## The conditions of a refutation

The prediction counts as refuted if at least one of these happens:

1. **R-1.** In arm A at least one lesson received a label different from `unknown`.
   This would refute I-1, the byte-by-byte comparison of the markers.
2. **R-2.** In arm B at least one of the three labels did not match
   `csharp`/`typescript`/`python`. This would refute my count of the markers
   or the threshold of two markers.
3. **R-3.** `hello` received any label of a language or a learned answer in any
   arm. This would refute the ban of the card on guessing.
4. **R-4.** The confidence in arm B turned out different from 1.0000 on at least one
   reread input. This would mean that the query vector does not match
   the stored one, that is, I read the construction of the vector wrongly.
5. **R-5.** The preservation of the Python markers turned out not to be 0.5000. This would mean
   that I listed wrongly which markers are present.
6. **R-6.** The word-piece vocabulary reached the requested 320 on a text of a lesson
   shorter than sixty characters.
7. **R-7.** After the correction to a comparison without regard to case, arm A did not give
   3 of 3, or `hello` stopped abstaining. The second would mean that
   the correction introduces false triggers, and then the correction is harmful.
8. **R-8.** The manifest after "training further" showed 4 lessons. This would refute I-9
   and would mean that there is a continuation of training in the student after all.
9. **R-9.** Any deliberate corruption from the table of conditions in `invariants.md`
   did not break its condition. Then this condition is not an acceptance.

## What I admit in advance to be unprovable by this experiment

The full set for a claim of a "trained capability" will not be here:
there is no held-out sample in the assigned set (three of the four exam
inputs coincide with the lessons), the named student has no export and no load of
the trained state, there is no continuation of training from a loaded point according to I-9.
Therefore my result is expected in advance to be an honest limited diagnostic,
and I will list what is absent in numbers and not in words.
