# P84-PRIMARY-01: lambdas that are twins in meaning ceased to be different features

The domain: a programming language (the recognition of the structure and of the roles of code in C#),
the check profile D02. The executor: Claude Opus 5, the default mode of the session,
without an override. The checker: the coordinating session; it read the raw files
of the results after each report and rechecked the key assertions
by its own search over the tree (the absence of a kind of node with the name
`LambdaExpression`, the absence of mentions of the feature strings in the tests and the assets,
the absence of a saving in the memory of the predictor). This is a separate checker, not
a self-check; a full independent code review by the checklist was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the trainable memory
of the predictor of the kind of the next method (`MethodKnnPredictor`, the pairs "method →
next method"); raw before/after: records 0 → 4 in each arm, the fingerprints
of the training material `d526368c688e0d3e…` (A) and `0d17fd791356582b…` (B), the cold
answer before the training is `Mixed` in all four cases (`learning.json`, `cold.json`).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: the indicator "the distance between
twins in meaning" plus the removal of a branch that never works; there is no growth
of the accuracy above the threshold of degeneration on this set.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P84-lambda-family.md`
(the fingerprint `1691680240deabbb96a85a1853b25f952cdd68727c32f77605cf74bf2c260f04`);
the raw files next to this report (`panel-0-features.json`, `distances.json`,
`learning.json`, `cold.json`, `exam-identity.json`, `panels.json`,
`panel-arity-probe.json`, `panel-async-edge.json`, `gain-loss.json`,
`metrics.json`, `budget.json`, `environment.json`, `status.json`, the journals
of the build and of the run); the command of the start
`pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8401/Run-Experiment.ps1"`.
The completed updates of the memory are separated from the failure of the first build: the first build
fell before the access to the model, its journal and the bytes of the remaining claim are saved in
`build-failure-0001.log`, there were no updates of the memory in it.

## The main conclusion

**The present division of lambdas in the product is arranged contrary to the meaning: a real
difference is merged into zero, a false one is drawn apart.**

- `(x,y)=>x+1` (two arguments) and `(x)=>x+1` (one argument) stand at a distance of
  **0.000** in the product arm: the real difference in meaning is not visible to the mechanism
  at all.
- `x=>x+1` and `(x)=>x+1` are one and the same function written in two ways,
  and they stand at a distance of **0.400** in the same product arm.

The reason is not in the design but in the fact that the design is not executed. The shortener of the names
of nodes contains an explicit branch of the common name `Lambda`
(`12.SemanticCompiler/Prediction/MethodKnn.cs`, line 174), and this branch
**never works**: the real names of the parse nodes are
`SimpleLambdaExpression` and `ParenthesizedLambdaExpression`, and the branch is written for
the name `LambdaExpression`, which is not in the set of the kinds of nodes. Both names fall into
the general rule of line 177, which cuts off the tail `Expression`, and give two different
features. It is checked by a fact and not by a reasoning: the feature `Lambda` does not occur in the product
arm even once, the actual features of a lambda are exactly `SimpleLambda`
and `ParenthesizedLambda`.

## What was changed

One factor. The source file and method: `12.SemanticCompiler/Prediction/MethodKnn.cs`,
the closed shortener of the names of nodes `AbbreviateKind` (lines 154–180). A lesson
writes the skill into the trainable memory of the predictor `MethodKnnPredictor` (the pairs
"method → next method", lines 195–206), it is read by the same predictor at
the answer (lines 259–272) through the Jaccard distance over the sets of features (lines
275–283).

- **A** is the product code as it is: two different features `SimpleLambda` and
  `ParenthesizedLambda`.
- **B** is an edit only of the experimental copy: both real kinds of a lambda give
  one feature `Lambda`. The copy of the closed halves lies in
  `src/E13LambdaFamilySeam.cs`, the edit is hidden behind a switch. The rightness of the copy
  is proved by a number: with the edit switched off there are **0 mismatches** with the product
  extraction on all eight methods (0 was required), both by the set of features and
  by the packed signature. The training, the distance and the answer in both arms are performed by
  one and the same product predictor, therefore the equality of everything except one
  factor is ensured by construction.

The feature of the number of arguments of a lambda was not added in either arm: this is the second
subcase of the card, and the card directly forbids changing two features at the same time.

## What it was checked on

The four sample files of the card, literally; each gives one training pair "method →
next method". The right answers are counted by **the product function of the kind
of a method** over the set of the next method and not taken from the card on trust, and matched
all four: a loop, a loop, a guard check, a guard check.

The initial state: a fresh empty memory in each arm (records 0, the cold
answer is a constant `Mixed`).

The panels of the budget of the card (one neighbour, as in the card): a check on the training material and
the examination of the card (the same four methods with a new class and the name `Query`).

The additional panels declared, separately from the budget: an exclusion of the own pair;
the same with the reverse order of the files; the product setting, five neighbours, as in
the product (`12.SemanticCompiler/SemanticCompilerFacade.cs`, line 46), on a volume of
12 pairs with an exclusion of all copies of the form of the request; the same with the reverse order;
the deciding probe `(x,y)=>x+1`; the edge with the modifier of asynchrony.

The budget: by the card 20 predictions are allowed, exactly **20** are performed, 8 training
pairs (4 per arm). By the declared additions **38** predictions are performed:
the exclusion of the own pair in the direct and the reverse order 16, the product setting
in the direct and the reverse order 16, the deciding probe 2, the edge of asynchrony 2, the cold
answer of each arm before the training 2. There were no superfluous operations beyond this list.

An honest reservation about the examination of the card: the features of the examination requests
**matched the training ones byte for byte in all four cases**: the names of the class and of the method
do not enter the features at all. So the examination of the card checks the independence of
the names and not a generalisation, and by construction it cannot distinguish the arms
(`exam-identity.json`).

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Distance between the twins in meaning `x=>x+1` and `(x)=>x+1`, share 0…1 | 0.400 | 0.400 | 0.000 | 0.000 | **−0.400**: the twins came together into zero. The quantity does not depend on the training, it is a property of the features |
| Distance from `(x,y)=>x+1` to a one-argument lambda, share 0…1 | 0.000 | 0.000 | 0.000 | 0.000 | without changes: the collapse of two arguments with one is already in the product |
| Records in the trainable memory, pieces | 0 | 4 | 0 | 4 | the training took place in both arms, the volume is the same |
| Right on the panel "a check on the training material", of 4 | 0 | 4 | 0 | 4 | equal; both fours are a memory of an exact copy of the request |
| Right on the examination of the card, of 4 | 0 | 4 | 0 | 4 | equal; the features of the examination match the training ones |
| Right with the exclusion of the own pair, of 4 | 0 | 1 | 0 | 2 | +1 case; the threshold of a constant answer is 2 of 4 |
| Right at the product setting (5 neighbours, 12 pairs), of 4 | 0 | 1 | 0 | 2 | +1 case; the threshold of a constant answer is 2 of 4 |
| Cases lost on the six panels, pieces | — | 0 | — | 0 | there are no losses anywhere |
| The feature of the common name `Lambda` is given out | no | no | yes | yes | the dead branch came to life |

The threshold of degeneration next to each panel of the accuracy: the best constant answer is
**2 of 4** (there are two targets for each kind), the cold answer before the training **0 of 4**.

Each actual answer of the deciding panel (the exclusion of the own pair, one neighbour):

| Request | Right | Arm A | Arm B | What it is decided by in arm B |
|---|---|---|---|---|
| `x=>x+1` | loop | loop ✔ | loop ✔ | the twin `(x)=>x+1` at 0.000 (in arm A it is the same one but at 0.400) |
| `(x)=>x+1` | loop | guard ✘ | loop ✔ | the twin `x=>x+1` at 0.000 (in arm A the nearest was `(x,y)=>x+y` at 0.250) |
| `(x,y)=>x+y` | guard | loop ✘ | loop ✘ | wrong in both arms |
| a method without a lambda | guard | loop ✘ | loop ✘ | wrong in both arms |

The cost of the real transition of the training: A = 4 records of the memory, B = 4 records of the memory,
B−A = **0**. The time, the processor, the bytes allocated, the held memory and the peak
of the process as a price of the factor are **not measured**: there is one run and it is a short one, the arms in it
go one after another in one process, therefore any difference here would be
noise passed off as a measurement. The layers of the model total/trainable are **not applicable**:
this is not a neural model, the trainable state is a table of pairs. The levels Unit/Flow and
the executed depth **did not change**: the mechanism is called by the facade directly and is not
wrapped into any unit of the hierarchy.

## The gains and the deteriorations

**Gain 1 is the indicator of the distance.** The twins in meaning came together from 0.400 to
0.000. It does not depend on the number of neighbours, the volume of the memory and the order of the files.

**Gain 2 is the removal of a defect.** The branch that declares the common name ceased
to be dead.

**Gain 3 is the accuracy, with its own limit.** One case acquired
(`(x)=>x+1`) with zero losses on all six panels, and the same with the reverse order
of the files. But: **there is no measured growth of the accuracy above the threshold of degeneration on this
set.** Arm B with 2 of 4 only **equals** the best constant answer,
arm A with 1 of 4 is **below** it. The reason of the right answer for `x=>x+1` also changed:
in arm A it is won by the least bad neighbour at 0.400, in arm B by its own
twin in meaning at 0.000.

**No deteriorations are found.** 0 cases are lost on the six panels; the guard
check is not lost on any of them. The control "a method without a lambda": the sets of the arms
matched byte for byte (`NumericLiteral, Ret`). The edge with the modifier of asynchrony:
the set `Await, Call, Expression, NumericLiteral, Ret` matched byte for byte in both
arms, the answer is the same: the edge remains the former one.

**What remains invisible after the edit: the edit is a half one.** The real difference,
one argument against two, remains invisible in arm B too: the set of features is
a set without repetitions (line 14, the collection in lines 137–151), therefore two
parameter nodes collapse into one; the nodes `Parameter` and `ParameterList`
are thrown out by the rule of line 179. It is measured: `(x,y)=>x+1` stands at 0.000 from
a one-argument lambda in both arms. The second half of the defect, the feature of the number
of arguments, is the second subcase of the card; it requires another representation
of the features and a separate measurement.

## The limit of the conclusion and the candidate of a change

**What the measurement proves:** the rightness of the copy (0 mismatches); that the declared
branch of the common name never works; that the distance between the twins
in meaning falls from 0.400 to 0.000; that a two-argument lambda is collapsed with
a one-argument one in both arms; that on six panels the edit did not lose a single
case; that the result does not depend on the order of the files.

**What the measurement does not prove:** a growth of the accuracy above the threshold of a constant
answer; the behaviour on a real corpus; the price of the edit in time and memory;
anything about the feature of the number of arguments; the work in another language or another
parser. The two cases that are always wrong (`(x,y)=>x+y` and a method without a lambda)
are referred to the limit of the composition of the set and not to the factor: the right answer lives in
the next method, and the two requests with the answer "guard check" diverge by
0.750, the greatest distance in the set, there is nothing to predict this label with. Noise,
the order of the start and the one-time costs of the first call are not declared a reason of anything:
there was no separate control for them.

**The candidate of a transfer** is in a separate file next to this one: `transfer-candidate.md`. The exact
source method, the proposed edit of two lines, the ground of the admission in the order
of the list of the owner (the removal of a defect → the indicator of the distance → the accuracy with its own
limit), a section about the edit being a half one, two risks, five warnings
to the executor of the transfer and the area affected: the edit touches neither tests nor saved assets,
the memory of the predictor has no saving at all, what changes is
the values of the features and the human-readable signature of a method. A separate item records there a place that my first traversal missed and
the full traversal of the published tree found: our shortened feature is recorded as
an observed fact in **three** files of one and the same earlier experiment on this
same predictor, "the area of the target category"
(`experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/A/arm.json` — 3
matches, `.../B/arm.json` 2, `.../report.md` 1; six in all). After
the transfer these sets of features describe the former behaviour of the product; it is forbidden to
edit them, the executor of the transfer is obliged to note this in his report. In the same place
the planning documents are named that describe the present split and after
the transfer will describe the past, and what is not touched by the edit, although it matches
in a search, is listed separately: the edit does not rename the names of the kinds of parse
nodes.
The main code does not change automatically: the decision is with Luba.
