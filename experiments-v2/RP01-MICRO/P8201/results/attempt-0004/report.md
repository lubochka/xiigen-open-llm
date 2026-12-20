# Experiment 82: one file on both sides of the division of the training data

The card of the experiment: "E09: one file on both sides of the split",
(`docs/plans/replanning-possible-diffs/experimets/cards/P82-file-split.md`),
the passport of the run P82-PRIMARY-01, the row of the index Q082.
The host of the experiment: `experiments-v2/RP01-MICRO/P8201`.
The final run: `results/attempt-0004` (the attempts 0001–0003 are saved, see section 9).

## 1. What was checked, in human words

The project has a predictor of the next node of the parse of code: it looks at a place in
the parse tree of a program and says which kind of node stands further. It learns on
a stream of nodes of several files laid out in a row into one list. The training part
is cut off by the share 0.8 of the total number of nodes, and this share falls **into the middle
of the second file**: a part of its nodes got into the training, a part remained outside.

The card of the experiment supposed that it is bad to do so: one file stands on both sides
of the cut, and this must spoil the training. The change being checked is to take into the training
**the whole first file and nothing more**, if it fits into the same share 0.8.

## 2. The outcome, directly, without softening

**The hypothesis of the card is REFUTED.**

| verdict | value |
|---|---|
| `execution_status` | `COMPLETED` (self-checks with mismatches 0, the exit code 0) |
| `learning_validity` | `VALID_FOR_NAMED_UNIT` (the training took place in both arms, see section 5) |
| `hypothesis_status` | `CONTRADICTED` |

The named measure: the number of right predictions of the kind of the next node on the external
examination of 54 cases, the main panel.

- the arm "as now" (the first floor(0.8 × N) nodes of the common stream): **42 of 54**;
- the arm "the whole first file": **38 of 54**;
- the difference: **−4 cases**, in favour of how it is done now.

The cutting of the second file in the middle by the share 0.8 **does not harm** on this panel:
the larger volume of the training wins. A negative outcome is as full a
result as a positive one and is recorded on a par with it.

The whole difference sits in two examination files of four:

| examination file | cases | the arm "as now" | the arm "the whole first file" |
|---|---|---|---|
| the first (a `for` loop) | 16 | 15 | 15 |
| the second (a `for` loop) | 16 | 15 | 15 |
| the third (a guard `if`+`return`) | 11 | **6** | **4** |
| the fourth (a guard `if`+`return`) | 11 | **6** | **4** |
| in all | 54 | 42 | 38 |

The explanation is simple and can be checked: the first training file consists of loops, the second
of guard checks. The arm "as now" captured 26 nodes of the second file, and
exactly they give the knowledge about guard constructions. The arm "the whole first file"
threw all of them out and lost exactly on the guard examination files, 2
cases on each. On the files with loops both arms give the same 15 of 16.

What the card called "a contamination from a cut in the middle of a file" turned out in fact
to be **the only source of knowledge about the second form of code**.

## 3. What exactly was compared and where it is in the live code

The only variable factor is which nodes get into the training. Everything else is
the same: one set of samples, one external examination, one formula of the vector, one
distance function, two fresh predictors with five neighbours each, the transitions between files
are excluded in both arms.

The rule that the arm "as now" repeats is taken from the live code
`35.ExperimentsV2/Experiments/E09StructuralKnn.cs`:

```csharp
int split = (int)(tokenVectors.Count * 0.8);    // line 30
var train  = tokenVectors.Take(split).ToList(); // line 31
var val    = tokenVectors.Skip(split).ToList(); // line 32
```

There it is also visible where a transition between files comes from: the pairs are made by a shift of the whole
stream by one node, and at the joint of two files a pair "the last node
of the first file → the first node of the second" is obtained:

```csharp
var trainingPairs = train.Zip(train.Skip(1))    // line 64
    .Select(p => (p.First.Vector, p.Second.BpeId)).ToList();
knn.Train(trainingPairs);                       // line 67
```

