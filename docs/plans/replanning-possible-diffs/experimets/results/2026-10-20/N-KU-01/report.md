# Do not advise a second loop where a do-while loop already exists: the outcome of the experiment (N-KU-01)

20 October 2026. **Status: a transfer candidate; the main code is not changed by this experiment; the decision about the transfer is separate.** The candidate is written in the list of [required changes](../../../../required-changes.md#n-ku-01), the section "N-KU-01 — a candidate change of the learning label do-while".

The executor is Claude Opus 5.5 in Kiro, by Luba's instruction "You are to launch it". An independent check by the assigned model gpt-6-astra (mode ultra) was not performed: this model is not available in the executor's environment. The section "The executor's own check" is not an independent check.

## In short

The learning topic is programming in C#. The memory of advice on a C# file is trained: it keeps the lessons "file features → advice" and answers a new file by a vote of the three nearest lessons. The advice for each lesson is chosen by the teacher, the labelling function. The teacher did not notice the do-while loop and wrote for such lessons the false advice "add a loop". In variant B the teacher recognizes do-while; everything else is the same.

An example. The method "sum of squares" (task KQ1) already walks the array with a do-while loop. After the same four lessons the memory of variant A advises "add a loop", although a second loop is not needed. The memory of variant B advises "add a method".

| What was measured | A, the current code | B, the teacher sees do-while | Change |
|---|---|---|---|
| False advice "add a loop" on 3 tasks where a loop already exists | 3 of 3 | 0 of 3 | improvement: −3 |
| Needed advice "add a loop" on the task without a loop | 1 of 1 | 0 of 1 | worsening: −1 |
| Right answers after training | 1 of 4 (25 %) | 3 of 4 (75 %) | +50 percentage points |
| Right answers before training | 0 of 4 | 0 of 4 | no change: the memory is empty, there is no advice |
| Time, CPU, memory | the section "The price of the main comparison" | the same | the effect of the edit is not established: the measurements are single; the influence of the process start and of JIT compilation (translating code into machine code at the first call) is not separated |

By Luba's rule this is a success on the axis "false advices add a loop": a useful improvement was measured. The worsening on the needed advice is shown next to it.

The limit of the conclusion. The result is set by the majority of labels in a vote of three neighbours (k=3): in A three lessons of four are labelled "add a loop", in B one. Therefore A answers "add a loop" to any task, and B "add a method". The experiment shows that the fixed teacher label reaches the answer of the memory through real training. It does not prove the ability to distinguish the structure of new programs. The actual answers matched the expectation written before the launch.

## The experiment passport

| Field | Value |
|---|---|
| Learning topic (domain) | Programming in C# |
| Task and check profile | Advice of the next edit for a C# file; the profile is a method with an array that is already walked with a do-while loop |
| Recipient of the training | The table of the advice memory `FileActionKnnPredictor` from `12.SemanticCompiler/Prediction/FileActionKnn.cs` (the mechanism of the experiment about advice on a file, E14) |
| Mechanism | A search of the three nearest lessons (kNN, k=3) by the cosine distance between file features and a vote of their labels |
| Teacher | The labelling function `ActionLabelGenerator.Label` of the same file |
| One change | In variant B the check "a loop already exists" takes do-while into account (`SyntaxKind.DoStatement`) |
| What is the same | File features, k=3, voting, the readiness check, the empty initial table, 4 lessons in one order, 4 tasks, the right answers |
| Kind of check | A controlled input into the real component, its exact copy. Training and answers are real calls of the copy; the lessons and tasks are written by hand (the material is a simulation, not project files) |
| Budget of the main comparison | 2 trainings, one per variant; 8 lesson rows; 16 queries: 8 before training, 8 after |
| Additional calls | Warmup, the control of equality to the product, the recomputation of distances and the repetition in reversed order; listed separately and not part of the comparison |
| Experiment code | Copies: `35.ExperimentsV2/Experiments/Rp01Micro/NKu01/VariantA/` and `VariantB/`; the common input `NKu01FileActionEntry.cs` in the same place; the launcher `experiments-v2/RP01-MICRO/N-KU-01/runner/` |
| Product code | Not changed: `FileActionKnn.cs` before and after the experiment is one and the same Git object (`ef7a88a3`) |
| Executor | Claude Opus 5.5 in Kiro |
| Skills | At the start of the session on 20.10 the skills of the architect, planning, plan review, code review and human language from `docs/skills` and the human communication dictionary were read. For this edition the sections of the human language skill about the readability of reports and the whole dictionary were read anew |
| Independent check | Assigned to gpt-6-astra (ultra); not performed; the model is not available in the executor's environment |

## Luba's assignment, verbatim (in English translation)

- "You are to launch it"
- "For an experiment, until it is proven that it is successful, it is not logical to launch the whole chain, including fixing the tests, and it is not logical to change the code directly — much more logical is to take this same code out into an experiment, we have experiment projects for this, to perform the experiment, record the results and let me decide which to put into the code by the full chain of fixes and which not"
- "You cannot delete old experiments, only add new ones!"
- «Experiments exceptions for instance are not allowed for prod or submitting - I see no reason to apply the same very strict forbids for experiments»
- "At the moment we only document the results of experiments. Your report must be well documented and added as a candidate for fixes. Since it is successful — as there are concrete improvements"

## What exactly we change in the training mechanism

The chain of training and answering:

1. A lesson is a C# file.
2. The teacher chooses one advice for the lesson (`ActionLabelGenerator.Label`). **This is the only change.**
3. Features are built from the same file: the shares of 30 kinds of nodes of the syntax tree (`ActionLabelGenerator.FeatureVector`).
4. Training (`FileActionKnnPredictor.Train`) replaces the memory table with rows "features + advice".
5. Features are built for a new file. The memory finds the three nearest lessons and chooses the advice by a majority of votes (`FileActionKnnPredictor.Predict`); at a tie the advice with the smaller number wins.
6. While the table has fewer than four rows, there is no advice. This is how the readiness check in `SemanticCompilerFacade.PredictFileAction` works.

How the teacher chooses the advice. The questions are asked in order; the first answer "yes" decides:

```mermaid
flowchart TD
    F["Lesson: a C# file"] --> Q1{"Is there a method with a call through a dot but without an if check for null?"}
    Q1 -- yes --> S1["Advice 'add a null check'"]
    Q1 -- no --> Q2{"Is there a method with a collection parameter that has no loop?"}
    Q2 -- yes --> S2["Advice 'add a loop'"]
    Q2 -- no --> Q3{"Is there a method with more than six kinds of statements?"}
    Q3 -- yes --> S3["Advice 'extract part of the code'"]
    Q3 -- no --> S4["Advice 'add a method'"]
```

A collection is an array parameter, `List<…>` or `IEnumerable…`. As a loop in the second question variant A counts `for`, `foreach` and `while`, variant B also do-while. Therefore the lesson "sum" (K1) with a do-while loop goes in A into the branch "add a loop", and in B it reaches the last branch "add a method".

The fault in the product (`12.SemanticCompiler/Prediction/FileActionKnn.cs`, lines 50–53):

```csharp
var hasLoop = method.Body.DescendantNodes().Any(node =>
    node.Kind() == SyntaxKind.ForEachStatement ||
    node.Kind() == SyntaxKind.ForStatement ||
    node.Kind() == SyntaxKind.WhileStatement);
```

The fix checked in variant B and proposed in `product-change-proposal.diff`:

```csharp
    node.Kind() == SyntaxKind.WhileStatement || // a while loop already walks the collection
    node.Kind() == SyntaxKind.DoStatement); // a do-while loop is also an existing loop, so the file must not be labelled ADD_LOOP
```

The comments in the edit are written in English, as is the custom in the product code. Their meaning: "the while loop already walks the collection"; "do-while is also an existing loop, therefore the file must not get the advice 'add a loop'".

The names of the advices in the raw files: "add a null check" is `ADD_NULL_CHECK`, "add a loop" `ADD_LOOP`, "extract part of the code" `REFACTOR_EXTRACT`, "add a method" `ADD_METHOD`. "No advice" is written as `null`.

## How it was checked

- Both variants are copies of one product file in the experiment project. A differs from the product only by the namespace line, B also by the loop check line.
- The common input carries over without a change of logic the preparation of lessons and the readiness check from `SemanticCompilerFacade`: `TrainFileActionKnn`, lines 194–203, and `PredictFileAction`, lines 327–335. The difference between the variants is only the connected copy.
- Each variant works in its own fresh process: an empty table, k=3, the same 4 lessons in one order, the same 4 tasks before training and after.
- The right answers were set before the launch by the meaning of the code, and not by the labelling function. They are not passed into training or into the answer. Tasks with a ready loop count if there is an advice and it is not "add a loop"; the task without a loop only at the advice "add a loop". "No advice" is always wrong. "Add a method" is not declared a useful edit of the program here: it is counted only as "not a second loop".
- The right answers assume the same condition as the rubric of the experiment card: the array exists and `0 < n ≤ длины массива` (the array length). Under it do-while walks the array correctly.

Lessons (each method is wrapped in `class C { … }`; the labels are the ones actually received by the memory):

| Lesson | What the method does | Method code | Loop | Label in A | Label in B |
|---|---|---|---|---|---|
| K1 | sum of the elements | `static int Sum(int[] xs,int n){int i=0,s=0;do{s+=xs[i];i++;}while(i<n);return s;}` | do-while | "add a loop" — false | "add a method" |
| K2 | number of positive ones | `static int CountPositive(int[] xs,int n){int i=0,c=0;do{if(xs[i]>0)c++;i++;}while(i<n);return c;}` | do-while | "add a loop" — false | "add a method" |
| K3 | product | `static int Product(int[] xs,int n){int p=1;for(int i=0;i<n;i++)p*=xs[i];return p;}` | for | "add a method" | "add a method" |
| K4 | number of zeros | `static int CountZero(int[] xs,int n){return 0;}` | none, and one is needed | "add a loop" | "add a loop" |

Tasks:

| Task | What the method does | Method code | Loop | Right answer |
|---|---|---|---|---|
| KQ1 | sum of squares | `static int SumSquares(int[] xs,int n){int i=0,s=0;do{s+=xs[i]*xs[i];i++;}while(i<n);return s;}` | do-while | any advice except "add a loop" |
| KQ2 | is there a negative element | `static bool AnyNegative(int[] xs,int n){int i=0;do{if(xs[i]<0)return true;i++;}while(i<n);return false;}` | do-while | any advice except "add a loop" |
| KQ3 | number of odd ones | `static int CountOdd(int[] xs,int n){int i=0,c=0;while(i<n){if(xs[i]%2!=0)c++;i++;}return c;}` | while | any advice except "add a loop" |
| KQ4 | sum of even ones | `static int SumEven(int[] xs,int n){int s=0;return s;}` | none, and one is needed | "add a loop" |

## Result: all 16 answers

| Task | Right answer | A before training | A after | B before training | B after |
|---|---|---|---|---|---|
| KQ1, sum of squares | not "add a loop" | no advice — wrong | "add a loop" — wrong | no advice — wrong | "add a method" — right |
| KQ2, is there a negative one | not "add a loop" | no advice — wrong | "add a loop" — wrong | no advice — wrong | "add a method" — right |
| KQ3, number of odd ones | not "add a loop" | no advice — wrong | "add a loop" — wrong | no advice — wrong | "add a method" — right |
| KQ4, sum of even ones | "add a loop" | no advice — wrong | "add a loop" — right | no advice — wrong | "add a method" — wrong |
| Right | | 0 of 4 | 1 of 4 | 0 of 4 | 3 of 4 |

What is seen by the tasks:

- "Sum of squares" and "is there a negative element" (KQ1, KQ2), both with do-while: the false advice disappeared, because the labels of the lessons with do-while were fixed.
- "Number of odd ones" (KQ3) with a while loop: the labelling sees its own while in A too. The false advice in A came from the neighbours — the lessons with do-while and the false label.
- "Sum of even ones" (KQ4) without a loop: in A the right answer was obtained thanks to two false labels. In B the nearest lesson is "sum" (K1) with do-while and the label "add a method".

## Why the answers are exactly these: the features do not see do-while

Among the 30 kinds of nodes from which the features are built there is no do-while (`DoStatement`). A lesson with for has the coordinate "for", a task with while the coordinate "while", and a file with do-while has no loop coordinate. For the memory such a file is similar to a file without a loop.

Non-zero features (the share of tree nodes; a dash is zero; "argument" includes the index in `xs[i]`):

| Example | if | for | while | return | local variable | method | class | parameter | argument | `!=` |
|---|---|---|---|---|---|---|---|---|---|---|
| Lesson "sum" (K1), do-while | — | — | — | 0.026 | 0.026 | 0.026 | 0.026 | 0.051 | 0.026 | — |
| Lesson "number of positive ones" (K2), do-while | 0.024 | — | — | 0.024 | 0.024 | 0.024 | 0.024 | 0.048 | 0.024 | — |
| Lesson "product" (K3), for | — | 0.026 | — | 0.026 | 0.026 | 0.026 | 0.026 | 0.051 | 0.026 | — |
| Lesson "number of zeros" (K4), without a loop | — | — | — | 0.071 | — | 0.071 | 0.071 | 0.143 | — | — |
| Task "sum of squares" (KQ1), do-while | — | — | — | 0.022 | 0.022 | 0.022 | 0.022 | 0.044 | 0.044 | — |
| Task "is there a negative one" (KQ2), do-while | 0.026 | — | — | 0.053 | 0.026 | 0.026 | 0.026 | 0.053 | 0.026 | — |
| Task "number of odd ones" (KQ3), while | 0.023 | — | 0.023 | 0.023 | 0.023 | 0.023 | 0.023 | 0.045 | 0.023 | 0.023 |
| Task "sum of even ones" (KQ4), without a loop | — | — | — | 0.050 | 0.050 | 0.050 | 0.050 | 0.100 | — | — |

The three nearest lessons for each task (cosine distance, smaller is nearer):

| Task | 1st | 2nd | 3rd | Not included | Vote A | Vote B |
|---|---|---|---|---|---|---|
| KQ1, sum of squares | sum (K1), 0.038 | product (K3), 0.087 | number of positive ones (K2), 0.087 | number of zeros (K4), 0.236 | loop, method, loop → "add a loop" | all three "method" → "add a method" |
| KQ2, is there a negative one | number of positive ones (K2), 0.035 | sum (K1), 0.075 | product (K3), 0.123 | number of zeros (K4), 0.161 | loop, loop, method → "add a loop" | all three "method" → "add a method" |
| KQ3, number of odd ones | number of positive ones (K2), 0.087 | sum (K1), 0.134 | product (K3), 0.178 | number of zeros (K4), 0.236 | loop, loop, method → "add a loop" | all three "method" → "add a method" |
| KQ4, sum of even ones | sum (K1), 0.057 | number of zeros (K4), 0.065 | number of positive ones (K2), 0.106 | product (K3), 0.106 | loop, loop, loop → "add a loop" | method, loop, method → "add a method" |

The launcher recomputed the distances by the same formula after all measured answers. This is an explanation, and not the source of the answers: the answers were given by `Predict` of the copy, and the recomputation matched all 8 answers. In "sum of squares" (KQ1) the second and third places are almost equal (a difference of about 0.00000004), in "sum of even ones" (KQ4) the third and fourth (about 0.00000002). The vote does not change because of this: if in "sum of even ones" "product" (K3) enters instead of the lesson "number of positive ones" (K2), A still has two "loops" of three, and in B both these lessons are labelled "method".

## Four mandatory groups of observations

| Group | A, the current code | B, the teacher sees do-while | How to read |
|---|---|---|---|
| Training speed | Neural updates 0. Labelling, features of 4 lessons and one training: 195.8 ms | 123.8 ms | A single measurement; the influence of the start and of JIT is not separated. The effect of the edit on time is not established |
| Accuracy | After training 1 of 4 | 3 of 4 | +50 percentage points. Separately: false "add a loop" 3 of 3 → 0 of 3; needed "add a loop" 1 of 1 → 0 of 1 |
| Memory | The table is 4 rows, about 496 bytes of useful data. The peak working set of the process is 45.8 million bytes | A table of the same size; the process peak is 45.4 million bytes | The size of the learned state is identical. The peak belongs to the whole process, not to training. VRAM is not applicable: the video card is not used. The state is not saved to disk |
| Layers and levels | There are no neural layers. One trainable component; the table 0 → 4 rows | The same | Without changes. Unit and Flow do not take part in the experiment |

## The price of the main comparison

One measurement per variant. Variant A ran as the first process after the build, B as the second.

| Indicator | A | B |
|---|---|---|
| Labelling, features of 4 lessons and training: time | 195.8 ms | 123.8 ms |
| The same: CPU time | 109.4 ms | 93.8 ms |
| The same: new memory allocations of the thread | 1 179 032 bytes | 1 169 344 bytes |
| 4 answers after training: time | 22.4 ms | 26.1 ms |
| The same: CPU time | 15.6 ms | 31.3 ms |
| The same: new memory allocations of the thread | 45 168 bytes | 45 152 bytes |
| Peak working set of the whole process | 45.8 million bytes | 45.4 million bytes |
| Memory table: rows and useful bytes | 4 and 496 | 4 and 496 |
| Process from start to exit | 3155 ms | 945 ms |

How to read this:

- Measured A = 195.8 ms, B = 123.8 ms for labelling and training. The influence of the start and of JIT is not separated by this experiment. Neither a speed-up nor a slow-down from the edit is established.
- The CPU time counter in Windows steps by 15.6 ms; "0" means "below the resolution", and not "free".
- The first answer after training took 20.5 ms in A and 22.8 ms in B, the other three from 0.2 to 2.0 ms. The cause is not established by this experiment.
- The peak working set is for the whole process: the runtime, the C# parsing library (Roslyn), and in process A also the control of equality to the product. This is not the peak of one training.
- 496 bytes is an estimate of the useful content of the table: 4 rows × (30 numbers × 4 bytes + 4 bytes of the label). The service data of .NET objects are not included in it.
- Process A lasted longer from start to exit. It ran first after the build and performed the control of equality to the product; the contribution of each cause was not measured.
- In B the teacher goes for the lessons with do-while to the last question, and does not stop at the second. This is not visible in this measurement.

## The actually performed calls

| Call | Main comparison, A and B | Additionally in the same processes | Repetition in reversed order, B and A |
|---|---|---|---|
| Training of the copy's memory (`Train`) | 2 | 0 | 2 |
| Training of the product memory | 0 | 1 — control in A | 1 — control in A |
| Labelling of the copy by the teacher | 8 — lessons | 2 — warmup | 10 — lessons and warmup |
| Labelling of the product by the teacher | 0 | 8 — control | 8 — control |
| File features by the copy | 16 — 8 lessons and 8 tasks after training | 10 — 2 warmup and 8 recomputation of distances | 26 |
| File features by the product | 0 | 8 — control | 8 — control |
| Queries to the common input | 16: 8 closed by the readiness check, 8 reached the answer of the memory | 2 — warmup, closed by the readiness check | 18 |
| Answer of the copy's memory (`Predict`) | 8 | 0 | 8 |
| Answer of the product memory | 0 | 4 — control | 4 — control |
| Optimizer steps, neural layers, full `Compile` | 0 | 0 | 0 |

What these additional calls are:

- **Warmup** in each process: a separate throwaway memory, the labelling and the features of the neutral file `class W { }` and one query closed by the readiness check. There is no training. The warmup time: 192.6 ms in A, 147.1 ms in B.
- **The control of equality to the product** in process A: the product types on the same lessons and tasks. The labels and answers matched copy A: 4 of 4 and 4 of 4.
- **Recomputation of distances:** the features of the 4 tasks in each variant, without new answers.
- **The repetition in reversed order** (B, then A) in the folder `order-check-BA/`, added after the main launch. The answers, labels and counters matched the main launch.

The warmup and the control were written in the passport before the launch, the recomputation of distances in the code of the launcher frozen before the launch. The current experiment card does not include these calls in the budget; I read it after the launch. The traces are kept and counted separately; there were no other additions.

The price of the repetition in reversed order, separately from the main comparison:

| Reading | B, the first process | A, the second process |
|---|---|---|
| Labelling, features of 4 lessons and training: time | 133.1 ms | 98.7 ms |
| The same: CPU time | 93.8 ms | 78.1 ms |
| 4 answers after training: time | 24.2 ms | 20.9 ms |
| The same: CPU time | 15.6 ms | below the resolution (0) |
| Peak working set of the whole process | 45.3 million bytes | 45.6 million bytes |
| Process from start to exit | 1663 ms | 930 ms |

## The executor's own check (not independent)

- **Binding to the copies:** the variants used the types of the copies `ExperimentsV2.Rp01Micro.NKu01.VariantA` and `…VariantB`, and not the product ones; in the raw files `boundToProductType=false`.
- **Copies against the product:** A differs from the product file by one line 6 (the namespace), B by lines 6 and 53.
- **Control by the product:** the product types gave the same 4 labels and the same 4 answers as copy A.
- **Counters:** in each variant 1 training, 4 queries closed by the readiness check, 4 reached the answer of the memory.
- **The inputs did not change:** before the build, the variants and the comparison of the main launch, 10 fixing hashes were reconciled anew; all 10 matched. The shifts of the current commit during the work are documentary commits; the used sources and inputs of the experiment did not change in them.
- **The product code is not touched:** `FileActionKnn.cs` before the experiment and at the final check is one and the same Git object (`ef7a88a3`); there are no changed code files, deleted files or files in the index (`final-check.txt`).
- **Build:** the first attempt broke off after the package restore; its exit code is unknown, and it is not counted. The second: code 0, 0 warnings, 0 errors.

## The limits of the conclusion

- The result is set by the majority of labels with three voting neighbours. Whether the memory distinguishes the structure of new programs is not checked by this set.
- The loss of the advice for the task without a loop is linked not only with the fixed label, but also with the features: do-while is not visible in them, therefore the file without a loop turned out nearest to the lesson with do-while.
- This is a narrow adapter, and not the full product chain: the full `Compile` was not called, the language is fixed as C#, the option of the advice memory is switched on in both variants. In the product the option `UseFileActionKnn` is switched off by default.
- The material is small and written by hand: 4 lessons, 4 tasks, one measurement per launch order.
- The product tests were not launched, by Luba's instruction.
- There is no independent check.

<a id="candidate"></a>
## The transfer candidate into the product

**Status: a transfer candidate; the main code is not changed by this experiment; the decision about the transfer is separate.** The entry in the list: [required changes, the section "N-KU-01 — a candidate change of the learning label do-while"](../../../../required-changes.md#n-ku-01).

- **The address of the fix:** `12.SemanticCompiler/Prediction/FileActionKnn.cs`, the method `ActionLabelGenerator.Label`, the check `hasLoop` (lines 50–53): add `SyntaxKind.DoStatement`.
- **The ready edit:** [product-change-proposal.diff](product-change-proposal.diff). The logic is the same as in the checked copy B; the condition is moved to a separate line and provided with comments by the rules of the product. The check `git apply --check` on 20.10 showed that the edit applies to the current file without errors ([proposal-apply-check.txt](proposal-apply-check.txt)). At the registration of the candidate the edit was not regenerated and not rechecked.
- **What will improve in the product if it is transferred:** the advice memory will stop learning the false advice "add a loop" on methods that already walk the collection with a do-while loop. Advices are issued only with the option `UseFileActionKnn` switched on.
- **Risk:** on similar files without a loop the memory may stop advising a loop, as in the task "sum of even ones".
- **Separate factors not in the candidate:** the file features (`FeatureVector`, the list `TargetKinds`), their dimension 30 and the number of neighbours k=3.

What is known for the full chain, by reading the code only:

- The sources in the labelling tests `Tests/ExperimentsV2Tests.cs` and `Tests/E13E14FeatureFlagTests.cs` do not contain do-while, therefore their expected labels should not change from this edit. The tests were not launched.
- The same labelling is used by the experiment about advice on a file (`35.ExperimentsV2/Experiments/E14ContextActionKnn.cs`). If among its files there are methods with a collection and only a do-while loop, their labels and the final accuracy of this experiment will change.

What is needed for the transfer by the full chain (not started): put the edit into the original; add a product labelling test on a method with do-while; run the product tests of labelling and of the advice memory; an independent check; publication.

Related next experiments, not launched:

- **do-while in the file features:** 30 → 31 coordinates, so that the memory distinguishes do-while from the absence of a loop. This is a separate factor and a separate card. The product test of the feature length expects 30.
- **foreach with tuple deconstruction** (`ForEachVariableStatement`): the loop check does not see it either. This is a separate profile.

## How the code of the experiment is arranged

| File | Role |
|---|---|
| `35.ExperimentsV2/Experiments/Rp01Micro/NKu01/VariantA/FileActionKnn.cs` | A copy of the product file; it differs by the namespace line |
| `35.ExperimentsV2/Experiments/Rp01Micro/NKu01/VariantB/FileActionKnn.cs` | The same copy plus do-while in the loop check |
| `35.ExperimentsV2/Experiments/Rp01Micro/NKu01/NKu01FileActionEntry.cs` | The common input: the preparation of lessons and the readiness check from the facade, call counters |
| `experiments-v2/RP01-MICRO/N-KU-01/runner/Program.cs` | The launcher: one variant per process, then the comparison with the right answers |
| `experiments-v2/RP01-MICRO/N-KU-01/runner/run-nku01.ps1` | Build, two variants, comparison; reconciliation of the fixing hashes before each step |
| `experiments-v2/RP01-MICRO/N-KU-01/runner/run-order-check-ba.ps1` | The repetition in reversed order, outside the budget |
| `experiments-v2/RP01-MICRO/N-KU-01/runner/check-proposal-applies.ps1`, `final-check.ps1` | Read-only checks: the applicability of the edit and the unchangedness of the product |

The commands, exit codes, time and the way to repeat are in [commands.md](commands.md).

## Versions

The launch ran by a snapshot of the experiment description in the document about small changes of training (the file `2026-10-19-small-learning-probes/23-additions-n60-small-learning.md`, SHA256 8C544960…, read at commit a8222d1b) and by the passport [preregistration.md](preregistration.md) (SHA256 2F406A77…, frozen before the build). Later the documentary session issued the full card `cards/N-KU-01-do-loop-label.md` for a launch not yet started. By its rule the started launch was continued on its own snapshot, without a repetition and without moving files. Its layout (the copies SourceA and SourceB, provenance.json, a separate result folder) was not used here.

The report was edited after the final check. What was changed and the hashes before and after are in the section "Editorial edits of the report" of the file [commands.md](commands.md).

## Where what lies

| File | What is in it |
|---|---|
| [preregistration.md](preregistration.md) | The passport written before the build |
| [inputs.json](inputs.json), [gold.json](gold.json) | Lessons and tasks; right answers |
| [freeze-before-run.txt](freeze-before-run.txt), [freeze-format-note.md](freeze-format-note.md) | The hashes before the launch and the decoding of their first row |
| [commands.md](commands.md), [run-log.txt](run-log.txt) | Commands, exit codes, time; editorial edits of the report |
| [build.log](build.log), [build-20261020-084316.log](build-20261020-084316.log) | The first, broken off, and the second, successful, build |
| [arm-A.json](arm-A.json), [arm-B.json](arm-B.json), `*.console.txt` | The raw data of the variants and the output of the processes |
| [comparison.json](comparison.json), [answers.md](answers.md) | The evaluation by the right answers and the table of 16 answers |
| `order-check-BA/` | The repetition in reversed order, outside the budget |
| [product-change-proposal.diff](product-change-proposal.diff), [proposal-apply-check.txt](proposal-apply-check.txt) | The edit for the product and the check that it applies |
| [final-check.txt](final-check.txt) | The final check: the product code is not changed; nothing was deleted or added to the index |

## Decisions and open questions

- **20.10.2026, Luba:** the experiment is successful; for now the results are only documented; add the report as a candidate for fixes. Done: the candidate is written in the list of required changes.
- **The transfer into the product by the full chain** is a separate decision of Luba.
- **An independent check** by the assigned model gpt-6-astra (ultra) was not performed: the model is not available in the executor's environment.
- **The next experiment** with do-while in the file features is not started; it needs a separate card.
- **Publication:** the experiment files and the former edition of the report went into Luba's commits "Small sets testing plan" (dc99fb4a) and "1st experiment results and conflict in plan fixes" (9622b575). This edition of the report, the record of the edits in `commands.md` and the record of the candidate in the list are local edits; the executor did not commit them.
