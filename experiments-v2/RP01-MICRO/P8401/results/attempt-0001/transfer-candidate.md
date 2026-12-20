# The candidate of a transfer P84.1: one common name of the feature for both kinds of a lambda

Experiment 84, the subcase P84.1, the check profile D02. The host of the experiment is
`experiments-v2/RP01-MICRO/P8401`, the attempt `results/attempt-0001`, the outcome
`COMPLETED`, self-checks that did not pass 0, mismatches of the copy with the product 0.
This is a proposal for a decision of Luba. The main code does not change automatically.

## The main conclusion, above everything else

**The present division of lambdas in the product is arranged contrary to the meaning: a real
difference is merged into zero, a false one is drawn apart.** It is measured by numbers:

- `(x,y)=>x+1` (two arguments) and `(x)=>x+1` (one argument): the distance
  **0.000** in the product arm A. The real difference in meaning is not visible to the mechanism
  at all.
- `x=>x+1` and `(x)=>x+1` are full twins in meaning, one and the same function
  written in two ways: the distance **0.400** in the product arm A.
  A false difference by the brackets draws them further apart than a real difference by
  the number of arguments.

The reason is not in the design of the author but in the fact that the design is not executed: the shortener
of the names of nodes contains an explicit branch of the common name `Lambda`, and this branch
**never works**, because the real names of the parse nodes are
`SimpleLambdaExpression` and `ParenthesizedLambdaExpression`, and the branch is written for
the name `LambdaExpression`, which is not in the set of the kinds of nodes. Both names fall
into the general rule that cuts off the tail `Expression` and give two different features.
It is checked by a fact: the feature `Lambda` does not occur in arm A even once, and
the actual features of a lambda in arm A are exactly `SimpleLambda` and
`ParenthesizedLambda`.

## What to change: the exact source method and the proposed edit

The file: `12.SemanticCompiler/Prediction/MethodKnn.cs`.
The method: the closed shortener of the names of nodes `AbbreviateKind`, lines 154–180.
The line that never works: 174.

```
-            "LambdaExpression" => "Lambda",
+            // The real names of the parse nodes of a lambda. The old line
+            // "LambdaExpression" never worked: there is no kind of node with such
+            // a name in the set of kinds, both real names fell into the general
+            // rule of line 177 and gave two different features.
+            "SimpleLambdaExpression" => "Lambda",
+            "ParenthesizedLambdaExpression" => "Lambda",
```

Nothing more changes: neither the set of features, nor the distance, nor the rule
of the training pairs, nor the vote of the neighbours, nor the function of the kind of a method, nor the number of neighbours.
The edit acts on the human-readable signature of a method too, because the packing
of the signature (lines 122–134) uses the same shortener.

## The ground of the admission, in the order of the list of the owner

**1. The removal of a defect.** The branch that declares the common name `Lambda`
exists in the code and never works, although its working is
the declared design. The edit returns the behaviour declared. This is a removal of a defect and
not a new design decision.

**2. An improvement of an indicator, the distance between twins in meaning.**

| Pair | Meaning of the pair | Arm A | Arm B | Change |
|---|---|---:|---:|---|
| `x=>x+1` ↔ `(x)=>x+1` | full twins in meaning | 0.400 | **0.000** | the twins came together |
| `(x)=>x+1` ↔ `(x,y)=>x+y` | one argument against two | 0.250 | 0.250 | without changes |
| a lambda ↔ a method without a lambda | a control | 0.500 | 0.500 | without changes |

The indicator does not depend on the number of neighbours, on the volume of the memory and on the order of the files:
it is a property of the features and not of the panel.

**3. The accuracy is the third, with its own limit.** There is **no** measured growth of the accuracy
above the threshold of degeneration on this set. On the panels of the card both arms
give 4 of 4, because the features of the examination match the training ones byte for byte
(the names of the class and of the method do not enter the features). On the panel with the exclusion of the own
pair and on the product panel arm B gives 2 of 4: this is **an equality** to the best
constant answer (2 of 4) and not an improvement of the quality of the predictor; arm A there
gives 1 of 4, that is, **below** a constant answer. One case is acquired
(`(x)=>x+1`), the losses are zero. The reason of the right answer for `x=>x+1` also changed: in
arm A it is won by the least bad neighbour at 0.400, in arm B by its own
twin in meaning at 0.000.

