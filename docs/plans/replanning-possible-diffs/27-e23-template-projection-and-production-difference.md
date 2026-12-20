# E23: a useful projection for kNN and its difference from the product Beautifier

Date: 2026-10-16. Phase: READ_ONLY_RESEARCH. Author: the parent researcher. The core snapshot: `259c61769c3c66c9353f70d3dd569da19682067b`. Experiments, builds and tests were not started.

## What is found

In the history there is a concrete correction of the representation before kNN: E23 keeps only the predicates that occur in the template library. This is an important candidate for the search of the lost mechanism. But the existing data are not enough to call it exactly the experiment that the user remembers as successful after the transfer from a matrix into the kNN function.

The commit `1bee6a427673ae8c1c5c7de3847a530a37a08ee7` of 1 May adds `TemplateVocab`, a filtering of the input predicates and `Distinct`. Its message explains the goal: foreign predicates made the Jaccard distances almost identical and hid the signal of the choice of a template. At the same time the commit removes the limit of the first 30 files and changes the rule of the expected answer taking `SUCCESS/RETURN` into account. Therefore this is not a clean comparison of one projection at an unchanged exam.

## What exactly was measured

In [E23Beautifier.cs](../../../35.ExperimentsV2/Experiments/E23Beautifier.cs), lines 26–77, the baseline randomly chooses one of the templates of the needed stack (`Random(42)`), and enhanced chooses the set of predicates nearest by Jaccard. New weights, LoRA or a trainable memory are not updated in this loop. The main metric is the coincidence of the description of the chosen template with the expected description.

The saved results are read, there were no repeated launches:

| Artifact | Cases | Baseline → enhanced | What this means |
|---|---:|---:|---|
| [30 April, 002](../../../35.ExperimentsV2/results/E23-BEAUTIFIER/results/run-2026-04-30-002.json) | 3 | 0 → 0 | An early small set, the status requires an increase of the data. |
| [30 April, 004](../../../35.ExperimentsV2/results/E23-BEAUTIFIER/results/run-2026-04-30-004.json) | 3 | 0.3333 → 1 | Already a positive result; the exact link of this launch with a binary build is not established. |
| [1 May, 002](../../../35.ExperimentsV2/results/E23-BEAUTIFIER/results/run-2026-05-01-002.json) | 56 | 0.1071 → 1 | A successful choice of a template from a fixed library. |
| [7 May, 002](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E23-BEAUTIFIER/results/run-2026-05-07-002.json) | 121 | 0.1405 → 1 | A bigger saved set; inside the result tier 3 is indicated. |

In the data of 1 May baseline syntax = 96.4%, enhanced syntax = 100%. This is **another metric**, not 10.7% → 100%. `SyntaxCorrect` in lines 131–146 checks the diagnostic messages of the Roslyn syntax parse after the substitution of stubs. It does not compile the program with a type check and does not execute its behaviour.

The expected answer is built from the same extracted features: null guard, fail, validate, success, four branches (lines 94–126). All considered cases belong to C#. So the result confirms the consistency of the choice of a known template with these features; it does not measure a free explanation of unknown code and does not justify a transfer to EN→RU.

## What turned out different in the implementation

[TemplateBeautifier.cs](../../../29.SemanticCompiler/Beautification/TemplateBeautifier.cs), lines 25–47 and 51–73, contains seven string templates and the sequence: exact match → first prefix match → first occurrence of a substring. There is no projection `TemplateVocab`, Jaccard distance, training or the same library of 14 templates there. A comment with historical percentages does not turn this algorithm into the researched E23.

This is **a confirmed difference of mechanisms**, but not yet a proven cause of the worsening of RP01. To link it with the quality, one must establish the real consumer and the behaviour it needs.

One real call exists in [UniversalNineNodeDevelopmentFlow.cs](../../../21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs), lines 718–724 and 770–778: `BuildTemplate` calls the Beautifier and at a refusal returns an enumeration of predicates. However this is part of the general development flow, and not automatically the ordinary documentation generator of RP01.

Here there is also an important counterexample to a hasty conclusion about a loss of the result: the formatter returns a fixed phrase (753–758), **but the node appends it to the former `CurrentIdea`** (63–80). By this branch one cannot claim that the formatter erases the whole accumulated answer. In other stations there are fixed operations and a fallback `quality=passed` at the absence of a bridge result (743–750); their presence does not prove a measured quality of the execution of the task.

## How to check the influence later — only a design of an experiment

On a small C# set fixed in advance compare: the present string Beautifier; the historical kNN without the projection; the same kNN with the projection. Use an identical template library where exactly the influence of the projection is checked. Add foreign predicates to an unchanged semantic core, and separately — semantic changes of the order, the condition and the return value. The expected result is set by an independent subject rubric, and not by the same extractor.

Measure the choice of an admissible template, the keeping of the necessary difference, a refusal on an unsupported case and the cost. For an answer about the usefulness in the product a real consumer of the result is additionally needed. Change the number of templates, the projection and the matching order separately. Do not call a successful choice of a template a training of the neural Student.

## An open trace

A positive mechanism is found and a concrete loss of the correspondence between the experiment and the product name. No proof is found that exactly E23 was that very transfer from a matrix that the user speaks about. The search for a historical donor and other trainable paths continues; this file does not complete the research.
