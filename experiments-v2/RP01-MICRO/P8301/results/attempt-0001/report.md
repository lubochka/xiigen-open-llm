# Experiment 83: the mechanism ceased to consider a one-line method "empty" and distinguished two kinds of methods

The domain: the recognition of the structure and of the roles of code in C# (the check profile D02).
The executor: Claude Opus 5, the default mode of the session, without an override.
The checker: the parent coordinating session; it checked the raw data personally
after each of the four reports. There was no separate worker-checker:
the limit "not more than one active worker" is in force, and this was not replaced by a self-check
of the program (self-checks with a mismatch: 0).

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The unit of the training is the memory of neighbours by
the feature sets of a method (`SemanticCompiler.Prediction.MethodKnnPredictor`).
The raw state before the training: 0 pairs, the average distance to the nearest neighbour
1.000, the answers on the four questions of the examination are a constant "mixed", the fingerprint
of the training material `e3b0c442…b855` (the fingerprint of emptiness). After the training: 4 pairs
in each arm, the average distance 0.000, the fingerprint of the material of arm A
`10504ada…9d3b`, of arm B `6f4c8d22…319f`: the fingerprints are different, so the arms learned
on different material and not on one and the same.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: the hypothesis of the card "an expression body
must not be empty" is confirmed for the named measure at two settings.

The sources: the passport P83-PRIMARY-01 (the card
`docs/plans/replanning-possible-diffs/experimets/cards/P83-expression-body.md`,
the fingerprint `e76e30dd42d95e1f…`); the raw files of this directory; the command of the start is
`pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8301/Run-Experiment.ps1"`,
one run, the exit code 0. The fingerprints of the product sources read before
the run and compared by the launcher: the mechanism `e42454308aa5789d…`, the facade-consumer
`54b8b6d8abe92b21…`, the settings `4e79da4fc7654223…`.

**For each number below the setting is stated: ONE NEIGHBOUR (as the card orders) or
FIVE NEIGHBOURS (as in the product). The settings must not be mixed.**

## What was changed

One factor: whether to read the expression body of a method when there is no block body.

The source file and method: `12.SemanticCompiler/Prediction/MethodKnn.cs`, the closed
halves of the extraction of features: the packing of the signature (lines 122–134) and the set
of features for the distance (lines 137–151).

Arm A is the product code as it is. In the absence of a block body the set of features
comes out empty (an early exit, lines 140–141), and the signature gets a word-stub
(lines 125, 131, 132): `fn Task<int> M() [Empty]`.

Arm B is the only change: when there is no block body but there is
an expression body, its subtree is read together with the expression itself; when there is neither
the one nor the other, an empty set as before.

Where a lesson writes the skill and who reads it: the training replaces the table of the training
pairs (lines 195–206), the answer chooses the nearest pairs by the distance between the sets
of features (lines 259–272). In the product the same mechanism is called from the facade
of the compiler of meanings: the training is `SemanticCompilerFacade.cs` lines 183–198,
the answer lines 368–378.

Why a copy of the extractor was needed: both halves are closed, they cannot be called
separately from outside. The copy lies in
`experiments-v2/RP01-MICRO/P8301/src/E13ExpressionBodySeam.cs`, the edit is hidden behind
a switch, and the rightness of the copy is proved by a number: with the edit switched off it
matched the product extraction by the signature, the set of features, the number of the file and
the place in the file in **12 cases of 12, mismatches 0**. The training and the answer in both
arms are performed by one and the same product predictor, therefore the equality
of everything except one factor is ensured by construction and not by a promise.

## What it was checked on

The training data of the card: four files of two methods each. The first is an asynchronous
one-liner and its block twin; the second: both are asynchronous block ones; the third is
an ordinary one-liner and its block twin; the fourth: both are ordinary block ones.
One pair "the first method → the second method" per file, that is, **4 training pairs per
arm, 8 for the experiment**: exactly the admission threshold of the product (not fewer than four pairs,
`SemanticCompilerFacade.cs` lines 196 and 370).