## What remains invisible after the edit: the edit is a half one

This is not a full correction of the family of lambdas. Arm B removes **the false** difference:
the twins come together into zero. **The real** difference, one argument against two,
remains invisible after the edit too:

- the set of features is a set without repetitions (`HashSet<string>`, the declaration in
  line 14, the collection in lines 137–151), therefore two parameter nodes collapse
  into one, and the number of arguments is not visible even as a quantity;
- the nodes `Parameter` and `ParameterList` are thrown out by the rule of line 179, that is,
  they do not get into the features at all;
- it is measured: `(x,y)=>x+1` stands at a distance of 0.000 from a one-argument lambda
  both in arm A and in arm B.

The second half of the defect, the feature of the number of arguments, is **the second subcase
of the card** (P84.2), and the card directly forbids adding it at the same time as
this edit. It requires a compatible consumer: the present set of strings cannot
carry a typed number, this is a separate representation of the features.
Nobody must read this candidate as a full correction of the family of lambdas.

## The losses: zero on all six panels

| Panel | Setting | A | B | Constant answer | Acquired | Lost |
|---|---|---:|---:|---:|---|---|
| a check on the training material | one neighbour | 4 of 4 | 4 of 4 | 2 of 4 | — | none |
| the examination of the card | one neighbour | 4 of 4 | 4 of 4 | 2 of 4 | — | none |
| the exclusion of the own pair | one neighbour | 1 of 4 | 2 of 4 | 2 of 4 | `(x)=>x+1` | none |
| the exclusion of the own pair, the reverse order | one neighbour | 1 of 4 | 2 of 4 | 2 of 4 | `(x)=>x+1` | none |
| the product setting, 12 pairs | five neighbours | 1 of 4 | 2 of 4 | 2 of 4 | `(x)=>x+1` | none |
| the product setting, the reverse order | five neighbours | 1 of 4 | 2 of 4 | 2 of 4 | `(x)=>x+1` | none |

The guard check is not lost on any panel. The control "a method without a lambda":
the sets of the arms matched byte for byte (`NumericLiteral, Ret`). The edge with the modifier
of asynchrony: the set `Await, Call, Expression, NumericLiteral, Ret` matched
byte for byte in both arms, the answer is the same: the edge remains the former one.

## What is touched by the edit: the area affected

A reservation about the completeness of the check: my first traversal covered the C# sources and the folders
of the assets and did not cover the directory of the experiments. A full traversal of the whole tree added one more
place, the last item of this section.

- **Tests: zero.** Not one file of code or of tests mentions the feature strings
  `"SimpleLambda"` or `"ParenthesizedLambda"`.
- **Saved assets: zero.** There are no such strings either in `artifacts`, or in `training-artifacts`,
  or in `training-data`.
- **There is nothing to train again.** The memory of this predictor has no saving:
  the trained pairs live only in the process, it has no export and no import.
  Therefore not one saved snapshot has to be rebuilt or put aside into
  quarantine.
- **The records of an earlier experiment on this same predictor become
  historical: this is checked by a full traversal of the published tree.** Our
  shortened feature is recorded as an observed fact in **three** files of one and
  the same experiment "the area of the target category" (`METHOD-KNN-TARGET-SCOPE-01`),
  **six** matches in all:
  `experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/A/arm.json` — 3,
  `.../B/arm.json` 2, `.../report.md` 1 (in the table of the sets of features, the row
  `Block, Catch, Decl, NumericLiteral, Ret, SimpleLambda, Try`). All three
  are published on the server. After the transfer these sets of features describe
  **the former** behaviour of the product: there will be no more separate features of a simple and a bracketed
  lambda, there will be a common one. **It is forbidden to edit the records of that experiment**:
  frozen copies of experiments are not touched, and somebody else's measurement is not rewritten
  in hindsight. The executor of the transfer is obliged to note in his report that these
  sets of features became historical, and to leave the records themselves as they are; otherwise
  in a month they will be read as a description of the present code.