The training and the prediction are called in the experiment from the product as they are,
`12.SemanticCompiler/Prediction/StructuralKnn.cs`: the training is line 177,
the prediction line 207, the number of trained pairs line 242, the building of the vector
line 79, the marking of the kind of a node line 159. The adapter of the experiment
(`src/E09FileSplitSeam.cs`) retells only the traversal of the nodes of a file
(a retelling of lines 102–124) and, separately, the rule of five neighbours for the diagnostic and
the third panels (a retelling of lines 207–224). The rightness of the retelling of the rule of five neighbours
is proved: on all 54 cases of both arms it gave exactly the same as the product
prediction, divergences **0** (`faithfulness.json`).

An important detail of the live code that the experiment took into account: the number of the file **is**
in the vector (line 153), but the distance function (lines 27–35) **does not read** it.
Therefore the difference of the arms cannot come from a "self-recognition of the file", only from the composition
of the training pairs. The field "number of neighbours" is also in the vector and also does not take
part in the distance.

## 4. The numbers of the final run

| what was measured | the arm "as now" | the arm "the whole first file" |
|---|---|---|
| files in the training | two | one |
| training nodes | 97 | 71 |
| training pairs | 95 | 70 |
| different places of the training | 95 | 70 |
| different vectors | 39 | 29 |
| different labels | 15 | 14 |
| right predictions, the main panel | 42 of 54 (0.7778) | 38 of 54 (0.7037) |
| coverage of the reference by the encoder | 54 of 54 | 54 of 54 |
| different answers on the examination | 11 | 10 |
| control of degeneration: one most frequent answer | 8 of 54 | 8 of 54 |
| whether the arm goes beyond this control | yes | yes |
| latency for 54 predictions | 12.0 ms (222 µs for one) | 9.0 ms (166 µs for one) |
| size of the memory of the predictor | 95 pairs, an estimate of 1900 bytes | 70 pairs, an estimate of 1400 bytes |

The control numbers that were required to be printed directly:

- the nodes in the first file: **71**;
- the nodes in the second file: 51; in all in the training stream: **122**;
- the value of the share 0.8: **97** (the integer part of 122 × 0.8);
- the share 0.8 (97) **did not match** the boundary of the file (71), so the arms are not
  identical and the difference is measurable; there is no third planting of the training;
- the transitions between files **in the training pairs are 0 in both arms**.

Separately, so that two similar numbers are not confused: a joint of files in the stream of nodes
of the arm "as now" itself exists (one piece), and it is **thrown out**. This is visible
by arithmetic and not on somebody's word: 97 nodes give 96 adjacent transitions, minus one
joint thrown out = 95 training pairs. In the arm "the whole first file" there is no joint:
71 nodes, 70 adjacent transitions, 70 pairs.

The improvements and deteriorations together: the change being checked gave **a deterioration** by 4
cases of 54 on the main measure and a small improvement of two secondary ones:
the latency fell from 12.0 to 9.0 ms, the memory of the predictor from 95 to 70 pairs. That is,
the change saves resources and loses quality; on this panel the exchange is a disadvantageous one.

## 5. The proof of the training for each arm

The trainable unit is the product predictor
(`12.SemanticCompiler/Prediction/StructuralKnn.cs`, line 166). Its trainable
state is a list of pairs "vector → label of the next node" (line 168); the training
of this unit is exactly the setting of this list (line 177). There is no neural network and
no optimiser here, and the raw data say so: "not applicable".

| proof | the arm "as now" | the arm "the whole first file" |
|---|---|---|
| predictor | fresh, five neighbours | fresh, five neighbours |
| pairs before the training | 0 | 0 |
| fingerprint of the state before | `e3b0c442…52b855` (the fingerprint of emptiness) | `e3b0c442…52b855` |
| cold answer before the training | 0 (the product promises a zero, lines 209–210) | 0 |
| pairs after the training | **95** | **70** |
| fingerprint of the state after | `93b46195…9f9c65` | `06da0bbe…07b21db6` |
| the fingerprint changed | yes | yes |
| answer to the same request after the training | label 2 = `PredefinedType` | label 2 = `PredefinedType` |