The examination: the same four first methods under the name `Query`, each in its own class,
they are not passed to the one being trained. The right answers are counted by the **product** function
of the kind of a method (lines 297–310) and matched the ones declared by the card in 4 cases of 4:
asynchronous, asynchronous, mixed, mixed.

The initial state: a fresh empty memory for each arm. The examination is taken only
through the open access of the product.

It is not declared that the set compiles: the parser builds a syntax tree,
the calls `R()` and `Calc()` are not defined anywhere, and this does not hinder the extraction.

The budget, separately:

- **the main budget of the card: exactly 20 predictions** (4 cold ones + 4
  control ones each on the training methods and 4 examination ones in each arm), actually
  20, the counter is a mechanical one;
- **beyond the budget: 100 predictions**, as a separate list by six panels:
  panel 1 "a cold memory on the features of arm B": 4;
  panel 2 "five neighbours on the volume of the card": 16;
  panel 3 "the reverse order of the insertion of the pairs": 16;
  panel 4 "which half of the edit moves the numbers": 8;
  panel 5 "the edges and the two-sided defect of the distance": 0 (sets and
  distances are measured, there are no predictions);
  panel 6 "the product setting and a volume greater than the number of neighbours": 56.

## What came out

| Indicator, unit and area | Setting | A before | A after | B before | B after | Change and meaning |
|---|---|---:|---:|---:|---:|---|
| Right answers of the examination, 4 cases | ONE NEIGHBOUR | 2 | **3** | 2 | **4** | +1 case for B; "before" is a cold memory that answers with a constant "mixed" |
| Right answers on the training questions, 4 cases | ONE NEIGHBOUR | not measured | **3** | not measured | **4** | +1 case for B |
| Ties at the boundary that decide the answer | ONE NEIGHBOUR | — | **2** | — | **0** | in A an arbitrary cut decides both answers on the one-liners |
| Purity of the neighbourhood (the share of right ones among the nearest) | ONE NEIGHBOUR | — | **0.750** | — | **1.000** | +0.250 |
| Right answers of the examination, 4 cases | FIVE NEIGHBOURS, the volume of the card, 4 pairs | 2 | **2** | 2 | **2** | there is no difference: there are fewer pairs than neighbours, the whole table is taken, the votes are 2:2, a tie is decided alphabetically; the factor is not measurable here |
| Right answers of the examination, 4 cases | FIVE NEIGHBOURS, the volume 24 pairs | 2 | **3** | 2 | **4** | +1 case for B: the advantage survives at the product number of neighbours |
| Right answers on the training questions, 24 cases | FIVE NEIGHBOURS, the volume 24 pairs | not measured | **18** | not measured | **24** | +6 cases, from 75 % to 100 % |
| Purity of the neighbourhood | FIVE NEIGHBOURS, the volume 24 pairs | — | **0.750** | — | **1.000** | +0.250 |
| Ties at the boundary / of them deciding the answer | FIVE NEIGHBOURS, the volume 24 pairs | — | **4 / 2** | — | **4 / 0** | in B there are ties, but each equidistant group is homogeneous, therefore harmless |
| Empty sets of features of the 12 methods of the set | both settings | 4 | **4** | 4 | **0** | the edit removes all empty sets of the methods with an expression body |
| Training pairs | ONE NEIGHBOUR | 0 | **4** | 0 | **4** | the edit does not change the number of pairs, the composition of the features inside them changes |

Each actual answer of the short panel, ONE NEIGHBOUR:

| Question | Right | Arm A | Arm B |
|---|---|---|---|
| an asynchronous one-liner (the features of A: empty; of B: `Await, Call`) | asynchronous | asynchronous: **right by the order of the pairs, not by the meaning** | asynchronous: right |
| an asynchronous block one (`Await, Call, Ret`) | asynchronous | asynchronous: right | asynchronous: right |
| an ordinary one-liner (the features of A: empty; of B: `Call`) | mixed | **asynchronous: wrong** | mixed: right |
| an ordinary block one (`Call, Ret`) | mixed | mixed: right | mixed: right |