- **The planning documents that describe the present split describe the past
  after the transfer.** These are `docs/plans/replanning-possible-diffs/86-helper-30f20781-intake.md`
  ("E13 separates SimpleLambda and Parenthesized…"),
  `docs/plans/replanning-possible-diffs/2026-10-20-primary-evidence.md`
  ("changes Simple/ParenthesizedLambda tokens"),
  `docs/plans/replanning-possible-diffs/87-new-checks-38-39.md` and the card itself
  of experiment 84. Their owner is the documentation session; the executor of the transfer does not edit them but
  names them in his report as requiring the mark "historical".
- **What is NOT touched by the edit, although it matches in a search.** The names of the kinds of parse
  nodes (`SimpleLambdaExpression`, `ParenthesizedLambdaExpression`,
  `SimpleLambdaExpressionSyntax`, `SyntaxKind.ParenthesizedLambdaExpression`)
  are not renamed by the edit, therefore all the places where exactly they stand remain
  right: `12.SemanticCompiler/Prediction/StructuralKnn.cs`,
  `12.SemanticCompiler/Prediction/FileActionKnn.cs`,
  `22.AgentAlgorithms/Context/AstRelevanceRanker.cs`,
  `35.ExperimentsV2/Infrastructure/SyntacticRoleMapper.cs`,
  `Tests/DesignConversionModelAuthorityBoundaryTests.cs`, the copies of the extractors in
  past experiments and `experiments-v2/RP01-MICRO/P8201/results/attempt-0004/product-codec-collisions.json`
  (the full name of the kind of a node stands there and not our shortened feature).
- **The human-readable signature of a method will change**: the packing of the signature uses
  the same shortener, therefore `Lambda` will appear in the signature instead of `SimpleLambda` and
  `ParenthesizedLambda`. This is visible only to a human being and does not take part
  in the distance.

## The risk, in a separate line

**Risk 1. A two-argument lambda becomes surrounded even more densely by neighbours
of one-argument lambdas.** It is measured: in arm A `(x,y)=>x+y` had one neighbour
"loop" at 0.250 and a second at 0.600; in arm B both are at 0.250, and on the product
panel all six of its nearest neighbours are "loop". The answer on this set did not
change, but on a real corpus this raises the probability that
a two-argument lambda will be drawn to the label of one-argument ones. This is exactly that
half of the defect which the feature of the number of arguments closes; until it appears
the risk remains open.

**Risk 2. The division by brackets could have been an accidentally useful mediator.** In
a real corpus the style with brackets may correlate with a code base where
lambdas with many arguments are written more often. Then the false difference accidentally worked as
a hint about the complexity of the file, and the edit removes this accidental hint.
The measurement is made on four forms and could not check such a correlation.

## A warning to the future executor of the transfer

1. **The two new lines are obliged to stand inside the explicit part of the switch, above
   the general rules of the length and of the tail.** It is exactly the general rule of line 177 that creates
   the split; if the new lines turn out to be below it, the edit will have no effect.
2. **Not to delete them as "redundant".** From outside it seems that the general rule will reduce
   both names to one and the same thing anyway; it will not: it reduces them to two different
   features. This is exactly the defect.
3. **Not to add the feature of the number of arguments "along the way".** This is the second subcase
   of the card, it requires another representation of the features and a separate
   measurement.
4. **Not to extend the merging to `delegate{...}`** (the kind of node
   `AnonymousMethodExpression`): this kind was not measured in the experiment.
5. **Not to "align" this shortener with the neighbouring predictor of actions on
   a file** before a separate measurement: the same family is split differently there, and this is
   a separate work.

## The limit of the conclusion

The measurement proves: the rightness of the copy (zero mismatches), that the declared
branch of the common name never works, that the distance between the twins
in meaning falls from 0.400 to 0.000, that a two-argument lambda is collapsed with
a one-argument one in both arms, and that on six panels the edit did not lose
a single case. The measurement does **not** prove: a growth of the accuracy above the threshold
of a constant answer, the behaviour on a real corpus, the price of the edit in time and
memory (one short run is not a measurement of the price) and anything about
the feature of the number of arguments.
