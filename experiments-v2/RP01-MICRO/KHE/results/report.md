# KH-EXT-01: an insufficient next set does not erase the trained memory of methods

The domain is programming in C#, the mechanism is a table of pairs of neighbouring methods, the five nearest. The executor is the default model of the session, there was no checker.

**The execution is done:** both arms, the code 0, the budget as assigned.

**The validity of the training: valid:** before the training there are no answers, after T1 both have 4 of 4; a constant `Loop` would give as much: the subject is the preservation of the memory and not the distinguishing of classes.

**The hypothesis is confirmed:** B rejected the unsuitable set and retained four answers, A lost them by the replacement.

| Passport | Value |
|---|---|
| Source | `12.SemanticCompiler/Prediction/MethodKnn.cs`, a copy in `35.ExperimentsV2/Experiments/Rp01Micro/KHE/Source` |
| Budget | 4 training inputs, 3 native `Train`, 24 logical queries = 12 closed by the threshold + 12 predictions; warm-up, repetitions, optimizer 0 |
| Parameters | 5 neighbours, the threshold of the reader is 4 pairs, the labels are canonical |
| Raw data | `arm-A.json`, `arm-B.json` next to it |

## What was changed

The only factor is the admission of a set **before** the destructive replacement: `Train` clears the memory and then leaves the neighbours of one file that go in a row. A admits based on the number of methods, B only with four suitable pairs. The rest is identical; the pairs are counted in both arms, therefore the price of A is not pure.

## The chain and the data

The source → the extraction → the admission → `Train` → the table of pairs → the reader with a threshold of four → the prediction from the last method; there is one recipient for both sets of an arm, the compilation was not called. T1 is a file with five methods, the four next labels are `Loop`; T2 is four files with one method each, they do not form pairs; the exam is four other files, the reference is `Loop`.

## What came out

| Stage | A0 | A1 | A2 | B0 | B1 | B2 |
|---|---|---|---|---|---|---|
| Size of the pairs / 4 raw answers | 0; null null null null | 4; Loop Loop Loop Loop | 0; null null null null | 0; null null null null | 4; Loop Loop Loop Loop | 4; Loop Loop Loop Loop |
| Non-null /4; Loop /4; retention relative to Q1 | 0/4; 0/4; — | 4/4; 4/4; the base | 0/4; 0/4; 0 of 4 | 0/4; 0/4; — | 4/4; 4/4; the base | 4/4; 4/4; 4 of 4 |

| Training input | Admission | Methods / suitable pairs | Native Train | Size before → after | Time, ms | Processor, ms | Bytes allocated |
|---|---|---:|---:|---|---:|---:|---:|
| T1, A | accepted based on the number of methods | 5 / 4 | 1 | 0 → 4 | 302.332 | 187.500 | 4 933 968 |
| T1, B | accepted based on suitable pairs | 5 / 4 | 1 | 0 → 4 | 287.369 | 281.250 | 4 933 968 |
| T2, A | accepted based on the number of methods | 4 / 0 | 1 | 4 → 0 | 0.816 | 0 | 24 288 |
| T2, B | **rejected**, 0 suitable pairs | 4 / 0 | 0 | 4 → 4 | 1.174 | 0 | 24 288 |

The peak of the process: A 39 239 680 bytes, B 39 198 720 (−40 960). The prepared methods and the answers Q1 matched bit for bit.

## Gains and losses

The gain: B retained 4 of 4 of its right answers, A 0 of 4; there is one native `Train` less.

The losses next to it: B did not master T2, but A did not get anything from it either: its `Train` gave zero pairs and only erased the memory. The admission of B on T2 is more expensive by 0.358 ms; the processor time on T1 is higher by 93.75 ms (six steps of the counter, causality is not established); the clock time of B is 14.96 ms less, the allocations matched.

## The limit of the conclusion

One run per arm, the order A→B. What is not proved is the distinguishing of classes, a transfer to unfamiliar structures and the behaviour of a set with one to three suitable pairs: B will reject it too, a real loss of knowledge. A product caller with such sets is not established from the source.

The candidate is `candidate.md`, the product did not change. A divergence of the card: the destination of the result points at this directory, an early paragraph at a directory in the documentation.
