# P85.1: one label of the next method destroys the responsibility "asynchrony", and this is a defect of the contract of the return and not of the order of the checks

The domain: a programming language (C#: the recognition of the structure, of the roles and of the responsibilities; the check profile D02).
The executor: Claude Opus 5, the default model of the session, without an override of the model and of the effort.
The checker: the check was not performed (no independent check by a separate executor was carried out).

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit of the training is the memory of pairs of the predictor of the kind of the next method (MethodKnnPredictor, the private field _pairs); the raw "before/after": pairs 0 → 2, the fingerprint of the state 3d3bc3d06f18… → 7a7f940c38f5…, the cold answer before the training is the constant label Mixed on all four requests (cold.json), after the training Guard, Guard, Loop, Loop (verdicts.json).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the metric "an exact match of the set of responsibilities" and for the metric "a loss of a critical responsibility". For the metric "responsibilities fulfilled of the ones required" the hypothesis is NOT confirmed, because its ceiling is reached by a constant answer without a model.

The sources: the card docs/plans/replanning-possible-diffs/experimets/cards/P85-composite-obligations.md (the fingerprint 863e35bb2967fe1608b2dcf49326a704988610ad3b971ad81988154a95f7ef78, 319 lines), the row of the queue Q085 of the single index; the raw outputs in this directory: panel-0-features.json, copy-faithfulness.json, cold.json, learning.json, neighbours.json, verdicts.json, degeneracy.json, panel-edges.json, panel-other-form.json, panel-production.json, budget.json, environment.json, status.json, source-pins.json, the logs build.log and run.log; the command is pwsh -NoProfile -File .../P8501/Run-Experiment.ps1, one start, the exit code 0, self-checks with a divergence 0.

The fingerprints of the sources are pinned before the build (source-pins.json, all four matched):
12.SemanticCompiler/Prediction/MethodKnn.cs = e42454308aa5…;
12.SemanticCompiler/SemanticCompilerFacade.cs = 54b8b6d8abe9…;
12.SemanticCompiler/SemanticCompilerOptions.cs = 4e79da4fc765…;
12.SemanticCompiler/Core/Core.cs = 7b77018cc66d….
The snapshot of the sources stated in the design of the card (6e58d068db4d…) does not equal the present fingerprints; the work was done against the present ones, and this divergence is named here explicitly.

## What was changed

One factor: **what the consumer gets, one label or the same label plus a set of responsibilities**.

The original mechanism. The predictor of the kind of the next method collects from the body of a method a set of short features (MethodExtractor.ExtractKindBag, MethodKnn.cs:137-151), ranks the training pairs by the Jaccard distance (JaccardDistance, the addresses 275-283) and gives out **one string**, the priority label of the set of the next method (Predict, the addresses 259-272; CanonicalType, the addresses 297-310).

The priority chain of the label: error handling → guard → loop → **awaiting** → empty → mixed. Awaiting is checked fourth, that is, it is not "lower in rank" but **unreachable** if the set already has error handling, or a guard, or a loop: the return happens earlier, at the addresses 300, 302 or 304.

The second lock is the contract of the return. The signature of Predict is declared as string (the address 259), and the public field of the record of the result of the compilation CompilationResult.PredictedNextMethodType is declared as string? (12.SemanticCompiler/Core/Core.cs:50). There is no other channel to the consumer. The only live producer is PredictNextMethodType in the facade (SemanticCompilerFacade.cs:368), the value is taken at the address 162 and put into the record at the address 175.

Arm A is the original code as it is: the consumer gets one label.
Arm B is an exact experimental copy only in the shell of the experiment: the same neighbour chosen, the same distance, the same label, and **in addition** a set of responsibilities derived from the same set of features of the same neighbour by four **independent** predicates, without early returns: error handling when Try or Catch is present; a guard when If and Ret are present at the same time; a loop when For or ForEach is present; asynchrony when Await is present.

The product code did not change. Arm B calls the distance and the label directly from the product (both methods are public). Exactly one private rule is copied, "pairs only from neighbouring methods of one file" (the addresses 198-205): without it one cannot find out whom the ranking chose, because the product prediction does not show the neighbour. The rightness of the copy is proved: the label of the seam matched the product prediction in **8 comparisons of 8** (4 requests × 2 settings of the number of neighbours), and with the flag switched off arm B answered exactly like arm A (copy-faithfulness.json, divergences 0).

## What it was checked on

The training (literally from the card, 2 files, one pair from each, 2 pairs in total):
the file "guard": class GA{void A(int x){if(x<0)return;} async System.Threading.Tasks.Task B(int x){if(x<0)return;await System.Threading.Tasks.Task.Delay(1);}};
the file "loop": class LP{void A(){for(int i=0;i<2;i++){}} void B(){for(int i=0;i<3;i++){}}}.

The exam (4 present bodies from the card): two guard ones, if(n<0)return; and if(n<1)return;; two loop ones, for(int j=0;j<4;j++){} and for(int j=1;j<5;j++){}.
The reference of the card: the guard ones require a guard and asynchrony at the same time; the loop ones only a loop. The old priority label is a separate axis (a guard and a loop respectively).

The initial state: a fresh predictor, 0 pairs, the cold answer is taken before the training. An optimiser, a random number generator and neural weights are not applicable; neural calls 0.

The actual sets of features matched the calculation from the live code down to the token (panel-0-features.json):
the training "guard", method A: If, LessThan, NumericLiteral, Ret;
the training "guard", method B: Await, Call, Expression, If, LessThan, NumericLiteral, Ret, SimpleMemberAccess;
the training "loop", both methods: Block, For, LessThan, NumericLiteral, PostIncrement;
the guard requests: If, LessThan, NumericLiteral, Ret; the loop requests: Block, For, LessThan, NumericLiteral, PostIncrement.

The distances (neighbours.json): each request is at **0.0000** from the pair of its own family and at **0.7143** (exactly 1 − 2/7) from the other one.

The budget: 1 training on 2 pairs, 4 predictions, 4 traces of neighbours, 2 reports of the consumer, 8 verdicts, 0 neural calls were planned; exactly as many were performed (budget.json). The declared additions are listed separately and gave 22 more predictions: the check of the rightness of the copy (8), the cold panel (4), the panel "exclude the form" (2), the live panel (8).

## What came out

The setting is stated for each number. "The card" = one neighbour, 2 training pairs. "The live threshold" = one neighbour, 4 pairs. "Live" = five neighbours, 4 pairs (this is how the predictor is created in the facade, the address 46).

| Indicator, unit and area | Setting | A before | A after | B before | B after | Change and meaning |
|---|---|---:|---:|---:|---:|---|
| Exact match of the set of responsibilities, requests of 4 | the card | 0 | 2 | 0 | **4** | +2 for B; this is exactly the gain declared |
| Loss of the critical responsibility "asynchrony", cases | the card | 2 | **2** | 2 | **0** | −2 for B; in A the loss is preserved after the training |
| Responsibilities fulfilled of the ones required | the card | 0 of 6 | 4 of 6 | 0 of 6 | 6 of 6 | the ceiling is reached by a constant answer, see below |
| Superfluous responsibilities, count | the card | 0 | 0 | 0 | **0** | the widening did not create false responsibilities |
| The old priority label is right, requests of 4 | the card | 0 | **4** | 0 | **4** | the old contract did not suffer |
| Exact match of the set, requests of 4 | the live threshold | 0 | 2 | 0 | **4** | the gain is preserved when the admission threshold is passed |
| The old label is right, requests of 4 | the live threshold | 0 | 4 | 0 | 4 | without changes |
| Exact match of the set, requests of 4 | live | 0 | **0** | 0 | **4** | see the second finding below |
| The old label is right, requests of 4 | live | 0 | **0** | 0 | **0** | a collapse in both arms, the reason is not in the factor of the experiment |
| Superfluous responsibilities, count | live | 0 | **4** | 0 | 0 | A has one superfluous one for each request |

The threshold of degeneration is computed by enumeration and not assumed (degeneracy.json): all 16 constant sets of responsibilities and all 6 constant labels are enumerated.

| Metric | Best constant answer without a model | Arm A, the card | Arm B, the card | Who exceeds the threshold |
|---|---:|---:|---:|---|
| Responsibilities fulfilled of the ones required | **6 of 6** (the answer-union) | 4 of 6 | 6 of 6 | **neither arm** |
| Exact match of the set | **2 of 4** | 2 of 4 | **4 of 4** | **only B** |
| The old label is right | **2 of 4** | 4 of 4 | 4 of 4 | both arms |
| Superfluous responsibilities of the constant union | 2 | 0 | 0 | — |

The cost of the training transition: the training is one and common for both arms, arm A and arm B have no separate cost: the factor changes only the contract of the return and not the training. The indicators of the environment are in environment.json; the build 17 s, 0 warnings, 0 errors. The time and the memory were not divided into separate rows: the run is short, and without a control of repetitions any difference would be noise; this is stated as not measured and not as zero. The layers of the model: not applicable (there is no neural model); the levels Unit/Flow: not applicable, the mechanism lives inside the predictor of project 12 and was not raised into the hierarchy of trainable units in this experiment.

The actual answers and the reference for each request (the setting of the card):

| Request | Arm | Label | Obtained as a set | Required | Fulfilled | Exact match | Loss of a critical one |
|---|---|---|---|---|---:|---|---|
| guard 1 | A | Guard | Guard | Async, Guard | 1 of 2 | no | yes |
| guard 1 | B | Guard | Async, Guard | Async, Guard | 2 of 2 | yes | no |
| guard 2 | A | Guard | Guard | Async, Guard | 1 of 2 | no | yes |
| guard 2 | B | Guard | Async, Guard | Async, Guard | 2 of 2 | yes | no |
| loop 1 | A | Loop | Loop | Loop | 1 of 1 | yes | no |
| loop 1 | B | Loop | Loop | Loop | 1 of 1 | yes | no |
| loop 2 | A | Loop | Loop | Loop | 1 of 1 | yes | no |
| loop 2 | B | Loop | Loop | Loop | 1 of 1 | yes | no |

The edges named by the card (panel-edges.json):

| Edge | Label | Responsibilities in the set | Hidden by one label |
|---|---|---|---:|
| a loop + awaiting + a guard | Guard | Async, Guard, Loop | **2** (Async, Loop) |
| the same plus error handling | ErrorHandling | Async, ErrorHandling, Guard, Loop | **3** (Async, Guard, Loop) |
| only unknown features (var y = x;) | Mixed | there are no responsibilities | 0 |

An unknown feature is really thrown out when the set is collected: "finally" has no short token, and the set of try{}catch{}finally{} came out as Block, Catch, Try.

The panel "exclude the form", a declared addition (panel-other-form.json). The training is the same, the exam is on forms of notation that were not in the training:

| Request of another form | Set of features | Distance to the winner | A | B | Required |
|---|---|---:|---|---|---|
| if(s == null)return; | Equals, If, NullCheck, Ret | **0,6667** | Guard | Async, Guard | Async, Guard |
| foreach(var x in a){} | Block, ForEach | **0,8333** | Loop | Loop | Loop |

The outcome of the panel: A: 2 of 3 fulfilled, 1 of 2 exact matches, 1 loss of a critical one; B: **3 of 3, 2 of 2 exact matches, 0 losses of a critical one**.

## The gains and the deteriorations

**The gain (the setting of the card, and the same one at the live admission threshold with one neighbour):** the exact match of the set of responsibilities **2 of 4 → 4 of 4** with **zero superfluous responsibilities** and the loss of the critical responsibility **2 → 0**. At the same time the old priority label remains right **4 of 4 in both arms**, that is, the old contract lost nothing. These are the only numbers that exceed the threshold of a constant answer.

**The gain outside a memory of an exact match:** on the panel "exclude the form" the requests are at a distance of 0.6667 and 0.8333, that is, their sets of features are not equal to the training input, and the gain is preserved (exact matches 1 of 2 → 2 of 2, the loss of a critical one 1 → 0).

**The deteriorations found next to it:**
1. The metric "responsibilities fulfilled of the ones required" is degenerate: its ceiling of 6 of 6 is reached by a constant answer-union without any model. Therefore 66.7 % → 100 % is not put into the heading and is not called a success.
2. At the live setting (five neighbours) the old label collapses from 4 of 4 to **0 of 4 in both arms**, and 4 superfluous responsibilities appear in arm A. This is **not** a consequence of the factor of the experiment, see the second finding.
3. At the live setting the label of the vote ceases to agree with the set of the nearest neighbour in all 4 cases: the two channels carry different information.
4. The training volume of the card (2 pairs) is **below the live admission threshold** (4 pairs, the facade, the address 370): with such a training volume the live route does not answer at all. Therefore the numbers of the setting of the card must not be called live ones, and each row here is signed with its setting.

**The second finding, separate from the factor of the experiment.** With five neighbours and four training pairs the vote is even, one vote for each label, and the winner is decided **alphabetically** (Predict, the address 269, an ordinal comparison of the keys). The actual answer of the product to all four requests is ErrorHandling, because "E" goes first. The old accuracy falls from 4 of 4 to 0 of 4 in both arms. This is an independent defect of the resolution of an even vote, and it is recorded in a separate row of the work map and not inside the record about this experiment.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** That the priority chain CanonicalType destroys the responsibility "asynchrony" on a set where the feature of awaiting is present (it is proved by a direct display: Await is in the set, the label is Guard); that keeping the set restores this responsibility without a single superfluous one and without a loss of the old label; that the number of the hidden responsibilities always equals "how many responsibilities minus one" (2 with three, 3 with four), and so a rearrangement of the checks changes only which responsibility survives.

**What the measurement did NOT do.** It did not measure the latency and the superfluous bytes of the label as separate controlled rows: the run is short, the differences would be noise. It did not check a real external consumer: the card itself declares that there is no live consumer with such a contract, and the experiment measured a new typed report in the shell of the experiment. It did not prove a generalisation wider than the two requests of the panel "exclude the form". It did not raise the mechanism into the hierarchy of trainable units. It did not check the setting with five neighbours on a large or an unbalanced training set: the even vote found is shown only on four pairs, one pair per label.

**The exact original method and the proposed transfer** are in the separate file transfer-candidate.md next to this report: it names the only live producer, the public record of the result, the listed area affected, five grounds for keeping the old string field next to the new one and a check of the rightness of the design, "if the edit requires at least one existing test to be edited, the design is wrong". The main code is not changed automatically; the decision about a transfer is taken by Luba. No new launches were made for the sake of writing the report.