The number of pairs after the training is confirmed not by my counter but by an open property
of the product (line 242): it matched the number of the pairs passed in both arms.
The fingerprint is counted over the very set of pairs that is passed into the open method
of the training, in the order of the passing: the internal list of the predictor is closed for
a reading from outside, and the examination went **only through the open interface**.

If the fingerprint before and after had matched, there would have been no training and the experiment would have been
invalid. It did not match in either arm.
## 6. A correction to the measurement of the former experiment (the diagnostic panel)

In the original logic the label being predicted is **the ordinal number of the kind of a node inside
one file** (`35.ExperimentsV2/Experiments/E09StructuralKnn.cs`, lines
111–114):

```csharp
var kinds   = nodes.Select(n => (int)n.Kind()).Distinct().OrderBy(x => x).ToList(); // 113
var kindMap = kinds.Select((k, i) => (k, i)).ToDictionary(p => p.k, p => p.i);      // 114
```

In a training on two files one integer means **different kinds of nodes**, and
one kind gets different numbers. The reference of the card is the kind of the next node, therefore
the main measurement of this experiment goes by one common stable encoder of the kind of
a node. This is a change of **the measurement**, not a change of the training, and it is named so.

Both panels side by side:

| panel | the arm "as now" | the arm "the whole first file" | difference of the arms |
|---|---|---|---|
| a common stable encoder of the kind of a node | **42** of 54 | **38** of 54 | −4 |
| a numbering per file, as in the former experiment | **34** of 54 | **30** of 54 | −4 |

The conclusion, and it is important in both directions:

1. The comparison of the arms is **stable** to the question about the space of labels: the difference is −4 in both
   panels, the direction and the amount did not turn over. So the outcome of section 2
   is an honest one.
2. The numbering per file itself costs **8 right answers of 54 in each arm**
   (34 against 42 and 30 against 38). The ambiguous labels are **11 of 14 compared**:
   for example, the label 5 means a block of code in the first file and the statement
   `return` in the second; the label 6 means a declaration of a variable against the statement `if`.

**This is a defect of THE MEASUREMENT of the former experiment and NOT of the product.** It is checked by the live code:
the product training takes the label of the next node by the product function of the marking
of the kind of a node, `StructuralVectorExtractor.NodeTypeId` (line 199 of the same file
of the predictor and line 273 of the production consumer
`12.SemanticCompiler/SemanticCompilerFacade.cs`), and this marking does not
depend on the file at all. The numbering per file lives **only** in the file of the former experiment.

A warning that follows from this: the formerly published numbers of that experiment
on this panel are **understated by 8 cases of 54**. The file of the former experiment was not
edited in this experiment: this is a task of a separate decision, not of my surface.

## 7. The third panel: the product encoder of the label and its risk

The product marking of the kind of a node is **the remainder of the division of the code of the kind of a node by 200**
(`12.SemanticCompiler/Prediction/StructuralKnn.cs`, line 159):

```csharp
public static short NodeTypeId(SyntaxNode node)
    => (short)((int)node.Kind() % 200);
```

The labels for this panel are taken by a call of the product function itself and not by my
formula; the equality of its values to the formula "the remainder of the division by 200" is checked
separately on all **180 nodes of the panel**: divergences **0**. Therefore the formula may
be called the product one here.

The codes of the kinds of nodes of the parser go far beyond 200, so two **different** kinds
of a node may give one remainder and merge into one label.

**The direct answer by this panel: the product encoder does NOT lose right answers.**

| what was measured on 54 cases | the arm "as now" | the arm "the whole first file" |
|---|---|---|
| the full code of the kind of a node | 42 | 38 |
| the product remainder of the division by 200 | **42** | **38** |
| losses relative to the full code | **0** | **0** |
| false credits (a merging "guessed right") | **0** | **0** |

