# N-KU-01: whether to teach the memory to advise a second loop where a do-while loop already exists

Written before the build and the launch, 20.10.2026. Card: [23, section N-KU-01](../../../2026-10-19-small-learning-probes/23-additions-n60-small-learning.md#n-ku-01--do-not-teach-to-advise-a-second-loop-where-it-already-exists).

## What we check

The learning topic is programming in C#. The memory of advice on a C# file is trained (E14, `FileActionKnnPredictor`): a table "file features → advice". The teacher of this memory is the labelling function `ActionLabelGenerator.Label`; it decides which advice to write for each lesson. The answer is given by the same memory by a vote of the three nearest lessons.

The fault in the original code: in `12.SemanticCompiler/Prediction/FileActionKnn.cs:50–53` (blob `ef7a88a3`, commit `a8222d1b`) the check "a loop already exists" sees only `for`, `foreach` and `while`. It does not notice the loop `do-while`, therefore a method with an array and a do-while loop gets the label "add a loop" (`ADD_LOOP`). The memory remembers this false advice and repeats it on new files.

The chain to the recipient of the training: lesson → `Label` + `FeatureVector` → table row → `FileActionKnnPredictor.Train` (replacement of the whole table) → `Predict` (vote k=3) → advice. In the product this chain is passed by `SemanticCompilerFacade.TrainFileActionKnn` (lines 194–203) and `PredictFileAction` (lines 327–335).

The proposed fix in the original: add `SyntaxKind.DoStatement` to the same check. We do not put it into the product here. This is a proposal; the decision is Luba's.

## How the comparison is arranged

- **A** is an exact copy of the current `FileActionKnn.cs` in `35.ExperimentsV2/Experiments/Rp01Micro/NKu01/VariantA/`. It differs from the product only by the namespace line.
- **B** is the same copy in `VariantB/` with one change: `DoStatement` in the loop check.
- The common input `NKu01FileActionEntry.cs` carries over without a change of logic the preparation of rows from `TrainFileActionKnn` and the check from `PredictFileAction`. The difference between the arms is only the bound copy.
- Both arms start with an empty memory, k=3, get the same 4 lessons in the same order and answer the same 4 tasks. Each arm is a separate fresh process; before the measurement the same warmup on a neutral file, which is not a lesson.
- The full `Compile`, the product tests and the product code are not used and not changed. The product types are called only in the control of the equality of copy A to the product, after the measurements.

Lessons and tasks: [inputs.json](inputs.json), right answers: [gold.json](gold.json). Each method is wrapped in `class C { … }`.

| Lesson | What is in the code | Label A | Label B |
|---|---|---|---|
| K1 `Sum` | do-while over an array | ADD_LOOP (false) | ADD_METHOD |
| K2 `CountPositive` | do-while over an array | ADD_LOOP (false) | ADD_METHOD |
| K3 `Product` | for over an array | ADD_METHOD | ADD_METHOD |
| K4 `CountZero` | an array without a loop | ADD_LOOP | ADD_LOOP |

The labels in the table are an expectation from reading the code; their actual values are written by the launch.

| Task | What is in the code | Right answer |
|---|---|---|
| KQ1 `SumSquares` | do-while already exists | not ADD_LOOP |
| KQ2 `AnyNegative` | do-while already exists | not ADD_LOOP |
| KQ3 `CountOdd` | while already exists | not ADD_LOOP |
| KQ4 `SumEven` | there is no loop, and one is needed | ADD_LOOP |

The answer "no advice" (null) is always wrong.

## The budget

2 trainings (one per arm), 8 presented rows. 16 calls to the input: 8 before training, where the check answers null without calling the memory, and 8 real `Predict` after. There is no optimizer and no neural layers.

## What we expect

The expectation is analytical; this is not a result. In A three labels ADD_LOOP of four, in B one. At k=3 any vote of three neighbours gives a majority: A will answer ADD_LOOP to all tasks, B ADD_METHOD to all. So B must remove 3 false "add a loop" advices, but will miss the needed advice in KQ4. This set checks the delivery of the fixed teacher label through real training and voting. It does not check whether the memory distinguishes the structure of new programs.

## What we measure

The answers of the 16 calls; false ADD_LOOP on three tasks with a loop; finding the needed loop in KQ4; the learned labels; the number of trainings and memory reads. The time and CPU of labelling with training separately from the answers, memory allocations, the peak working set of the process, the table size. Success is any measured useful improvement on its axis; worsenings are shown next to it.

The experiment is invalid if the input is bound to the product type instead of the copy, if training is not called, or if after training there was not a single `Predict`. An honest zero effect is not counted as invalid.

## Commands

```powershell
dotnet build C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\N-KU-01\runner\NKu01Runner.csproj -c Release
dotnet C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\N-KU-01\runner\bin\Release\net9.0\NKu01Runner.dll --arm A --repo C:\Projects\llm_mvp_core --out <this folder>
dotnet C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\N-KU-01\runner\bin\Release\net9.0\NKu01Runner.dll --arm B --repo C:\Projects\llm_mvp_core --out <this folder>
dotnet C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\N-KU-01\runner\bin\Release\net9.0\NKu01Runner.dll --compare --out <this folder>
```

## Roles and limits

The executor is Claude Opus 5.5 in Kiro, by Luba's direct instruction "You are to launch it". The check is a separate Kiro subagent, not Astra. New files are only added: the copies and the input in `35.ExperimentsV2/Experiments/Rp01Micro/NKu01/`, the launcher in `experiments-v2/RP01-MICRO/N-KU-01/runner/`, the results in this folder. Old experiments and results are not deleted and not changed. Commit and push are not performed without a separate instruction. The second found gap, `ForEachVariableStatement`, is not part of this experiment.
