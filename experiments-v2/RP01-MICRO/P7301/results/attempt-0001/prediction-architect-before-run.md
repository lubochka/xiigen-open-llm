# Experiment 73: the invariants of the acceptance and the parent's calculation BEFORE the run

Written on 31.10.2026 by the parent architect before the work order was given to the executor.
The purpose of the file: to make the run able to **refute** me. Everything below
is counted by hand from the set and from the source code that was read, without a launch.

Passport: P73-PRIMARY-01, subcase P73.1 (the project is part of the trainable predictor),
the profile of the check D08 (orchestration, the order of the actions of Unit/Flow), the set SEQ-CODE.
The host: `experiments-v2/RP01-MICRO/P7301`: it is absent on the server, the attempt is the first one.
The fingerprint of the card: `bc92fbfd983b511c848e797c5027d3f9dd9370c78e93005372b92dfb2d555301`
(it matched locally and on the server).

## What the mechanism is and what the one factor is

The original mechanism is a small neural network that predicts the next predicate
(`35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, 215 lines at the head on the server).
The input now is **the number of the token** by which a row of the table of embeddings is taken
(`_embed[currentToken, j]`, lines 73–75). Then come a hidden layer of 32 with the
negative values cut off, an output layer for 6 classes, softmax and the
cross-entropy, an ordinary step of gradient descent without momentum. A row of the embedding
is updated only for the presented token (lines 164–166).

The card requires the project to get **into the input of the trainable network**. The original input
by the number of the token cannot do this: the card directly calls this a conditional
dependency of the implementation and permits "one new input adapter in the host".

I assign the adapter exactly like this: instead of choosing a row by the number of the token, the input
becomes a vector of 9 coordinates, and the embedding is computed as a sum of rows
taken with the weight of the coordinate: `emb[j] = Σ_k x[k] · E[k, j]`, where `E` is a matrix
9×32. The first 6 coordinates are one hot bit of the current predicate, the last 3 are
project A, project B, an unknown project.

Why exactly a sum and not a concatenation: with one hot bit in the first 6 coordinates
and zeros in the last 3 this formula gives `emb = E[current]`, **literally the same
number** as the original lookup in the table. That is, arm A remains the original
mechanism in the form of the computation and not a remake of it. A concatenation would have required
another shape of the model and would have violated the requirement of the card "the same shape of the model".

- **Arm A:** the last 3 coordinates are always 0. This is the card's definition of A for
  P73.1: "f(x) with an additional context input that is always set to 0".
- **Arm B:** the same vector, the last 3 coordinates are one hot bit of the project.
- Everything else is identical: 9 inputs, 32 hidden, 6 outputs, the seed 42, the learning
  rate 0.05, the same 12 pairs in the same order, 200 passes = 2400 updates
  per arm, 4800 in all.

**An honest limit that the report is obliged to name.** Arm A computes the same thing as
the original mechanism, but the stream of random numbers at the creation of the weights of a 9×32 matrix
is different from that of the 6×32 matrix in the product. So the absolute numbers of arm A are not
the numbers of the product; only the difference of A against B is a measurement. Both arms create
the weights in the same way, therefore the one factor between the arms is preserved.

## The data (the set SEQ-CODE, compared with the head on the server)

The vocabulary of the set: 0=NULL_CHECK, 1=RETURN, 2=LOAD, 3=SAVE, 4=CALL, 5=AWAIT.

The training files, the order is fixed as f1, f2, f3, f4; the transitions are only between
neighbours inside a file, 12 pairs in all:

| File | Project | Sequence | Pairs |
|---|---|---|---|
| f1 | A | 0,1,0,1 | (0→1), (1→0), (0→1) |
| f2 | A | 2,3,2,3 | (2→3), (3→2), (2→3) |
| f3 | B | 0,3,0,3 | (0→3), (3→0), (0→3) |
| f4 | B | 4,5,4,5 | (4→5), (5→4), (4→5) |

The exam on disjoint files, the reference: (A,0)→1; (A,2)→3; (B,0)→3; (B,4)→5.

**A deliberate conflict.** Without the feature of the project, token 0 has two lawful
continuations: 1 in project A (2 observations) and 3 in project B (2 observations),
an even tie. Token 3 also has two: 2 in project A (1 observation) and 0 in
project B (1 observation), an even tie. The other four tokens are unambiguous.

## My calculation BEFORE the run

### The numbers that do not depend on the direction of the tie (a strong prediction)

Arm A gives **one** answer to each token, while the conflicting tokens require two
different ones. Therefore, regardless of which side of the tie wins:

- **The exam: arm A = 3 of 4.** Exactly one of the two conflicting exam
  requests must fail; the two non-conflicting ones ((A,2)→3 and (B,4)→5) should be
  learned in 2400 updates.
- **The control of the lessons: arm A = 9 of 12.** Token 0: 2 rows of 4 are right. Token 3:
  1 of 2 is right. Tokens 1, 2, 4, 5: all 6 are right. In total 2+1+6 = 9.
- **Arm B = 4 of 4 and 12 of 12.** The feature of the project makes the pairs
  (project, token) distinguishable, 32 hidden neurons and 2400 updates are sufficient
  for this.
- **Acquired by B over A: 4 rows. Lost: 0.** One exam row and three
  control rows.
- **The ceiling of a constant answer.** The exam: the most frequent reference is SAVE, 2 of 4 →
  the ceiling 2/4. The control of the lessons: the references 1,0,1,3,2,3,3,0,3,5,4,5, the most frequent one,
  SAVE, occurs 4 times → the ceiling 4/12. Both arms must exceed it,
  otherwise the signal is a tie with the constant answer and not a real result.

### The direction of the tie (a separate, riskier prediction)

I predict: arm A will answer **SAVE to token 0** and **NULL_CHECK to token 3**,
that is, project B will win, by freshness and not by the order of insertion.

The grounds: with even numbers of observations and the cross-entropy, the equilibrium
brings the probabilities of classes 1 and 3 to approximately a half; the final choice
is decided by the last presentation of this token in a pass. In the order f1..f2..f3..f4
the last presentation of token 0 is (0→3) from f3 (the ninth pair), and of token 3 it is
(3→0) from f3 (the eighth pair). The next three pairs of f4 touch tokens 4 and 5 and do not change
the row of the embedding of token 0.

So the exam row that fails is **(A, NULL_CHECK), the reference RETURN,
the answer SAVE**.

**This is opposite to experiment 72.** There the same tie on the same data was decided
by choosing the first one in the order of enumeration in the dictionary, and the request
(B, NULL_CHECK) failed. Here the mechanism is different, a gradient with freshness, and what
must fail is a request of project A. If the run shows the opposite, my explanation of
the direction of the tie is wrong, while the strong numbers 3/4 and 9/12 will remain in
force.

### The cold calls and the unknown project

- **The cold ones (4 calls, 2 per arm): I predict 0 right ones in each arm**,
  the level of chance (1 of 6 per request). This is NOT the same evidence as in
  experiment 72: there an empty dictionary gave **a named refusal**, here an untrained
  network always answers something. The absence of a refusal is a property of the mechanism, and the report
  is obliged to say this directly and not to pass "0 right ones before the training" off as a refusal.
- **The unknown project (4 calls, 2 per arm).** In arm A the coordinates of the project
  are always zeros, therefore the "unknown" input is for it byte for byte equal to an ordinary one: its
  answer must match its own ordinary answer to the same token. In arm B
  the third coordinate receives 1, but over the whole training its row of the embedding received
  **an exactly zero gradient** (the coordinate of the input was always 0), that is, it remained
  equal to the initial value.
- **Therefore a false acceptance of a foreign area is not measured by this experiment:** a refusal
  is not prescribed in either arm. What is measurable and obligatory to check is
  the identity of the row of the unknown project with its initial value. This is exactly
  the checkable form of the condition of the card "the unknown one receives no hint of the
  target": not the behaviour but the immutability of the weights.

### The resources

- There are exactly 2400 updates per arm; the sum of the counters must be 2400, otherwise
  exam data got into the training.
- The state of B is larger by 3 rows of the embedding = 3 × 32 numbers of single precision =
  384 bytes. The other matrices are identical in size.
- Time and processor time are not to be attributed to the factor: there is one order of the run,
  the warm-up is not controlled.

## The invariants of the acceptance (what I will check personally from the files)

1. The card is not changed: the fingerprint after the run equals the fingerprint before.
2. The product files `ProbeNeuralNetwork.cs` and `E31ContinuousLoopV2.cs`
   are byte for byte the same as at the head on the server: the experiment does not edit them.
3. The line-by-line comparison of the copies: the difference of arm B from arm A is only the filling of the three
   coordinates of the project. The shape of the model, the seeds, the order of the pairs, the number of updates,
   the expression of the choice of the answer are not rewritten.
4. The initial weights of both arms are identical: compare the fingerprint of the serialized
   state before the training, it must match.
5. The sum of the counters of updates = 2400 per arm; 40 prediction calls in all.
6. The accuracy is recounted by me independently from the line-by-line log of all 40
   calls and not taken from the summary.
7. The ceilings of a constant answer are counted and exceeded; if not, the signal is not
   real.
8. The row of the embedding of the unknown project in arm B equals the initial one.
9. In arm A the answer to the "unknown project" equals its ordinary answer.
10. The return codes of the build and of the run are 0, there is one run, the claim to exclusivity with
    the number of the process is in place.
11. The report is in Russian, following the scaffold of the card, with separate
    `execution_status` / `learning_validity` / `hypothesis_status`.
12. The report says directly: this is the return of a learned law at a collision of inputs
    and not generalisation to an unseen input; and that there is no refusal in the mechanism.

---

## A remark of the parent architect after the run

This file was written on 31.10.2026 at 09:43:57 local time, the run of the experiment began
at 10:06:27, which is 23 minutes later (the time of the beginning is taken from the claim to the exclusivity
of the launch, the time of the file from the file system). The text above was not edited after the run.
Everything came true, including the risky part about the direction of the tie: arm A answered
with a save to the "check for null" (the output 3.6424 against the return 3.1585) and
with a check for null to the "save" (3.4279 against the load 3.1730), that is,
the law of the second project won by freshness, the opposite of experiment 72, where the same
tie on the same data was decided by the first one in the order of enumeration in the dictionary.
The honest reservation remains in force: a match of the calculation with the run proves that
the implementation corresponds to the explicitly written data and not that the set is read in the way
the author of the card intended.