There are **0** collisions on the panel. There are 16 kinds of nodes on the panel, the codes are from 8616 to 8908,
all 16 are above 199. A reservation of honesty: the panel **could** have collided and did not
collide: its spread of codes, 292, is wider than 200, that is, a pair like 8616 and 8816 would have
given one remainder, there simply turned out to be no such pairs in the samples.

### The boundary of the risk, by a number and not by words

A panel of 54 cases is too small to judge about the encoder in general. The same
formula is counted over the whole list of the kinds of nodes of the parser:

- the kinds of nodes in the list: **565**, the codes from 1 to 9078;
- **179 remainders** are shared by different kinds of nodes;
- **552 kinds of 565** are involved in collisions;
- if only the meaningful node kinds are left (the name ends in declaration,
  statement, expression, clause of a construction, pattern of a match, directive),
  of which there are **198**, the remainders that collided are **43**.

The pairs checked line by line that occur in ordinary code:

| remainder | which kinds of nodes merged |
|---|---|
| 0 | the statement `goto` (8800) and a pattern with a declaration (9000) |
| 2 | `goto default` (8802) and a constant pattern (9002) |
| 13 | the statement `using` (8813) and the clause `when` (9013) |
| 20 | the clause `else` (8820) and a recursive pattern (9020) |
| 21 | the statement `switch` (8821) and the clause of a property pattern (9021) |
| 25 | the statement `try` (8825) and the expression `switch` (9025) |

The mechanism of the coincidence is visible: the kinds of statements live about 8800, the kinds of a match
with a pattern about 9000, the difference is exactly 200. On code with pattern matching
the product marking is **obliged** to make statements collide with parts of patterns.

### Why this risk is greater than "the space of answers"

The product marking stands not in one place but in two:

1. as **the label of the next node** at the training: line 199 of the file of the predictor and
   line 273 of the production consumer (`SemanticCompilerFacade.cs`: the field
   line 21, the creation line 45, the training line 279, the prediction line 363);
2. **in four fields of ten in the vector itself**: the kind of the node and its three parents,
   lines 145–148.

The weight of these four fields in the distance function (lines 27–35) is counted directly:
the first parent 3.0 + the kind of the node 2.0 + the second parent 2.0 + the third parent 1.5 =
**8.5 of weight**. The whole constant weight of mismatches is the syntactic role 4.0 + these
8.5 + the position in the parent 0.3 = **about 12.8** (the two depths enter by the scale
of the difference and not by a constant weight). So what passes through the product marking is
**8.5 of 12.8, about two thirds of the distance**.

Therefore a collision of remainders spoils not a secondary feature but **the greater part
of what the predictor measures the likeness of nodes by**: two different kinds of a node
become indistinguishable both in the search for five neighbours and in the answer.

## 8. The candidate of a transfer into the product: there is NONE, and here is why

This experiment does not give a separate file "candidate of a transfer".

The rule is simple: a candidate appears if the measurement showed a loss. The losses on
this panel are **0**, the collisions on it **0**. To write a transfer grounded only
by the list of the kinds of nodes would mean passing off **a risk** as **a measured defect**: this is
exactly that kind of exaggeration which the experiments must cut off.

What is done instead of a candidate: the risk is recorded by a number (section 7), and into the map
of the remaining work the next experiment is written that decides this risk by a measurement.
## 9. Why four attempts of the run are saved

Not one attempt is rewritten or deleted.

| attempt | what was in it | outcome |
|---|---|---|
| 0001 | the first run of two panels | `COMPLETED_WITH_SELF_CHECK_FAILURES`: the last stage of the script broke off when it tried to rewrite the file of the claim for the run, which it itself held open in the exclusive mode; plus two self-checks worked on my wrongly defined control number: it counted the joint of the files in the stream of nodes of the arm instead of the transitions between files in the training pairs |
| 0002 | the same two panels, the control is defined rightly, the stage is corrected | `COMPLETED`, self-checks with mismatches 0 |
| 0003 | the third panel is added, the product marking of the label | `COMPLETED` |
| 0004 | a count of the collisions over the whole list of the kinds of nodes is added to the third panel | `COMPLETED`, the final run |