In arm A both one-liners got one and the same answer, because their features are
an empty set, and it lies at a zero distance at once from two training pairs with
different right answers. The right answers of these questions differ, so
exactly one of the two is inevitably wrong.

The control of degeneration, ONE NEIGHBOUR: the constant answer "mixed" gives **2 of 4**,
the constant answer "asynchronous" also **2 of 4**, a cold untrained memory
answers with a constant "mixed" and gives **2 of 4** (lines 261–262). So arm
A exceeds a constant answer **by one case**, arm B **by two**. Moreover,
the only case of arm A is won by the order of the insertion of the pairs: panel 3 presents the same
files in the reverse order, the score is again 3 of 4, but another question becomes the right one
(with the direct order the asynchronous one-liner is right, with the reverse order the ordinary one).
Arm B gives 4 of 4 with both orders, that is, it is insensitive to the order.

The two-sided defect of the distance, measured by the product function (lines 275–283):

| Pair of methods | Arm A | Arm B |
|---|---:|---:|
| an asynchronous one-liner ↔ its own block twin in meaning | **1.000, the maximum** | 0.333 |
| an asynchronous one-liner ↔ an abstract method without a body | **0.000, a perfect match** | 1.000 |
| an asynchronous one-liner ↔ a declaration of a method in an interface | **0.000** | 1.000 |
| an asynchronous one-liner ↔ an external method without a body | **0.000** | 1.000 |
| an asynchronous one-liner ↔ an ordinary one-liner of another kind | **0.000** | 0.500 |
| an ordinary one-liner ↔ an abstract method without a body | **0.000** | 1.000 |

This is how the defect is formulated, by both halves: a one-line method is at the same time
maximally far from every real method, including its own twin in meaning,
and perfectly close to any method without a block body, whatever it may be. This is
an error of the diagnostics and not a lack of features.

The edges, measured: an abstract method, a declaration of a method in an interface and an external method
give an empty set and the kind "simple" in **both** arms: the edit did not invent
anything for them. A one-liner with the condition `=> X>0?1:2` gives three features in arm B
(`GreaterThan, NumericLiteral, Ternary`) and the kind "mixed", a one-liner with
the null check `=> X??0` two features (`Coalesce, NumericLiteral`); in arm
A both are empty and named "simple".

The cost of the training transition: the time, the processor time, the bytes allocated,
the held memory and the peak of the process are **not measured**. The reason: the card directly
forbids adding a warm-up and repetitions beyond its own counters and orders that for a very
short measurement the limit of the resolution be stated instead of a number; a single
extraction over a line of about a hundred characters lies below the limit of the resolution of a one-time
measurement, and a number there would be noise passed off as a measurement. Instead of a number there is an exact
upper boundary for the additional work: arm B descends into the subtree
of the expression body only in the methods without a block body with an expression body
present: **4 methods of 12** in the set of the card and **12 of 48** in the panel
of the volume; for the other methods the path of the code is the same. The size of the state is not
changed by the edit: 4 and 4 pairs with one neighbour, 24 and 24 in the panel of the volume.

The layers of the model: **not applicable**: the mechanism is not a neural network, the training replaces
the table of training pairs, there are no steps of an optimiser (the number of updates of the optimiser is
empty, with a reason). The levels of units and flows, the executed depth: **not applicable**:
in the product the mechanism is called directly from the facade, without a wrapper of an admissible
level of the architecture; this is an observation about the present construction and not a measurement of this
experiment, and it is not touched by the transfer of this experiment.

## The gains and the deteriorations