Both defects of the first attempt were in **my** code of the check and not in the measurement, and this
is visible by the numbers: in all four attempts they matched to a single one: the main
panel 42 and 38, the diagnostic one 34 and 30, the product one 42 and 38, the control
of degeneration 8 of 54, the plantings of the training exactly 2, the predictions on the examination 108 plus
4 check ones. Four runs that matched are also a check of the reproducibility.

## 10. The limit of the proof

**What is proved.**

- The behaviour: on this set of samples the arm "as now" gives 42 right answers of
  54, the arm "the whole first file" 38. The hypothesis of the card is refuted.
- The sensitivity: the measurement reacts to the only changed factor, and
  the place of the reaction is found: two guard examination files, 2 cases
  each. Both arms go beyond the control of degeneration (8 of 54), so this is not
  a degenerate constant answer.
- The training: it took place in both arms, the fingerprints before and after are different, the number of pairs
  is confirmed by an open property of the product, the examination went only through the open
  interface, the cold answer before the training equals zero.
- The stability to the question about the space of labels: the difference of the arms is the same (−4) in all
  three encoders of the label.
- The rightness of the retelling: the retold rule of five neighbours matched the product
  prediction on all 54 cases of both arms.

**What is NOT proved.**

- The behaviour on code with pattern matching and the expression `switch`: it is exactly there that
  the product marking is obliged to make kinds of nodes collide, and there are no such
  constructions in these samples.
- The generality: the panel is small, 54 cases, four examination files, two training ones.
  The absence of collisions on the panel does not mean their absence in general; the reverse
  is also true: 43 remainders that collided among the meaningful kinds of nodes do not
  prove a loss of quality until the loss is measured.
- A product defect of the marking: **not proved**. Only the risk and its size are proved.
- No run of the permanent tests of the site was performed: the build and the tests are closed by
  the setting of the session and go only inside the launching script of this experiment. The product
  code and the file of the former experiment were not changed, therefore this experiment
  could not create breakages in them, but it does not present green tests of the site either.
- The numbers of the latency and of the memory are measured once on one machine and are fit only for
  a comparison of the arms with each other, not as an absolute characteristic.

## 11. What this changes in the work

1. The rule of the division of the training data by the share 0.8 does **not need** to be changed
   on this panel: the proposed replacement is worse by 4 cases of 54. A record about this went into
   the map of the remaining work.
2. The former numbers of the experiment about the structural prediction, counted by the numbering
   of the label per file, are **understated**: this must be taken into account when they are read.
3. The next experiment is open: to measure the product marking of the kind of a node on samples with
   pattern matching, where a collision of remainders is obliged to happen.
   The card of this experiment is created by the documentation session and not by the executor.

## 12. What lies where in the raw data

| file | what is in it |
|---|---|
| `environment.json` | the environment of the run, the fingerprints of the product sources |
| `fixture-keys.json` | the fingerprints of the texts of the training and examination samples |
| `gold.json` | the reference of the examination separately from the output of the predictor |
| `control-numbers.json` | the control numbers, the analytical control, the ambiguity of the label |
| `label-mapping.json` | the mapping "label → kind of a node" for each panel and each file |
| `product-codec-collisions.json` | the third panel: the check of the formula, the kinds of nodes of the panel, the collisions, the whole list of the kinds of nodes |
| `before.json` / `after.json` | the state of the trainable unit before and after the training for each arm |
| `training-pairs-arm-a.json` / `-arm-b.json` | the actual training pairs: the fingerprint of the source, the place, the vector, the kind of the next node |
| `arms.json` | the arms as a whole, all three panels line by line for each of the 54 cases |
| `faithfulness.json` | the proof of the rightness of the retelling of the rule of five neighbours |
| `metrics.json` | the final numbers, the budget, the levels of the model, the resources |
| `status.json` | the three verdicts and the named measure |
| `build.log`, `stdout.log`, `stderr.log` | the journals of the build and of the run |