The gains, measured: with ONE NEIGHBOUR the accuracy of the examination 3 → 4 and the accuracy on
the training questions 3 → 4; deciding ties 2 → 0; the purity of the neighbourhood 0.750 → 1.000;
empty sets 4 → 0. With FIVE NEIGHBOURS with a volume of 24 pairs the accuracy of the examination
3 → 4, the accuracy on the training questions 18 → 24, the purity 0.750 → 1.000, deciding
ties 2 → 0. Both halves of the two-sided defect of the distance are corrected.

The deteriorations: **0 cases lost**: in none of the six panels is there a question
where arm A answers rightly and arm B wrongly. The only price named is
the processor time with the upper boundary above; it is not measured by a number and should not be passed off as
a measured one. With FIVE NEIGHBOURS on the volume of the card there is no advantage
at all: both arms 2 of 4; this is not a deterioration from the edit but the limit of the measurability of such
a volume.

An expectation is not considered a result. The half of the edit that changes the packing of the signature
**does not move a single answer**: panel 4 ran the arm with the edit only in
the set of features and got the same 4 of 4; the reason is in the code: the choice of a neighbour reads
only the set of features (line 265). So this half is needed for a human being and
for the debugging output and not for the accuracy.

## The limit of the conclusion and the candidate of a change

What the measurement proves: with one neighbour and with five neighbours with a volume of 24 pairs
the reading of the expression body raises the named measure by one case of four,
removes all deciding ties, raises the purity of the neighbourhood and corrects both
halves of the defect of the distance. The mechanism is reachable in the product by default:
the switch is on (`SemanticCompilerOptions.cs` line 18, unlike
the predictor of the structure in line 15, which is switched off by default), the admission threshold is
four pairs (`SemanticCompilerFacade.cs` lines 196 and 370), the last method of the source is taken
as the question (line 377), the number of neighbours in the product is five
(lines 45–46).

What the measurement did NOT do:

1. it did not check a generalisation to unfamiliar forms of methods: the examination matches
   the training by the composition of the features, only the name of the method and the name of the class differ, and
   the distance function does not read them; this is a check of a corrected feature and not
   a check of a generalisation;
2. it did not measure the cost in seconds and bytes;
3. it did not measure the side of **the target** of a training pair: all the second methods of the set are block ones;
4. it did not touch the rule "both sets are empty, the distance is zero", therefore the real
   declarations without a body, an abstract method, a declaration in an interface, an external
   method, lie as before at a zero distance to each other and maximally
   far from every real method. For them "there are no features" is honest, and this rule
   must not be touched without a separate measurement;
5. it did not measure the behaviour on a real project volume and diversity of forms;
6. it does not declare that the set compiles.

A risk of the transfer, in a separate line: the product function of the kind of a method names an empty
set "simple" (lines 307–310), therefore **now** a one-liner that stands in
the place of THE TARGET of a training pair is trained as "simple", and after the edit it will get its
real kind. The edit changes what **is learned** and not only what
is answered. This is not covered by the set of the card.

The exact source method and the proposed transfer are in a separate file next to this one:
[transfer-candidate.md](transfer-candidate.md). The main code does not
change automatically; the decision is with the owner of the project. A separate paragraph of the candidate contains
a warning to the executor of the transfer: **the two lines of the reading of the nodes must not be made the same
as each other**: for a block body the node itself is not read (in the features of the block
twin there is no "block" at all, only three real features), and for an expression body
the expression itself is the content, and it is exactly from it that the feature of awaiting comes;
if they are made the same, the asynchronous one-liner will be reduced to one feature of a call,
exactly to the measured set of the ordinary one-liner, and the ordinary one-liner
will return to an empty set, that is, the edit will lose its meaning entirely.

The next experiment, executable without conjecture: a panel where a one-liner stands
as THE TARGET of a training pair (training files of the kind "a block method, then a one-liner"), and
with the same product function of the kind of a method it is measured how the learned
labels of the targets and the answers change. The card of this experiment is created by the documentation session, not by
the executor.

No new starts were made for the sake of composing this report; the obligatory table
of measurements (`metrics.json`) is assembled from the files of this same run.